using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace KFood.Data
{
    public enum Trait { Adventurer, Conservative, Gourmet }
    public enum CustomerType { Local, Tourist }
    public enum ReactionGrade { Good, Normal, Bad }

    public class MenuData
    {
        public string Id, Name, Category;
        public bool StartUnlocked;
        public int Price;
        public float CookTime;
        public string PrereqMenu;
        public int PrereqMastery;
        public int ResearchCost;
        public float ResearchTime;
    }

    public class CityData
    {
        public string Id, Name;
        public float TouristRatio;
        public int UnlockBuzz;
        public float Adventurer, Conservative, Gourmet;
    }

    public class ReactionData
    {
        public string MenuId;
        public Trait Trait;
        public float Good, Normal, Bad;
    }

    public class GameConfig
    {
        readonly Dictionary<string, string> values = new Dictionary<string, string>();

        public void Clear() => values.Clear();
        public void Set(string key, string value) => values[key] = value;

        public int Int(string key, int def)
        {
            if (values.TryGetValue(key, out string s) &&
                int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out int v)) return v;
            return def;
        }

        public float Float(string key, float def)
        {
            if (values.TryGetValue(key, out string s) &&
                float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out float v)) return v;
            return def;
        }
    }

    public static class GameData
    {
        public static readonly List<MenuData> Menus = new List<MenuData>();
        public static readonly Dictionary<string, MenuData> MenuById = new Dictionary<string, MenuData>();
        public static readonly List<CityData> Cities = new List<CityData>();
        public static readonly List<ReactionData> Reactions = new List<ReactionData>();
        public static readonly GameConfig Config = new GameConfig();

        public static void Load()
        {
            Menus.Clear(); MenuById.Clear(); Cities.Clear(); Reactions.Clear(); Config.Clear();

            foreach (var r in CsvTable.Load("Data/settings"))
                Config.Set(r.Str("key"), r.Str("value"));

            foreach (var r in CsvTable.Load("Data/menus"))
            {
                string id = r.Str("id");
                if (id.Length == 0) continue;
                var m = new MenuData
                {
                    Id = id,
                    Name = r.Str("name"),
                    Category = r.Str("category"),
                    StartUnlocked = r.Bool("start_unlocked"),
                    Price = r.Int("price"),
                    CookTime = r.Float("cook_time", 1f),
                    PrereqMenu = r.Str("prereq_menu"),
                    PrereqMastery = r.Int("prereq_mastery"),
                    ResearchCost = r.Int("research_cost"),
                    ResearchTime = r.Float("research_time"),
                };
                Menus.Add(m);
                MenuById[m.Id] = m;
            }

            foreach (var r in CsvTable.Load("Data/cities"))
            {
                string id = r.Str("id");
                if (id.Length == 0) continue;
                Cities.Add(new CityData
                {
                    Id = id,
                    Name = r.Str("name"),
                    TouristRatio = r.Float("tourist_ratio"),
                    UnlockBuzz = r.Int("unlock_buzz"),
                    Adventurer = r.Float("adventurer"),
                    Conservative = r.Float("conservative"),
                    Gourmet = r.Float("gourmet"),
                });
            }

            foreach (var r in CsvTable.Load("Data/reactions"))
            {
                if (!Enum.TryParse(r.Str("trait"), true, out Trait trait))
                {
                    Debug.LogWarning($"[Data] reactions {r.Line}행: 알 수 없는 trait '{r.Str("trait")}'");
                    continue;
                }
                Reactions.Add(new ReactionData
                {
                    MenuId = r.Str("menu_id"),
                    Trait = trait,
                    Good = r.Float("good"),
                    Normal = r.Float("normal"),
                    Bad = r.Float("bad"),
                });
            }

            Validate();
            Debug.Log($"[Data] 메뉴 {Menus.Count}, 도시 {Cities.Count}, 반응 {Reactions.Count}개 로드");
        }

        public static ReactionData GetReaction(string menuId, Trait trait)
        {
            foreach (var r in Reactions)
                if (r.MenuId == menuId && r.Trait == trait) return r;
            return null;
        }

        static void Validate()
        {
            bool hasStart = false;
            foreach (var m in Menus) if (m.StartUnlocked) hasStart = true;
            if (!hasStart) Debug.LogWarning("[Data] start_unlocked 메뉴가 하나도 없음");

            foreach (var m in Menus)
                if (m.PrereqMenu.Length > 0 && !MenuById.ContainsKey(m.PrereqMenu))
                    Debug.LogWarning($"[Data] 메뉴 {m.Id}: prereq_menu '{m.PrereqMenu}' 이(가) menus.csv에 없음");

            foreach (var rc in Reactions)
            {
                float sum = rc.Good + rc.Normal + rc.Bad;
                if (Mathf.Abs(sum - 1f) > 0.01f)
                    Debug.LogWarning($"[Data] 반응 확률 합이 1이 아님: {rc.MenuId}/{rc.Trait} = {sum}");
                if (!MenuById.ContainsKey(rc.MenuId))
                    Debug.LogWarning($"[Data] reactions의 menu_id '{rc.MenuId}' 이(가) menus.csv에 없음");
            }

            foreach (var c in Cities)
            {
                float sum = c.Adventurer + c.Conservative + c.Gourmet;
                if (Mathf.Abs(sum - 1f) > 0.01f)
                    Debug.LogWarning($"[Data] 도시 {c.Id} 성향 구성비 합이 1이 아님: {sum}");
            }
        }
    }
}
