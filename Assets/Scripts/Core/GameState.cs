using System;
using System.Collections.Generic;
using KFood.Data;

namespace KFood.Core
{
    /// <summary>
    /// 진행 상태와 규칙(해금·연구·업그레이드·메뉴판·목표·방치 수익).
    /// UnityEngine에 의존하지 않아서 에디터 밖에서도 그대로 돌려 밸런스를 검증할 수 있다.
    /// </summary>
    public class GameState
    {
        public SaveData Save { get; private set; }

        /// <summary>현재 시각(유닉스 초). 시뮬레이션에서는 가짜 시계로 바꿔 끼운다.</summary>
        public Func<double> Clock = () => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() / 1000.0;
        public Func<DateTime> Today = () => DateTime.Now.Date;

        /// <summary>구조가 바뀔 때마다 올라간다. 패널은 이 값이 바뀌었을 때만 다시 그린다.</summary>
        public int Version { get; private set; }
        public void Touch() => Version++;

        public event Action<MenuData> MenuUnlocked;
        public event Action<UpgradeData, int> Upgraded;
        public event Action<CityData> CityChanged;
        public event Action<CityData> CityGoalCleared;
        public event Action<MenuData, int> MenuLevelUp;
        public event Action<GoalData> GoalClaimed;

        // ── 조회 ─────────────────────────────────────────
        public double Euro => Save.euro;
        public CityData City => GameData.City(Save.cityId);
        public CitySave CitySave => CityOf(Save.cityId);
        public CitySave CityOf(string id) => Save.cities.Find(c => c.id == id);
        public bool IsCityOpen(string id) => CityOf(id) != null;
        public double Buzz => CitySave.buzz;
        /// <summary>대표 메뉴. 배운 메뉴는 전부 팔리고, 여기 올린 것만 더 자주 주문되고 비싸게 팔린다.</summary>
        public List<string> Board => CitySave.board;
        public bool IsFeatured(string menuId) => Board.Contains(menuId);
        public float FeaturePrice(string menuId) => IsFeatured(menuId) ? GameData.Config.F("feature_price_mult", 1.2f) : 1f;

        /// <summary>도시 한정 메뉴는 그 도시에서만 판다.</summary>
        public bool SoldHere(MenuData m) => m.City.Length == 0 || m.City == Save.cityId;
        readonly List<string> selling = new List<string>();
        int sellingVersion = -1;
        string sellingCity;
        public List<string> Selling
        {
            get
            {
                if (sellingVersion == Version && sellingCity == Save.cityId) return selling;
                sellingVersion = Version; sellingCity = Save.cityId;
                selling.Clear();
                foreach (var ms in Save.menus) if (SoldHere(GameData.MenuById[ms.id])) selling.Add(ms.id);
                return selling;
            }
        }

        public bool IsUnlocked(string menuId) => Save.menus.Exists(m => m.id == menuId);
        public int Sales(string menuId) => Save.menus.Find(m => m.id == menuId)?.sales ?? 0;

        public int MenuLevel(string menuId)
        {
            int sales = Sales(menuId), lv = 1;
            for (int i = 1; i < GameData.LevelSales.Length; i++) if (sales >= GameData.LevelSales[i]) lv = i + 1;
            return lv;
        }

        public int UpgradeLevel(string id, CitySave city = null) => (city ?? CitySave).upgrades.Find(u => u.id == id)?.level ?? 0;
        public int StoveCount => 1 + UpgradeLevel("stove");
        public int TableCount => 1 + UpgradeLevel("table");
        public int BoardSlots => GameData.Config.I("start_board_slots", 1) + UpgradeLevel("board");
        public float CookSpeed => 1f + 0.15f * UpgradeLevel("speed");
        /// <summary>알바생 업그레이드: 처음부터 1명. Lv1 두 번째 고용, Lv2 걸음 빨라짐, Lv3 세 번째 고용, Lv4 걸음 빨라짐</summary>
        public int StaffCount => new[] { 1, 2, 2, 3, 3 }[Math.Min(4, UpgradeLevel("server"))];
        public float ServeTime => new[] { 3.2f, 2.6f, 1.9f, 1.8f, 1.4f }[Math.Min(4, UpgradeLevel("server"))];
        public int Decor => UpgradeLevel("decor");
        public float CustomerInterval => GameData.Config.F("customer_interval", 4f) * (float)Math.Pow(0.91, UpgradeLevel("promo"));

        public float MenuPrice(MenuData m) =>
            m.Price * City.PriceMult * (1f + GameData.Config.F("level_price_bonus", .18f) * (MenuLevel(m.Id) - 1));

