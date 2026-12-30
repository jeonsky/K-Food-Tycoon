using System;
using System.Collections.Generic;

namespace KFood.Core
{
    [Serializable] public class MenuSave { public string id; public int sales; }
    [Serializable] public class UpgradeSave { public string id; public int level; }
    [Serializable] public class RegularSave { public string id; public int hearts; public int visits; }

    /// <summary>도시마다 매장이 하나씩. 시설과 메뉴판, 화제성은 도시별로 따로 쌓인다.</summary>
    [Serializable]
    public class CitySave
    {
        public string id;
        public double buzz;
        public double incomePerSec;                 // 최근 매출 속도. 지점/오프라인 수익 계산에 쓴다.
        public bool goalCleared;
        public List<string> board = new List<string>();
        public List<UpgradeSave> upgrades = new List<UpgradeSave>();
    }

    /// <summary>저장되는 값 전부. JsonUtility로 직렬화하므로 필드만 둔다.</summary>
    [Serializable]
    public class SaveData
    {
        public int version = 2;
        public double euro;
        public string cityId = "";
        public List<MenuSave> menus = new List<MenuSave>();
        public List<CitySave> cities = new List<CitySave>();
        public List<RegularSave> regulars = new List<RegularSave>();
        public string researchId = "";
        public double researchEndsAt;               // 실제 시각(유닉스 초). 앱을 꺼도 연구가 진행된다.
        public int goalIndex;
        public int served;
        public int viralCount;
        public float viralGauge;
        public double lastSeen;
        public string lastAttendDay = "";
        public int attendStreak;
        public bool muted;
        public bool endingSeen;
        public int featurePicks;                    // 대표 메뉴를 직접 고른 횟수
        public bool reelSeen;                       // 첫 바이럴 화면을 봤는지
        public int timeMode, weatherMode;           // 직접 고른 시간·날씨. 0이면 낮·맑음
    }
}
