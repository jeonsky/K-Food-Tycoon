using System.Collections.Generic;
using KFood.Data;

namespace KFood.Core
{
    /// <summary>플레이 중 바뀌는 값(재화, 해금 상태, 숙련도)만 들고 있는다.</summary>
    public class GameState
    {
        public long Euro;
        public string CityId = "";
        public readonly HashSet<string> UnlockedMenus = new HashSet<string>();
        public readonly Dictionary<string, int> Mastery = new Dictionary<string, int>();

        public void Init()
        {
            Euro = GameData.Config.Int("start_euro", 0);
            UnlockedMenus.Clear();
            Mastery.Clear();

            foreach (var m in GameData.Menus)
            {
                Mastery[m.Id] = 0;
                if (m.StartUnlocked) UnlockedMenus.Add(m.Id);
            }
            CityId = GameData.Cities.Count > 0 ? GameData.Cities[0].Id : "";
        }

        public bool IsUnlocked(string menuId) => UnlockedMenus.Contains(menuId);

        public int GetMastery(string menuId) => Mastery.TryGetValue(menuId, out int v) ? v : 0;

        public void AddEuro(long amount) => Euro += amount;

        public void AddMastery(string menuId, int amount = 1) => Mastery[menuId] = GetMastery(menuId) + amount;

        public void Unlock(string menuId) => UnlockedMenus.Add(menuId);
    }
}