        /// <summary>오늘의 유행 맛. 날짜와 도시로 정해지므로 매일 바뀌고, 껐다 켜도 같다.</summary>
        public TasteData Trend
        {
            get
            {
                int day = (int)(Today() - new DateTime(2024, 1, 1)).TotalDays;
                int n = GameData.Tastes.Count;
                int city = Math.Max(0, GameData.Cities.FindIndex(c => c.Id == Save.cityId));
                return GameData.Tastes[(((day * 3 + day / n + city * 2) % n) + n) % n];
            }
        }

        /// <summary>메뉴와 손님 성향의 궁합. 0 싫어함 / 1 보통 / 2 좋아함</summary>
        public static int Love(MenuData m, Trait t) => GameData.TasteById[m.Taste].ByTrait[(int)t].Love;

        public float GoodChance(MenuData m, Trait t)
        {
            var c = GameData.Config;
            float g = GameData.TasteById[m.Taste].ByTrait[(int)t].Good
                      + c.F("level_good_bonus", .03f) * (MenuLevel(m.Id) - 1) + 0.03f * Decor;
            if (Trend.Id == m.Taste) g += c.F("trend_good_bonus", .1f);
            return Math.Min(0.97f, g);
        }

        /// <summary>손님이 이 메뉴를 고를 가중치. 좋아하는 맛을 훨씬 자주 시킨다.</summary>
        public static float OrderWeight(MenuData m, Trait t) => Love(m, t) == 2 ? 6f : Love(m, t) == 1 ? 1.6f : 0.35f;

        static float OrderWeight(MenuData m, Trait t, bool featured) =>
            OrderWeight(m, t) * (featured ? GameData.Config.F("feature_order_mult", 2.5f) : 1f);
        public float OrderChanceWeight(MenuData m, Trait t) => OrderWeight(m, t, IsFeatured(m.Id));

        /// <summary>대표 메뉴를 featured로 정했을 때, 현재 도시 손님 구성의 예상 호평률과 1인당 예상 매출.</summary>
        public void Forecast(IList<string> featured, out float good, out float income)
        {
            good = 0; income = 0;
            if (Selling.Count == 0) return;
            for (int t = 0; t < 3; t++)
            {
                float w = 0, g = 0, e = 0;
                foreach (var id in Selling)
                {
                    var m = GameData.MenuById[id];
                    bool star = featured.Contains(id);
                    float k = OrderWeight(m, (Trait)t, star), gc = GoodChance(m, (Trait)t);
                    w += k; g += k * gc;
                    e += k * MenuPrice(m) * (star ? GameData.Config.F("feature_price_mult", 1.2f) : 1f) * (Trend.Id == m.Taste ? GameData.Config.F("trend_price_mult", 1.3f) : 1f) * (0.9f + 0.35f * gc);
                }
                good += City.TraitRatio[t] * g / w;
                income += City.TraitRatio[t] * e / w;
            }
        }

        // ── 시작/저장 ─────────────────────────────────────
        public void NewGame()
        {
            Save = new SaveData { euro = GameData.Config.F("start_euro", 0), lastSeen = Clock() };
            foreach (var m in GameData.Menus) if (m.Start) Save.menus.Add(new MenuSave { id = m.Id });
            OpenCityInternal(GameData.Cities[0]);
            Save.cityId = GameData.Cities[0].Id;
            Touch();
        }

        public void LoadFrom(SaveData data)
        {
            Save = data;
            Save.menus.RemoveAll(m => !GameData.MenuById.ContainsKey(m.id));
            foreach (var c in Save.cities)
            {
                c.board.RemoveAll(id => !IsUnlocked(id) || (GameData.MenuById[id].City.Length > 0 && GameData.MenuById[id].City != c.id));
                int slots = GameData.Config.I("start_board_slots", 1) + UpgradeLevel("board", c);
                if (c.board.Count > slots) c.board.RemoveRange(slots, c.board.Count - slots);     // 예전 세이브는 칸이 더 많았다
            }
            Touch();
        }

        void OpenCityInternal(CityData c)
        {
            var cs = new CitySave { id = c.Id };
            Save.cities.Add(cs);
            string prev = Save.cityId;
            Save.cityId = c.Id;
            AutoBoard();
            Save.cityId = prev;
        }

        // ── 재화 ─────────────────────────────────────────
        public void AddEuro(double v) => Save.euro = Math.Max(0, Save.euro + v);
        bool Pay(double cost)
        {
            if (Save.euro < cost) return false;
            Save.euro -= cost;
            return true;
        }

        public void AddBuzz(double v)
        {
            var cs = CitySave;
            cs.buzz = Math.Max(0, cs.buzz + v);
            if (!cs.goalCleared && cs.buzz >= City.GoalBuzz)
            {
                cs.goalCleared = true;
                Touch();
                CityGoalCleared?.Invoke(City);
            }
        }

