using System.Collections.Generic;
using KFood.Data;
using UnityEngine;

namespace KFood.Core
{
    public class CustomerOrder
    {
        public MenuData Menu;
        public Trait Trait;
        public bool IsTourist;
        public bool IsRevisit;

        public string TraitLabel => Trait switch
        {
            Trait.Adventurer => "모험가",
            Trait.Conservative => "보수파",
            Trait.Gourmet => "미식가",
            _ => Trait.ToString()
        };

        public string TypeLabel => IsTourist ? "관광객" : "현지인";
    }

    /// <summary>
    /// 코어 루프(KR-3) + 손님 성향/반응/화제성(KR-5) + 도시 진행 연동(KR-6) + 카드 확인 게이트.
    /// </summary>
    public class RestaurantLoop : MonoBehaviour
    {
        GameState state;
        readonly Queue<CustomerOrder> queue = new Queue<CustomerOrder>();
        readonly HashSet<string> visitedMenus = new HashSet<string>();

        CustomerOrder currentOrder;
        float cookElapsed;
        float spawnTimer;

        float customerInterval;
        float tapSeconds;
        float autoSpeed;
        int maxQueue;

        public int QueueCount => queue.Count;
        public int MaxQueue => maxQueue;
        public CustomerOrder CurrentOrder => currentOrder;
        public MenuData Current => currentOrder?.Menu;
        public string LastBubble { get; private set; } = "손님을 기다리는 중...";
        public int TotalServed { get; private set; }
        public float Progress01 =>
            currentOrder == null ? 0f : Mathf.Clamp01(cookElapsed / Mathf.Max(0.1f, currentOrder.Menu.CookTime));

        /// <summary>줄 서 있는 손님을 dst에 순서대로 추가한다. (UI가 손님 머리 위 라벨을 그릴 때 사용)</summary>
        public void CopyPending(List<CustomerOrder> dst)
        {
            foreach (var o in queue) dst.Add(o);
        }

        public void Init(GameState s)
        {
            state = s;
            queue.Clear();
            visitedMenus.Clear();
            currentOrder = null;
            cookElapsed = 0f;
            spawnTimer = 0f;
            TotalServed = 0;
            LastBubble = "손님을 기다리는 중...";

            var cfg = GameData.Config;
            customerInterval = Mathf.Max(0.5f, cfg.Float("customer_interval", 4f));
            maxQueue = Mathf.Max(1, cfg.Int("max_queue", 5));
            tapSeconds = Mathf.Max(0f, cfg.Float("tap_cook_seconds", 0.5f));
            autoSpeed = Mathf.Max(0f, cfg.Float("auto_cook_speed", 1f));
        }

        void Update()
        {
            if (state == null) return;
            float dt = Time.deltaTime;
            if (!state.HasPendingCard)
                Spawn(dt);
            Cook(dt * autoSpeed);
        }

        public void Tap()
        {
            if (state == null) return;
            Cook(tapSeconds);
        }

        void Spawn(float dt)
        {
            spawnTimer += dt;
            if (spawnTimer < customerInterval) return;
            spawnTimer -= customerInterval;

            if (queue.Count >= maxQueue) return;
            MenuData menu = PickMenu();
            if (menu == null) return;

            var city = state.CurrentCity;
            bool isTourist = city != null && Random.value < city.TouristRatio;
            Trait trait = PickTrait(city);
            bool isRevisit = visitedMenus.Contains(menu.Id);

            queue.Enqueue(new CustomerOrder
            {
                Menu = menu,
                Trait = trait,
                IsTourist = isTourist,
                IsRevisit = isRevisit
            });
        }

        void Cook(float seconds)
        {
            if (currentOrder == null)
            {
                if (queue.Count == 0) return;
                currentOrder = queue.Dequeue();
                cookElapsed = 0f;
            }

            cookElapsed += seconds;
            if (cookElapsed >= Mathf.Max(0.1f, currentOrder.Menu.CookTime)) Complete();
        }

        void Complete()
        {
            var o = currentOrder;
            var m = o.Menu;
            visitedMenus.Add(m.Id);

            string grade = RollGrade(m.Id, o.Trait);
            float priceMult = grade == "Good" ? 1.25f : (grade == "Bad" ? 0.8f : 1.0f);
            if (o.IsTourist) priceMult *= 1.2f;

            long earnedEuro = Mathf.Max(1, Mathf.RoundToInt(m.Price * priceMult));
            int earnedBuzz = grade == "Good" ? (o.IsTourist ? 15 : 10) : (grade == "Bad" ? 1 : 5);
            if (o.IsRevisit) earnedBuzz += 3;

            state.AddEuro(earnedEuro);
            state.AddBuzz(earnedBuzz);
            state.AddMastery(m.Id);
            TotalServed++;

            string tag = o.IsRevisit ? "단골 " : "";
            string mood = grade == "Good" ? "최고야!" : (grade == "Bad" ? "음... 살짝 아쉬워" : "맛있네!");
            LastBubble = $"{tag}[{o.TraitLabel} {o.TypeLabel}] {m.Name} → {mood} (+€{earnedEuro}, 화제성 +{earnedBuzz})";

            currentOrder = null;
            cookElapsed = 0f;
        }

        string RollGrade(string menuId, Trait trait)
        {
            foreach (var r in GameData.Reactions)
            {
                if (r.MenuId == menuId && r.Trait == trait)
                {
                    float roll = Random.value;
                    if (roll < r.Good) return "Good";
                    if (roll < r.Good + r.Normal) return "Normal";
                    return "Bad";
                }
            }
            return "Normal";
        }

        Trait PickTrait(CityData city)
        {
            if (city == null) return Trait.Adventurer;
            float adv = Mathf.Max(0f, city.Adventurer);
            float con = Mathf.Max(0f, city.Conservative);
            float gou = Mathf.Max(0f, city.Gourmet);
            float total = adv + con + gou;
            if (total <= 0.0001f) return Trait.Adventurer;

            float r = Random.value * total;
            if (r < adv) return Trait.Adventurer;
            if (r < adv + con) return Trait.Conservative;
            return Trait.Gourmet;
        }

        MenuData PickMenu()
        {
            var pool = new List<MenuData>();
            foreach (var m in GameData.Menus)
                if (state.IsActiveMenu(m.Id)) pool.Add(m);
            return pool.Count == 0 ? null : pool[Random.Range(0, pool.Count)];
        }
    }
}
