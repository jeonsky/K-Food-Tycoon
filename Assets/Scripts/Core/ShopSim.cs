using System;
using System.Collections.Generic;
using KFood.Data;

namespace KFood.Core
{
    public enum GuestState { Entering, Queued, ToSeat, Waiting, Eating, Leaving }
    public enum Grade { Good, Normal, Bad }
    /// <summary>서빙 단계: 접시 집기 → 들고 가기 → 테이블에 내려놓기 → 돌아오기</summary>
    public enum ServePhase { Idle, Pickup, Go, Place, Return }

    public class Guest
    {
        public int Id;
        public Trait Trait;
        public bool Tourist;
        public int Variant;
        public RegularData Regular;             // 이름 있는 현지인이면 채워진다
        public MenuData Menu;
        public GuestState State;
        public float T;                         // 현재 상태에 들어온 뒤 지난 시간
        public float Wait;                      // 주문 후 기다린 시간
        public int Slot = -1;                   // 대기줄 순번
        public int Seat = -1;                   // 좌석 번호 (테이블 = Seat/2)
        public bool Served, GaveUp;
        public Grade Grade;
        public string ModelKey(string cityKey) =>
            $"cust_{(Trait == Trait.Adventurer ? "adv" : Trait == Trait.Conservative ? "con" : "gou")}_{(Tourist ? "tourist" : cityKey == "paris" ? "paris" : "local")}_{Variant}";
    }

    public class CookSlot { public Guest Guest; public float Elapsed, Time; public float Progress => Guest == null ? 0 : Math.Min(1, Elapsed / Time); }

    public class Server
    {
        public Guest Carry;             // 들고 있는 음식의 주인
        public ServePhase Phase;
        public float PhaseT;            // 현재 단계의 진행도 0~1
        public int Seat;                // 지금 서빙 중이거나 방금 다녀온 좌석
    }

    public class Review
    {
        public string Face, Author, Text;
        public Grade Grade;
        public int Buzz;
        public bool Replied, Regular;
        public MenuData Menu;
        public double At;
    }

    /// <summary>
    /// 매장 시뮬레이션. 손님 입장 → 착석/주문 → 조리 → 서빙 → 식사 → 계산/리뷰.
    /// 화면(View)은 이 상태를 읽어 그리기만 한다. 전부 자동으로 굴러가고 탭은 가속만 한다.
    /// </summary>
    public class ShopSim
    {
        public const float EnterTime = 3.4f, SeatTime = 1.7f, LeaveTime = 4.2f;
        public const int MaxReady = 3;

        readonly GameState state;
        readonly Random rng;
        int nextId;
        float spawnTimer = 99f, incomeTimer;
        double incomeAcc;

        public readonly List<Guest> Guests = new List<Guest>();
        public readonly List<Guest> Orders = new List<Guest>();         // 조리 대기
        public readonly List<CookSlot> Stoves = new List<CookSlot>();
        public readonly List<Guest> Ready = new List<Guest>();          // 완성되어 서빙을 기다리는 음식의 주인
        public readonly List<Review> Reviews = new List<Review>();

        public readonly List<Server> Servers = new List<Server>();      // 알바생이 없으면 사장님 몫으로 1칸
        public float ViralLeft { get; private set; }
        public bool IsViral => ViralLeft > 0;
        public float BusTimer { get; private set; }
        public Trait BusTrait { get; private set; }
        public bool BusActive => BusTimer <= 0;
        public bool BusSoon => BusTimer > 0 && BusTimer <= GameData.Config.F("bus_warning", 15);

        public event Action<Guest> Spawned, Ordered, FoodReady, FoodServed, Left;
        public event Action<Guest, long> Paid;
        public event Action<Review> Reviewed;
        public event Action ViralStarted, BusAnnounced, BusArrived;
        bool busAnnounced, busArrived;

        public ShopSim(GameState s, int seed = 0)
        {
            state = s;
            rng = seed == 0 ? new Random() : new Random(seed);
            ResetShop();
        }

        /// <summary>도시를 옮기면 매장 안을 비우고 새로 시작한다.</summary>
        public void ResetShop()
        {
            Guests.Clear(); Orders.Clear(); Ready.Clear(); Stoves.Clear();
            Servers.Clear(); ViralLeft = 0;
            spawnTimer = 99f; incomeAcc = 0; incomeTimer = 0;
            NextBus();
        }

