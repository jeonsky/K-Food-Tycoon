using System.Collections.Generic;
using KFood.Data;
using UnityEngine;

namespace KFood.Core
{
    /// <summary>
    /// 코어 루프(KR-3): 손님 유입 → 조리(자동 + 탭 가속) → 유로 정산.
    /// 조리대는 1개. 손님은 해금된 메뉴 중 하나를 무작위로 주문한다.
    /// </summary>
    public class RestaurantLoop : MonoBehaviour
    {
        GameState state;
        readonly Queue<MenuData> queue = new Queue<MenuData>();
        MenuData current;
        float cookElapsed;
        float spawnTimer;

        float customerInterval;
        float tapSeconds;
        float autoSpeed;
        int maxQueue;

        public int QueueCount => queue.Count;
        public int MaxQueue => maxQueue;
        public MenuData Current => current;
        public int TotalServed { get; private set; }
        public float Progress01 =>
            current == null ? 0f : Mathf.Clamp01(cookElapsed / Mathf.Max(0.1f, current.CookTime));

        public void Init(GameState s)
        {
            state = s;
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
            Spawn(dt);
            Cook(dt * autoSpeed);
        }

        /// <summary>탭 버튼에서 호출. 조리 시간을 tap_cook_seconds 만큼 앞당긴다.</summary>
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
            MenuData order = PickMenu();
            if (order != null) queue.Enqueue(order);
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
            if (cookElapsed >= Mathf.Max(0.1f, current.CookTime)) Complete();
        }

        void Complete()
        {
            state.AddEuro(current.Price);
            state.AddMastery(current.Id);
            TotalServed++;
            current = null;
            cookElapsed = 0f;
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
