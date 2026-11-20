using System.Collections.Generic;
using KFood.Data;
using UnityEngine;

namespace KFood.Core
{
    public class CustomerOrder
    {
        public CustomerType Type;
        public Trait Trait;
        public MenuData Menu;
        public bool IsRevisit;

        public string TypeLabel => Type == CustomerType.Tourist ? "관광객" : "현지인";
        public string TraitLabel => Trait switch
        {
            Trait.Adventurer => "모험파",
            Trait.Conservative => "보수파",
            Trait.Gourmet => "미식파",
            _ => ""
        };
    }

    public class RestaurantLoop : MonoBehaviour
    {
        GameState state;
        readonly Queue<CustomerOrder> queue = new Queue<CustomerOrder>();
        CustomerOrder current;
        float cookElapsed;
        float spawnTimer;

        float customerInterval;
        float tapSeconds;
        float autoSpeed;
        int maxQueue;

        int buzzGood, buzzNormal, buzzBad;
        float touristBuzzMult;
        float localRevisitChance;

        public int QueueCount => queue.Count;
        public int MaxQueue => maxQueue;
        public CustomerOrder CurrentOrder => current;
        public MenuData Current => current?.Menu;
        public int TotalServed { get; private set; }
        public string LastBubble { get; private set; } = "손님을 기다리는 중...";
        public float Progress01 =>
            current == null ? 0f : Mathf.Clamp01(cookElapsed / Mathf.Max(0.1f, current.Menu.CookTime));

        public void Init(GameState s)
        {
            state = s;
            var cfg = GameData.Config;
            customerInterval = Mathf.Max(0.5f, cfg.Float("customer_interval", 4f));
            maxQueue = Mathf.Max(1, cfg.Int("max_queue", 5));
            tapSeconds = Mathf.Max(0f, cfg.Float("tap_cook_seconds", 0.5f));
            autoSpeed = Mathf.Max(0f, cfg.Float("auto_cook_speed", 1f));

            buzzGood = cfg.Int("buzz_good", 10);
            buzzNormal = cfg.Int("buzz_normal", 2);
            buzzBad = cfg.Int("buzz_bad", -5);
            touristBuzzMult = cfg.Float("tourist_buzz_mult", 2.5f);
            localRevisitChance = Mathf.Clamp01(cfg.Float("local_revisit_chance", 0.35f));
        }

        void Update()
        {
            if (state == null) return;
            float dt = Time.deltaTime;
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
            var order = CreateOrder(false);
            if (order != null) queue.Enqueue(order);
        }

        CustomerOrder CreateOrder(bool isRevisit, CustomerType? fixedType = null, Trait? fixedTrait = null)
        {
            MenuData menu = PickMenu();
            if (menu == null) return null;

            var city = state.CurrentCity;
            CustomerType type = fixedType ?? (city != null && Random.value < city.TouristRatio
                ? CustomerType.Tourist
                : CustomerType.Local);

            Trait trait = fixedTrait ?? PickTrait(city);

            return new CustomerOrder
            {
                Type = type,
                Trait = trait,
                Menu = menu,
                IsRevisit = isRevisit
            };
        }

        Trait PickTrait(CityData city)
        {
            if (city == null) return Trait.Adventurer;
            float r = Random.value;
            if (r < city.Adventurer) return Trait.Adventurer;
            if (r < city.Adventurer + city.Conservative) return Trait.Conservative;
            return Trait.Gourmet;
        }

        void Cook(float seconds)
        {
            if (current == null)
            {
                if (queue.Count == 0) return;
                current = queue.Dequeue();
                cookElapsed = 0f;
            }

            cookElapsed += seconds;
            if (cookElapsed >= Mathf.Max(0.1f, current.Menu.CookTime)) Complete();
        }

        void Complete()
        {
            var served = current;
            current = null;
            cookElapsed = 0f;

            state.AddEuro(served.Menu.Price);
            state.AddMastery(served.Menu.Id);
            TotalServed++;

            ReactionGrade grade = RollReaction(served.Menu.Id, served.Trait);
            int baseBuzz = grade switch
            {
                ReactionGrade.Good => buzzGood,
                ReactionGrade.Normal => buzzNormal,
                _ => buzzBad
            };

            float mult = served.Type == CustomerType.Tourist ? touristBuzzMult : 1f;
            int finalBuzz = Mathf.RoundToInt(baseBuzz * mult);
            state.AddBuzz(finalBuzz);

            bool revisited = false;
            if (served.Type == CustomerType.Local && grade != ReactionGrade.Bad && queue.Count < maxQueue)
            {
                if (Random.value < localRevisitChance)
                {
                    var revisitOrder = CreateOrder(true, CustomerType.Local, served.Trait);
                    if (revisitOrder != null)
                    {
                        queue.Enqueue(revisitOrder);
                        revisited = true;
                    }
                }
            }

            string quote = grade switch
            {
                ReactionGrade.Good => "\"신선한 맛인데? 최고야!\"",
                ReactionGrade.Normal => "\"무난하게 먹을 만하네.\"",
                _ => "\"이게 음식이라고? 내 입맛엔 별로...\""
            };

            string buzzStr = finalBuzz >= 0 ? $"+{finalBuzz}" : $"{finalBuzz}";
            string extra = revisited ? " [단골 재방문!]" : (served.Type == CustomerType.Tourist ? " [SNS 업로드]" : "");
            LastBubble = $"[{served.TraitLabel} {served.TypeLabel}] {served.Menu.Name} → {quote} (화제성 {buzzStr}){extra}";
        }

        ReactionGrade RollReaction(string menuId, Trait trait)
        {
            var data = GameData.GetReaction(menuId, trait);
            if (data == null) return ReactionGrade.Normal;

            float r = Random.value;
            if (r < data.Good) return ReactionGrade.Good;
            if (r < data.Good + data.Normal) return ReactionGrade.Normal;
            return ReactionGrade.Bad;
        }

        MenuData PickMenu()
        {
            var pool = new List<MenuData>();
            foreach (var m in GameData.Menus)
                if (state.IsUnlocked(m.Id)) pool.Add(m);
            return pool.Count == 0 ? null : pool[Random.Range(0, pool.Count)];
        }
    }
}