        void NextBus()
        {
            BusTimer = GameData.Config.F("bus_interval", 170);
            BusTrait = (Trait)rng.Next(3);
            busAnnounced = busArrived = false;
        }

        float Rand => (float)rng.NextDouble();

        public void Tick(float dt)
        {
            while (Stoves.Count < state.StoveCount) Stoves.Add(new CookSlot());
            TickEvents(dt);
            TickSpawn(dt);
            TickGuests(dt);
            Cook(dt);
            TickServe(dt);
            TickIncome(dt);
        }

        /// <summary>탭: 모든 화구를 조금씩 앞당긴다. 안 눌러도 게임은 진행된다.</summary>
        public bool Tap()
        {
            bool any = false;
            foreach (var c in Stoves)
                if (c.Guest != null) { c.Elapsed += GameData.Config.F("tap_cook_seconds", .35f); any = true; }
            return any;
        }

        void TickEvents(float dt)
        {
            if (ViralLeft > 0) ViralLeft -= dt;
            BusTimer -= dt;
            if (BusSoon && !busAnnounced) { busAnnounced = true; BusAnnounced?.Invoke(); }
            if (BusActive && !busArrived) { busArrived = true; spawnTimer = 99f; BusArrived?.Invoke(); }
            if (BusTimer < -GameData.Config.F("bus_duration", 30)) NextBus();
        }

        // ── 손님 ─────────────────────────────────────────
        int QueueLen { get { int n = 0; foreach (var g in Guests) if (g.State == GuestState.Entering || g.State == GuestState.Queued) n++; return n; } }
        public int QueueCount => QueueLen;

        void TickSpawn(float dt)
        {
            float interval = state.CustomerInterval;
            if (IsViral) interval *= GameData.Config.F("viral_interval_mult", .4f);
            else if (BusActive) interval *= .55f;
            spawnTimer += dt;
            if (spawnTimer < interval) return;
            if (state.Selling.Count == 0 || QueueLen >= GameData.Config.I("max_queue", 4)) { spawnTimer = interval; return; }
            spawnTimer = 0;
            Spawn();
        }

        void Spawn()
        {
            var g = new Guest { Id = ++nextId, State = GuestState.Entering, Tourist = Rand < state.City.TouristRatio, Variant = rng.Next(1, 4) };
            if (BusActive) { g.Tourist = true; g.Trait = Rand < .85f ? BusTrait : RollTrait(); }
            else g.Trait = RollTrait();

            if (!g.Tourist && Rand < .7f)
            {
                var pool = GameData.Regulars.FindAll(r => r.City == state.Save.cityId && !Guests.Exists(x => x.Regular == r));
                if (pool.Count > 0)
                {
                    g.Regular = pool[rng.Next(pool.Count)];
                    g.Trait = g.Regular.Trait;
                    g.Variant = g.Regular.Variant;
                }
            }
            g.Slot = QueueLen;
            Guests.Add(g);
            Spawned?.Invoke(g);
        }

        Trait RollTrait()
        {
            float r = Rand, a = 0;
            for (int i = 0; i < 3; i++) { a += state.City.TraitRatio[i]; if (r < a) return (Trait)i; }
            return Trait.Gourmet;
        }

        int FreeSeat()
        {
            int seats = state.TableCount * 2;
            for (int i = 0; i < seats; i++)
                if (!Guests.Exists(g => g.Seat == i && g.State != GuestState.Leaving)) return i;
            return -1;
        }

        void TickGuests(float dt)
        {
            int slot = 0;
            for (int i = 0; i < Guests.Count; i++)
            {
                var g = Guests[i];
                g.T += dt;
                switch (g.State)
                {
                    case GuestState.Entering:
                        g.Slot = slot++;
                        if (g.T >= EnterTime) To(g, GuestState.Queued);
                        break;
                    case GuestState.Queued:
                        int seat = slot == 0 ? FreeSeat() : -1;
                        if (seat >= 0) { g.Seat = seat; g.Slot = -1; To(g, GuestState.ToSeat); break; }
                        g.Slot = slot++;
                        if (g.T > GameData.Config.F("queue_patience", 26)) { g.GaveUp = true; To(g, GuestState.Leaving); }
                        break;
                    case GuestState.ToSeat:
                        if (g.T >= SeatTime) { g.Menu = PickMenu(g.Trait); Orders.Add(g); To(g, GuestState.Waiting); Ordered?.Invoke(g); }
                        break;
                    case GuestState.Waiting:
                        g.Wait += dt;
                        break;
                    case GuestState.Eating:
                        if (g.T >= GameData.Config.F("eat_time", 3)) { Checkout(g); To(g, GuestState.Leaving); }
                        break;
                    case GuestState.Leaving:
                        if (g.T >= LeaveTime) { Guests.RemoveAt(i--); Left?.Invoke(g); }
                        break;
                }
            }
        }

