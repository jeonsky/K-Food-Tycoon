using System.Collections.Generic;
using KFood.Data;

namespace KFood.Core
{
    /// <summary>플레이 중 바뀌는 값(재화, 화제성, 도시 진행, 해금/판매 상태, 숙련도, 카드 큐)을 관리한다.</summary>
    public class GameState
    {
        public long Euro;
        public long Buzz;
        public string CityId = "";
        public readonly HashSet<string> UnlockedMenus = new HashSet<string>();
        public readonly HashSet<string> ActiveMenus = new HashSet<string>();
        public readonly Queue<MenuData> PendingCardMenus = new Queue<MenuData>();
        public readonly Dictionary<string, int> Mastery = new Dictionary<string, int>();

        public bool HasPendingCard => PendingCardMenus.Count > 0;
        public MenuData CurrentPendingCard => PendingCardMenus.Count > 0 ? PendingCardMenus.Peek() : null;

        public CityData CurrentCity
        {
            get
            {
                for (int i = 0; i < GameData.Cities.Count; i++)
                    if (GameData.Cities[i].Id == CityId) return GameData.Cities[i];
                return GameData.Cities.Count > 0 ? GameData.Cities[0] : null;
            }
        }

        public CityData NextCity
        {
            get
            {
                for (int i = 0; i < GameData.Cities.Count; i++)
                {
                    if (GameData.Cities[i].Id == CityId)
                        return i + 1 < GameData.Cities.Count ? GameData.Cities[i + 1] : null;
                }
                return null;
            }
        }

        public void Init()
        {
            Euro = GameData.Config.Int("start_euro", 0);
            Buzz = GameData.Config.Int("start_buzz", 0);
            UnlockedMenus.Clear();
            ActiveMenus.Clear();
            PendingCardMenus.Clear();
            Mastery.Clear();

            foreach (var m in GameData.Menus)
            {
                Mastery[m.Id] = 0;
                if (m.StartUnlocked)
                {
                    UnlockedMenus.Add(m.Id);
                    PendingCardMenus.Enqueue(m);
                }
            }
            CityId = GameData.Cities.Count > 0 ? GameData.Cities[0].Id : "";
        }

        public bool IsUnlocked(string menuId) => UnlockedMenus.Contains(menuId);

        public bool IsActiveMenu(string menuId) => ActiveMenus.Contains(menuId);

        public int GetMastery(string menuId) => Mastery.TryGetValue(menuId, out int v) ? v : 0;

        public void AddEuro(long amount) => Euro += amount;

        public void AddBuzz(long amount) => Buzz += amount;

        public void AddMastery(string menuId, int amount = 1) => Mastery[menuId] = GetMastery(menuId) + amount;

        public void Unlock(string menuId)
        {
            if (!UnlockedMenus.Add(menuId)) return;
            if (GameData.MenuById.TryGetValue(menuId, out var menu))
                PendingCardMenus.Enqueue(menu);
        }

        public MenuData ConfirmCurrentCard()
        {
            if (PendingCardMenus.Count == 0) return null;
            MenuData confirmed = PendingCardMenus.Dequeue();
            ActiveMenus.Add(confirmed.Id);
            return confirmed;
        }

        public bool CanUnlockNextCity()
        {
            var next = NextCity;
            return next != null && Buzz >= next.UnlockBuzz;
        }

        public bool TryUnlockNextCity()
        {
            var next = NextCity;
            if (next == null || Buzz < next.UnlockBuzz) return false;
            CityId = next.Id;
            return true;
        }
    }
}
