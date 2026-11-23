using KFood.Data;
using UnityEngine;

namespace KFood.Core
{
    /// <summary>
    /// KR-4: 메뉴별 숙련도 → 레시피 연구(유로 + 타이머) → 해금.
    /// 연구 슬롯은 1개. 한 번에 하나만 연구한다.
    /// </summary>
    public class ResearchManager : MonoBehaviour
    {
        GameState state;

        public string ResearchingId { get; private set; }
        public float Remaining { get; private set; }
        float total;

        public bool IsResearching => !string.IsNullOrEmpty(ResearchingId);
        public float Progress01 => IsResearching ? Mathf.Clamp01(1f - Remaining / total) : 0f;

        public void Init(GameState s) => state = s;

        void Update()
        {
            if (!IsResearching) return;
            Remaining -= Time.deltaTime;
            if (Remaining <= 0f) Complete();
        }

        /// <summary>선행 메뉴 숙련도를 채웠는지. 돈은 따지지 않는다.</summary>
        public bool IsAvailable(MenuData m)
        {
            if (state.IsUnlocked(m.Id)) return false;
            if (m.PrereqMenu.Length == 0) return true;
            if (!state.IsUnlocked(m.PrereqMenu)) return false;
            return state.GetMastery(m.PrereqMenu) >= m.PrereqMastery;
        }

        /// <summary>지금 연구를 시작할 수 있는지. 슬롯 + 숙련도 + 돈.</summary>
        public bool CanStart(MenuData m) => !IsResearching && IsAvailable(m) && state.Euro >= m.ResearchCost;

        public bool TryStart(MenuData m)
        {
            if (!CanStart(m)) return false;
            state.AddEuro(-m.ResearchCost);
            ResearchingId = m.Id;
            total = Mathf.Max(0.1f, m.ResearchTime);
            Remaining = total;
            Debug.Log($"[Research] {m.Name} 연구 시작 (€{m.ResearchCost}, {m.ResearchTime:0.#}초)");
            return true;
        }

        void Complete()
        {
            string id = ResearchingId;
            ResearchingId = null;
            Remaining = 0f;
            state.Unlock(id);
            string name = GameData.MenuById.TryGetValue(id, out var m) ? m.Name : id;
            Debug.Log($"[Research] {name} 해금 완료");
        }
    }
}