        // ── 메뉴 ─────────────────────────────────────────
        public void AddSale(string menuId)
        {
            var ms = Save.menus.Find(m => m.id == menuId);
            if (ms == null) return;
            int before = MenuLevel(menuId);
            ms.sales++;
            int after = MenuLevel(menuId);
            if (after > before) { Touch(); MenuLevelUp?.Invoke(GameData.MenuById[menuId], after); }
        }

        /// <summary>대표 메뉴로 올리거나 내린다. 자리가 꽉 찼으면 가장 먼저 올린 것과 바꾼다.</summary>
        public bool ToggleBoard(string menuId)
        {
            if (!IsUnlocked(menuId) || !SoldHere(GameData.MenuById[menuId])) return false;
            if (Board.Contains(menuId))
            {
                if (Board.Count <= 1) return false;          // 대표 메뉴는 하나 이상 있어야 한다
                Board.Remove(menuId);
            }
            else
            {
                if (Board.Count >= BoardSlots) Board.RemoveAt(0);
                Board.Add(menuId);
            }
            Save.featurePicks++;
            Touch();
            return true;
        }

        /// <summary>자동 선택: 1인당 예상 매출이 가장 높아지는 대표 메뉴를 하나씩 채운다.</summary>
        public void AutoBoard()
        {
            var pick = new List<string>();
            while (pick.Count < Math.Min(BoardSlots, Selling.Count))
            {
                string best = null; float bestScore = -1;
                foreach (var id in Selling)
                {
                    if (pick.Contains(id)) continue;
                    pick.Add(id);
                    Forecast(pick, out float good, out float income);
                    pick.RemoveAt(pick.Count - 1);
                    float score = income * (0.5f + good);
                    if (score > bestScore) { bestScore = score; best = id; }
                }
                pick.Add(best);
            }
            Board.Clear();
            Board.AddRange(pick);
            Touch();
        }

        // ── 연구 ─────────────────────────────────────────
        public bool IsResearching => !string.IsNullOrEmpty(Save.researchId);
        public double ResearchRemaining => IsResearching ? Math.Max(0, Save.researchEndsAt - Clock()) : 0;
        public float ResearchProgress =>
            IsResearching ? (float)Math.Max(0, Math.Min(1, 1 - ResearchRemaining / Math.Max(.1, GameData.MenuById[Save.researchId].ResearchTime))) : 0;

        public bool PrereqMet(MenuData m) =>
            (m.Prereq.Length == 0 || (IsUnlocked(m.Prereq) && MenuLevel(m.Prereq) >= m.PrereqLevel))
            && (m.City.Length == 0 || IsCityOpen(m.City));

        public bool CanResearch(MenuData m) => !IsUnlocked(m.Id) && !IsResearching && PrereqMet(m) && Euro >= m.ResearchCost;

        public bool StartResearch(MenuData m)
        {
            if (!CanResearch(m) || !Pay(m.ResearchCost)) return false;
            Save.researchId = m.Id;
            Save.researchEndsAt = Clock() + m.ResearchTime;
            Touch();
            return true;
        }

        void UpdateResearch()
        {
            if (!IsResearching || ResearchRemaining > 0) return;
            var m = GameData.MenuById[Save.researchId];
            Save.researchId = "";
            if (!IsUnlocked(m.Id)) Save.menus.Add(new MenuSave { id = m.Id });
            if (Board.Count < BoardSlots && SoldHere(m)) Board.Add(m.Id);     // 빈 슬롯이 있으면 알아서 올려 준다
            Touch();
            MenuUnlocked?.Invoke(m);
        }

        // ── 업그레이드 ────────────────────────────────────
        public long UpgradeCost(UpgradeData u) => (long)(u.CostAt(UpgradeLevel(u.Id)) * (City.PriceMult > 1f ? 2.2f : 1f));
        public bool IsMaxed(UpgradeData u) => UpgradeLevel(u.Id) >= u.Max;

        public bool BuyUpgrade(UpgradeData u)
        {
            if (IsMaxed(u) || !Pay(UpgradeCost(u))) return false;
            var e = CitySave.upgrades.Find(x => x.id == u.Id);
            if (e == null) CitySave.upgrades.Add(e = new UpgradeSave { id = u.Id });
            e.level++;
            Touch();
            Upgraded?.Invoke(u, e.level);
            return true;
        }

        // ── 도시 ─────────────────────────────────────────
        public CityData PrevCity(CityData c)
        {
            int i = GameData.Cities.IndexOf(c);
            return i > 0 ? GameData.Cities[i - 1] : null;
        }

        public bool CityConditionMet(CityData c)
        {
            var prev = PrevCity(c);
            return prev == null || (CityOf(prev.Id)?.goalCleared ?? false);
        }

