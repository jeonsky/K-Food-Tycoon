using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace KFood.Data
{
    /// <summary>손님 성향. 화면에서는 동물 종류로 보인다. (모험파=강아지, 보수파=고양이, 미식파=여우)</summary>
    public enum Trait { Adventurer, Conservative, Gourmet }

    public class MenuData
    {
        public string Id, Name, Taste, Prereq, City, Desc;
        public int Tier, Price, PrereqLevel, ResearchCost;
        public float CookTime, ResearchTime;
        public bool Start;
        public bool IsSpecial => City.Length > 0;
    }

    public class CityData
    {
        public string Id, Key, Name, Desc;
        public float TouristRatio, PriceMult;
        public float[] TraitRatio;          // Trait 순서
        public int GoalBuzz, OpenCost;
    }

    public class TasteRow { public int Love; public float Good, Normal, Bad; }

    public class TasteData
    {
        public string Id, Name;
        public readonly TasteRow[] ByTrait = new TasteRow[3];
    }

    public class UpgradeData
    {
        public string Id, Name, Icon, Desc;
        public int Max, BaseCost;
        public float CostMult;
        public long CostAt(int level) => (long)Math.Round(BaseCost * Math.Pow(CostMult, level) / 10.0) * 10;
    }

    public class RegularData { public string Id, City, Name; public Trait Trait; public int Variant; }

    public class GoalData { public string Id, Text, Type, Arg, Panel; public int Count, Reward; }

    public class ReviewLine { public string Grade, Taste, Text; }

    public class GameConfig
    {
        readonly Dictionary<string, string> values = new Dictionary<string, string>();
        public void Clear() => values.Clear();
        public void Set(string key, string value) => values[key] = value;
        public float F(string key, float def) =>
            values.TryGetValue(key, out string s) &&
            float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out float v) ? v : def;
        public int I(string key, int def) => (int)Math.Round(F(key, def));
    }

    /// <summary>CSV에서 읽은 기획 데이터 보관소. 밸런스 수치는 전부 여기(CSV)에서 온다.</summary>
    public static class GameData
    {
        public const int MaxMenuLevel = 5;
        public static readonly int[] LevelSales = { 0, 8, 22, 48, 90 };   // Lv1~5에 필요한 누적 판매량

        public static readonly List<MenuData> Menus = new List<MenuData>();
        public static readonly Dictionary<string, MenuData> MenuById = new Dictionary<string, MenuData>();
        public static readonly List<CityData> Cities = new List<CityData>();
        public static readonly List<TasteData> Tastes = new List<TasteData>();
        public static readonly Dictionary<string, TasteData> TasteById = new Dictionary<string, TasteData>();
        public static readonly List<UpgradeData> Upgrades = new List<UpgradeData>();
        public static readonly List<RegularData> Regulars = new List<RegularData>();
        public static readonly List<GoalData> Goals = new List<GoalData>();
        public static readonly List<ReviewLine> Reviews = new List<ReviewLine>();
        public static readonly GameConfig Config = new GameConfig();

        public static CityData City(string id) => Cities.Find(c => c.Id == id) ?? Cities[0];
        public static UpgradeData Upgrade(string id) => Upgrades.Find(u => u.Id == id);

        /// <param name="read">테이블 이름 → 행 목록. 비우면 Resources/Data에서 읽는다. (에디터 밖 시뮬레이션용)</param>
        public static void Load(Func<string, List<CsvRow>> read = null)
        {
            read ??= name => CsvTable.Load("Data/" + name);
            Menus.Clear(); MenuById.Clear(); Cities.Clear(); Tastes.Clear(); TasteById.Clear();
            Upgrades.Clear(); Regulars.Clear(); Goals.Clear(); Reviews.Clear(); Config.Clear();

            foreach (var r in read("settings")) Config.Set(r.Str("key"), r.Str("value"));

            foreach (var r in read("menus"))
            {
                var m = new MenuData
                {
                    Id = r.Str("id"), Name = r.Str("name"), Taste = r.Str("taste"), Tier = r.Int("tier"),
                    Price = r.Int("price"), CookTime = r.Float("cook_time", 3f), Prereq = r.Str("prereq"),
                    PrereqLevel = r.Int("prereq_level"), ResearchCost = r.Int("research_cost"),
                    ResearchTime = r.Float("research_time"), City = r.Str("city"), Start = r.Bool("start"), Desc = r.Str("desc")
                };
                Menus.Add(m);
                MenuById[m.Id] = m;
            }

            foreach (var r in read("cities"))
                Cities.Add(new CityData
                {
                    Id = r.Str("id"), Key = r.Str("key"), Name = r.Str("name"), Desc = r.Str("desc"),
                    TouristRatio = r.Float("tourist_ratio"), PriceMult = r.Float("price_mult", 1f),
                    TraitRatio = new[] { r.Float("adventurer"), r.Float("conservative"), r.Float("gourmet") },
                    GoalBuzz = r.Int("goal_buzz"), OpenCost = r.Int("open_cost")
                });

            foreach (var r in read("tastes"))
            {
                string id = r.Str("taste");
                if (!TasteById.TryGetValue(id, out var t))
                {
                    t = new TasteData { Id = id, Name = r.Str("name") };
                    Tastes.Add(t);
                    TasteById[id] = t;
                }
                t.ByTrait[(int)ParseTrait(r.Str("trait"))] = new TasteRow
                { Love = r.Int("love"), Good = r.Float("good"), Normal = r.Float("normal"), Bad = r.Float("bad") };
            }

            foreach (var r in read("upgrades"))
                Upgrades.Add(new UpgradeData
                {
                    Id = r.Str("id"), Name = r.Str("name"), Icon = r.Str("icon"), Max = r.Int("max"),
                    BaseCost = r.Int("base_cost"), CostMult = r.Float("cost_mult", 2f), Desc = r.Str("desc")
                });

            foreach (var r in read("regulars"))
                Regulars.Add(new RegularData
                { Id = r.Str("id"), City = r.Str("city"), Name = r.Str("name"), Trait = ParseTrait(r.Str("trait")), Variant = r.Int("variant", 1) });

            foreach (var r in read("goals"))
                Goals.Add(new GoalData
                { Id = r.Str("id"), Text = r.Str("text"), Type = r.Str("type"), Arg = r.Str("arg"), Count = r.Int("count", 1), Reward = r.Int("reward"), Panel = r.Str("panel") });

            foreach (var r in read("reviews"))
                Reviews.Add(new ReviewLine { Grade = r.Str("grade"), Taste = r.Str("taste"), Text = r.Str("text") });

            Validate();
        }

        static Trait ParseTrait(string s) => Enum.TryParse(s, true, out Trait t) ? t : Trait.Adventurer;

        static void Validate()
        {
            foreach (var m in Menus)
            {
                if (!TasteById.ContainsKey(m.Taste)) Debug.LogWarning($"[Data] {m.Id}: taste '{m.Taste}' 이(가) tastes.csv에 없음");
                if (m.Prereq.Length > 0 && !MenuById.ContainsKey(m.Prereq)) Debug.LogWarning($"[Data] {m.Id}: prereq '{m.Prereq}' 이(가) menus.csv에 없음");
            }
            foreach (var t in Tastes)
                foreach (var row in t.ByTrait)
                    if (row == null || Math.Abs(row.Good + row.Normal + row.Bad - 1f) > 0.01f)
                        Debug.LogWarning($"[Data] tastes.csv '{t.Id}' 확률 합이 1이 아니거나 빠진 성향이 있음");
            foreach (var c in Cities)
                if (Math.Abs(c.TraitRatio[0] + c.TraitRatio[1] + c.TraitRatio[2] - 1f) > 0.01f)
                    Debug.LogWarning($"[Data] cities.csv '{c.Id}' 성향 비율 합이 1이 아님");
        }
    }
}