        static void To(Guest g, GuestState s) { g.State = s; g.T = 0; }

        MenuData PickMenu(Trait t)
        {
            float sum = 0;
            foreach (var id in state.Selling) sum += state.OrderChanceWeight(GameData.MenuById[id], t);
            float r = Rand * sum;
            foreach (var id in state.Selling)
            {
                var m = GameData.MenuById[id];
                r -= state.OrderChanceWeight(m, t);
                if (r <= 0) return m;
            }
            return GameData.MenuById[state.Selling[state.Selling.Count - 1]];
        }

        // ── 주방·서빙 ─────────────────────────────────────
        void Cook(float dt)
        {
            foreach (var c in Stoves)
            {
                if (c.Guest == null && Orders.Count > 0)
                {
                    c.Guest = Orders[0]; Orders.RemoveAt(0);
                    c.Elapsed = 0; c.Time = Math.Max(.2f, c.Guest.Menu.CookTime);
                }
                if (c.Guest == null) continue;
                c.Elapsed += dt * state.CookSpeed;
                if (c.Elapsed < c.Time || Ready.Count >= MaxReady) continue;
                Ready.Add(c.Guest);
                FoodReady?.Invoke(c.Guest);
                c.Guest = null;
            }
        }

        /// <summary>단계별 소요 시간(초). 갈 때와 올 때가 거의 같은 속도라 순간이동처럼 보이지 않는다.</summary>
        float PhaseTime(Server v)
        {
            bool staff = state.StaffCount > 0;
            float far = (v.Seat / 2) % 2 == 0 ? 1f : .72f;               // 안쪽 테이블은 가까워서 덜 걸린다
            switch (v.Phase)
            {
                case ServePhase.Pickup: return staff ? .28f : .05f;
                case ServePhase.Go: return staff ? state.ServeTime * far : state.ServeTime;
                case ServePhase.Place: return staff ? .5f : .05f;
                case ServePhase.Return: return staff ? state.ServeTime * far * .9f : .4f;
                default: return 1f;
            }
        }

        void TickServe(float dt)
        {
            while (Servers.Count < Math.Max(1, state.StaffCount)) Servers.Add(new Server());
            foreach (var v in Servers)
            {
                if (v.Phase == ServePhase.Idle)
                {
                    if (Ready.Count == 0) continue;
                    v.Carry = Ready[0]; Ready.RemoveAt(0);
                    v.Seat = v.Carry.Seat;
                    v.Phase = ServePhase.Pickup; v.PhaseT = 0;
                }
                v.PhaseT += dt / PhaseTime(v);
                if (v.PhaseT < 1) continue;
                v.PhaseT = 0;
                if (v.Phase == ServePhase.Place)
                {
                    var g = v.Carry; v.Carry = null;
                    g.Served = true;
                    To(g, GuestState.Eating);
                    FoodServed?.Invoke(g);
                }
                v.Phase = v.Phase == ServePhase.Return ? ServePhase.Idle : v.Phase + 1;
            }
        }