        public bool CanOpenCity(CityData c) => !IsCityOpen(c.Id) && CityConditionMet(c) && Euro >= c.OpenCost;

        public bool OpenCity(CityData c)
        {
            if (!CanOpenCity(c) || !Pay(c.OpenCost)) return false;
            OpenCityInternal(c);
            MoveTo(c);
            return true;
        }

        public void MoveTo(CityData c)
        {
            if (!IsCityOpen(c.Id) || Save.cityId == c.Id) return;
            Save.cityId = c.Id;
            Touch();
            CityChanged?.Invoke(c);
        }

        /// <summary>지금 보고 있지 않은 지점들이 벌어다 주는 초당 수익.</summary>
        public double BranchIncome
        {
            get
            {
                double s = 0;
                foreach (var c in Save.cities) if (c.id != Save.cityId) s += c.incomePerSec;
                return s * GameData.Config.F("branch_rate", .3f);
            }
        }

        // ── 단골 ─────────────────────────────────────────
        public RegularSave Regular(string id)
        {
            var r = Save.regulars.Find(x => x.id == id);
            if (r == null) Save.regulars.Add(r = new RegularSave { id = id });
            return r;
        }

        public bool IsRegular(string id) => (Save.regulars.Find(x => x.id == id)?.hearts ?? 0) >= GameData.Config.I("regular_hearts", 3);

        public int RegularCount
        {
            get { int n = 0; foreach (var r in Save.regulars) if (r.hearts >= GameData.Config.I("regular_hearts", 3)) n++; return n; }
        }

        // ── 목표 ─────────────────────────────────────────
        public GoalData Goal => Save.goalIndex < GameData.Goals.Count ? GameData.Goals[Save.goalIndex] : null;

        public int GoalProgress(GoalData g)
        {
            switch (g.Type)
            {
                case "sell": return Sales(g.Arg);
                case "unlock": return IsUnlocked(g.Arg) ? 1 : 0;
                case "board": return Board.Count;
                case "feature": return Save.featurePicks;
                case "upgrade":
                    int best = 0;
                    foreach (var c in Save.cities) best = Math.Max(best, UpgradeLevel(g.Arg, c));
                    return best;
                case "level": return IsUnlocked(g.Arg) ? MenuLevel(g.Arg) : 0;
                case "buzz": return (int)(CityOf(g.Arg)?.buzz ?? 0);
                case "recipes": return Save.menus.Count;
                case "regular": return RegularCount;
                case "viral": return Save.viralCount;
                case "served": return Save.served;
                case "city": return IsCityOpen(g.Arg) ? 1 : 0;
                default: return 0;
            }
        }

        public bool GoalDone => Goal != null && GoalProgress(Goal) >= Goal.Count;

        public bool ClaimGoal()
        {
            if (!GoalDone) return false;
            var g = Goal;
            AddEuro(g.Reward);
            Save.goalIndex++;
            Touch();
            GoalClaimed?.Invoke(g);
            return true;
        }

        // ── 방치 수익·출석 ────────────────────────────────
        public double TotalIncomePerSec { get { double s = 0; foreach (var c in Save.cities) s += c.incomePerSec; return s; } }

        /// <summary>자리를 비운 동안의 수익. 상한 시간(offline_cap_hours)까지만 쌓인다.</summary>
        public double OfflineIncome(out double seconds)
        {
            var cfg = GameData.Config;
            seconds = Math.Max(0, Clock() - Save.lastSeen);
            double counted = Math.Min(seconds, cfg.F("offline_cap_hours", 4) * 3600);
            return seconds < 60 ? 0 : Math.Floor(TotalIncomePerSec * cfg.F("offline_rate", .35f) * counted);
        }

        public bool CanAttend => Save.lastAttendDay != Today().ToString("yyyy-MM-dd");

        /// <summary>오늘 받으면 며칠째인지(1~7). 하루라도 거르면 1일차로 돌아간다.</summary>
        public int AttendDayIfClaimed =>
            Save.lastAttendDay == Today().AddDays(-1).ToString("yyyy-MM-dd") ? Save.attendStreak % 7 + 1 : 1;

        public long AttendReward(int day) => (long)(Math.Round(Math.Max(5, TotalIncomePerSec * 25) * day / 5.0) * 5) * (day == 7 ? 3 : 1);

        public long ClaimAttend()
        {
            if (!CanAttend) return 0;
            int day = AttendDayIfClaimed;
            long r = AttendReward(day);
            Save.attendStreak = day;
            Save.lastAttendDay = Today().ToString("yyyy-MM-dd");
            AddEuro(r);
            Touch();
            return r;
        }

        public void Tick(float dt)
        {
            UpdateResearch();
            AddEuro(BranchIncome * dt);
        }
    }
}
