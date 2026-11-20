using System.Collections.Generic;
using KFood.Data;
using UnityEngine;

namespace KFood.Core
{
    public class GameState
    {
        public long Euro;
        public int Buzz;
        public string CityId = "";
        public readonly HashSet<string> UnlockedMenus = new HashSet<string>();
        public readonly HashSet<string> UnlockedCities = new HashSet<string>();
        public readonly Dictionary<string, int> Mastery = new Dictionary<string, int>();

        public void Init()
        {
            Euro = GameData.Config.Int("start_euro", 0);
            Buzz = 0;
            UnlockedMenus.Clear();
            UnlockedCities.Clear();
            Mastery.Clear();

            foreach (var m in GameData.Menus)
            {
                Mastery[m.Id] = 0;
                if (m.StartUnlocked) UnlockedMenus.Add(m.Id);
            }

            if (GameData.Cities.Count > 0)
            {
                CityId = GameData.Cities[0].Id;
                UnlockedCities.Add(CityId);
            }
        }

        public CityData CurrentCity
        {
            get
            {
                foreach (var c in GameData.Cities)
                    if (c.Id == CityId) return c;
                return GameData.Cities.Count > 0 ? GameData.Cities[0] : null;
            }
        }

        public CityData NextCity
        {
            get
            {
                for (int i = 0; i < GameData.Cities.Count - 1; i++)
                    if (GameData.Cities[i].Id == CityId) return GameData.Cities[i + 1];
                return null;
            }
        }

        public bool IsUnlocked(string menuId) => UnlockedMenus.Contains(menuId);
        public bool IsCityUnlocked(string cityId) => UnlockedCities.Contains(cityId);
        public int GetMastery(string menuId) => Mastery.TryGetValue(menuId, out int v) ? v : 0;

        public void AddEuro(long amount) => Euro += amount;
        public void AddBuzz(int amount) => Buzz = Mathf.Max(0, Buzz + amount);
        public void AddMastery(string menuId, int amount = 1) => Mastery[menuId] = GetMastery(menuId) + amount;
        public void Unlock(string menuId) => UnlockedMenus.Add(menuId);

        public bool CanUnlockNextCity()
        {
            var next = NextCity;
            return next != null && !IsCityUnlocked(next.Id) && Buzz >= next.UnlockBuzz;
        }

        public bool TryUnlockNextCity()
        {
            if (!CanUnlockNextCity()) return false;
            var next = NextCity;
            UnlockedCities.Add(next.Id);
            CityId = next.Id;
            Debug.Log($"[City] {next.Name} 해금 및 진출 완료! (달성 화제성: {Buzz})");
            return true;
        }
    }
}