        // ── 계산·리뷰 ─────────────────────────────────────
        void Checkout(Guest g)
        {
            var c = GameData.Config;
            var m = g.Menu;
            bool trend = state.Trend.Id == m.Taste, late = g.Wait > c.F("food_patience", 17);
            bool regular = g.Regular != null && state.IsRegular(g.Regular.Id);

            float good = state.GoodChance(m, g.Trait) - (late ? .35f : 0f);
            float bad = GameData.TasteById[m.Taste].ByTrait[(int)g.Trait].Bad * (1f - .12f * (state.MenuLevel(m.Id) - 1)) + (late ? .2f : 0f);
            float roll = Rand;
            g.Grade = roll < good ? Grade.Good : roll > 1f - bad ? Grade.Bad : Grade.Normal;

            double pay = state.MenuPrice(m) * state.FeaturePrice(m.Id) * (g.Grade == Grade.Good ? 1.25 : g.Grade == Grade.Bad ? .7 : 1)
                         * (g.Tourist ? 1.15 : 1) * (regular ? 1.3 : 1) * (1 + .1 * state.Decor) * (trend ? c.F("trend_price_mult", 1.3f) : 1);
            long euro = Math.Max(1, (long)Math.Round(pay));
            state.AddEuro(euro);
            incomeAcc += euro;
            state.Save.served++;
            state.AddSale(m.Id);

            if (g.Regular != null)
            {
                var r = state.Regular(g.Regular.Id);
                r.visits++;
                if (g.Grade == Grade.Good && r.hearts < 5) { r.hearts++; state.Touch(); }
            }
            Paid?.Invoke(g, euro);

            float chance = regular ? 1f : g.Tourist ? .75f : .35f;
            if (Rand < chance) PostReview(g, trend, late);
        }

        void PostReview(Guest g, bool trend, bool late)
        {
            var c = GameData.Config;
            float b = g.Grade == Grade.Good ? (g.Tourist ? 6 : 4) : g.Grade == Grade.Normal ? 2 : -3;
            if (b > 0) b *= (1 + .15f * state.Decor) * (trend ? c.F("trend_buzz_mult", 1.5f) : 1) * (IsViral ? c.F("viral_buzz_mult", 2) : 1) * (state.City.PriceMult);
            int buzz = (int)Math.Round(b);
            state.AddBuzz(buzz);

            var rv = new Review
            {
                Face = "face_" + g.ModelKey(state.City.Key), Grade = g.Grade, Buzz = buzz, Menu = g.Menu, At = state.Clock(),
                Regular = g.Regular != null && state.IsRegular(g.Regular.Id),
                Author = g.Regular != null ? g.Regular.Name : g.Tourist ? "여행객" : "동네 주민",
                Text = PickLine(g, late)
            };
            Reviews.Insert(0, rv);
            if (Reviews.Count > 24) Reviews.RemoveAt(Reviews.Count - 1);

            if (!IsViral)
            {
                float d = g.Grade == Grade.Good ? c.F("viral_per_good", 2.4f) : g.Grade == Grade.Normal ? .5f : c.F("viral_per_bad", -4f);
                state.Save.viralGauge = Math.Max(0, Math.Min(100, state.Save.viralGauge + d));
                if (state.Save.viralGauge >= 100) StartViral();
            }
            Reviewed?.Invoke(rv);
        }

        public void StartViral()
        {
            state.Save.viralGauge = 0;
            state.Save.viralCount++;
            ViralLeft = GameData.Config.F("viral_duration", 25) + (state.Save.reelSeen ? 0 : 12);     // 첫 바이럴은 화면을 보는 시간만큼 더 준다
            spawnTimer = 99f;
            state.Touch();
            ViralStarted?.Invoke();
        }

        string PickLine(Guest g, bool late)
        {
            string grade = late && g.Grade == Grade.Bad ? "Late" : g.Grade.ToString();
            var pool = GameData.Reviews.FindAll(r => r.Grade == grade && (r.Taste == "any" || r.Taste == g.Menu.Taste));
            return pool.Count == 0 ? "" : pool[rng.Next(pool.Count)].Text.Replace("{menu}", g.Menu.Name).Replace("{city}", state.City.Name);
        }

        public long ReplyCost => Math.Max(10, (long)(state.CitySave.incomePerSec * 8));

        /// <summary>혹평에 사과 답글. 깎인 화제성을 되돌리고 바이럴 게이지를 조금 올린다.</summary>
        public bool Reply(Review r)
        {
            if (r.Replied || r.Grade != Grade.Bad || state.Euro < ReplyCost) return false;
            state.AddEuro(-ReplyCost);
            r.Replied = true;
            state.AddBuzz(5);
            state.Save.viralGauge = Math.Min(99, state.Save.viralGauge + 6);
            state.Touch();
            return true;
        }

        void TickIncome(float dt)
        {
            incomeTimer += dt;
            if (incomeTimer < 10) return;
            double now = incomeAcc / incomeTimer;
            var cs = state.CitySave;
            cs.incomePerSec = cs.incomePerSec <= 0 ? now : cs.incomePerSec * .8 + now * .2;   // 최근 1분 정도의 이동 평균
            incomeAcc = 0; incomeTimer = 0;
        }
    }
}
