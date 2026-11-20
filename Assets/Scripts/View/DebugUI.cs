using System.Collections.Generic;
using KFood.Core;
using KFood.Data;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace KFood.View
{
    public class DebugUI : MonoBehaviour
    {
        class MenuRow
        {
            public MenuData Menu;
            public Text Label;
            public Button Button;
            public Text ButtonLabel;
            public Image ButtonImage;
        }

        GameState state;
        RestaurantLoop loop;
        ResearchManager research;

        Text cityText, euroText, buzzText, queueText, cookText, bubbleText, researchText;
        Button cityUnlockBtn;
        Text cityUnlockBtnLabel;
        Image cityUnlockBtnImg;

        RectTransform cookBarFill, researchBarFill;
        readonly List<MenuRow> rows = new List<MenuRow>();

        static readonly Color ColBg = new Color(0.12f, 0.10f, 0.09f);
        static readonly Color ColPanel = new Color(0.18f, 0.16f, 0.15f);
        static readonly Color ColBubble = new Color(0.22f, 0.20f, 0.18f);
        static readonly Color ColBarBg = new Color(0.25f, 0.22f, 0.20f);
        static readonly Color ColCook = new Color(0.95f, 0.55f, 0.25f);
        static readonly Color ColResearch = new Color(0.35f, 0.70f, 0.95f);
        static readonly Color ColTap = new Color(0.85f, 0.35f, 0.25f);
        static readonly Color ColBtnOn = new Color(0.30f, 0.60f, 0.40f);
        static readonly Color ColCityOn = new Color(0.75f, 0.45f, 0.85f);
        static readonly Color ColBtnOff = new Color(0.28f, 0.26f, 0.25f);
        static readonly Color ColGold = new Color(1f, 0.90f, 0.50f);
        static readonly Color ColBuzz = new Color(1f, 0.65f, 0.75f);
        static readonly Color ColDim = new Color(0.60f, 0.58f, 0.56f);

        static Font uiFont;
        static Font UiFont
        {
            get
            {
                if (uiFont == null)
                    uiFont = Font.CreateDynamicFontFromOSFont(
                        new[] { "Apple SD Gothic Neo", "Malgun Gothic", "NanumGothic", "Noto Sans CJK KR", "Arial" }, 32);
                return uiFont;
            }
        }

        public void Init(GameState s, RestaurantLoop l, ResearchManager r)
        {
            state = s;
            loop = l;
            research = r;
            BuildUI();
        }

        void BuildUI()
        {
            EnsureEventSystem();
            Transform root = MakeCanvas();

            MakeImage(root, "Background", new Vector2(0, 0), new Vector2(1, 1), ColBg).raycastTarget = false;

            cityText = MakeText(root, "City", new Vector2(0.05f, 0.935f), new Vector2(0.58f, 0.980f), 42, TextAnchor.MiddleLeft, Color.white);
            cityUnlockBtnImg = MakeImage(root, "CityUnlockBtn", new Vector2(0.60f, 0.935f), new Vector2(0.95f, 0.980f), ColBtnOff);
            cityUnlockBtn = cityUnlockBtnImg.gameObject.AddComponent<Button>();
            cityUnlockBtn.targetGraphic = cityUnlockBtnImg;
            cityUnlockBtn.onClick.AddListener(() => state.TryUnlockNextCity());
            cityUnlockBtnLabel = MakeText(cityUnlockBtnImg.transform, "Label", Vector2.zero, Vector2.one, 30, TextAnchor.MiddleCenter, Color.white);

            euroText = MakeText(root, "Euro", new Vector2(0.05f, 0.875f), new Vector2(0.52f, 0.930f), 64, TextAnchor.MiddleLeft, ColGold);
            buzzText = MakeText(root, "Buzz", new Vector2(0.53f, 0.875f), new Vector2(0.95f, 0.930f), 48, TextAnchor.MiddleRight, ColBuzz);

            queueText = MakeText(root, "Queue", new Vector2(0.05f, 0.830f), new Vector2(0.95f, 0.870f), 36, TextAnchor.MiddleLeft, Color.white);
            cookText = MakeText(root, "Cook", new Vector2(0.05f, 0.785f), new Vector2(0.95f, 0.825f), 36, TextAnchor.MiddleLeft, Color.white);
            cookBarFill = MakeBar(root, "CookBar", 0.755f, 0.780f, ColCook);

            var bubblePanel = MakeImage(root, "BubblePanel", new Vector2(0.05f, 0.675f), new Vector2(0.95f, 0.745f), ColBubble);
            bubblePanel.raycastTarget = false;
            bubbleText = MakeText(bubblePanel.transform, "BubbleText", new Vector2(0.03f, 0.05f), new Vector2(0.97f, 0.95f), 32, TextAnchor.MiddleLeft, Color.white);

            var tapImg = MakeImage(root, "TapButton", new Vector2(0.05f, 0.565f), new Vector2(0.95f, 0.665f), ColTap);
            var tapBtn = tapImg.gameObject.AddComponent<Button>();
            tapBtn.targetGraphic = tapImg;
            tapBtn.onClick.AddListener(loop.Tap);
            MakeText(tapImg.transform, "Label", Vector2.zero, Vector2.one, 54, TextAnchor.MiddleCenter, Color.white).text = "탭! 조리 가속";

            researchText = MakeText(root, "Research", new Vector2(0.05f, 0.510f), new Vector2(0.95f, 0.550f), 36, TextAnchor.MiddleLeft, ColResearch);
            researchBarFill = MakeBar(root, "ResearchBar", 0.482f, 0.505f, ColResearch);

            const float top = 0.465f, rowH = 0.068f, gap = 0.008f;
            for (int i = 0; i < GameData.Menus.Count; i++)
            {
                var menu = GameData.Menus[i];
                float yMax = top - i * (rowH + gap);
                float yMin = yMax - rowH;
                if (yMin < 0.02f) break;

                var panel = MakeImage(root, "Row_" + menu.Id, new Vector2(0.05f, yMin), new Vector2(0.95f, yMax), ColPanel);
                panel.raycastTarget = false;

                var label = MakeText(panel.transform, "Label", new Vector2(0.02f, 0f), new Vector2(0.70f, 1f), 32, TextAnchor.MiddleLeft, Color.white);

                var btnImg = MakeImage(panel.transform, "Btn", new Vector2(0.72f, 0.12f), new Vector2(0.98f, 0.88f), ColBtnOff);
                var btn = btnImg.gameObject.AddComponent<Button>();
                btn.targetGraphic = btnImg;
                var btnLabel = MakeText(btnImg.transform, "BtnLabel", Vector2.zero, Vector2.one, 30, TextAnchor.MiddleCenter, Color.white);

                var captured = menu;
                btn.onClick.AddListener(() => research.TryStart(captured));

                rows.Add(new MenuRow { Menu = menu, Label = label, Button = btn, ButtonLabel = btnLabel, ButtonImage = btnImg });
            }
        }

        void Update()
        {
            if (state == null || euroText == null) return;

            var curCity = state.CurrentCity;
            cityText.text = curCity != null
                ? $"📍 {curCity.Name} (관광객 {curCity.TouristRatio * 100f:0}%)"
                : "도시 없음";

            var nextCity = state.NextCity;
            if (nextCity != null)
            {
                bool canUnlock = state.CanUnlockNextCity();
                cityUnlockBtn.interactable = canUnlock;
                cityUnlockBtnImg.color = canUnlock ? ColCityOn : ColBtnOff;
                cityUnlockBtnLabel.color = canUnlock ? Color.white : ColDim;
                cityUnlockBtnLabel.text = canUnlock
                    ? $"{nextCity.Name} 진출!"
                    : $"{nextCity.Name} ({state.Buzz}/{nextCity.UnlockBuzz})";
            }
            else
            {
                cityUnlockBtn.interactable = false;
                cityUnlockBtnImg.color = ColBtnOff;
                cityUnlockBtnLabel.color = ColDim;
                cityUnlockBtnLabel.text = "최종 도시 달성";
            }

            euroText.text = "€ " + state.Euro.ToString("N0");
            buzzText.text = $"🔥 화제성 {state.Buzz:N0}";
            queueText.text = $"대기 손님 {loop.QueueCount}/{loop.MaxQueue}    누적 판매 {loop.TotalServed}";

            if (loop.CurrentOrder != null)
            {
                var o = loop.CurrentOrder;
                string rev = o.IsRevisit ? "[단골] " : "";
                cookText.text = $"조리 중: {rev}[{o.TraitLabel} {o.TypeLabel}] {o.Menu.Name}";
            }
            else
            {
                cookText.text = "대기 중";
            }

            cookBarFill.anchorMax = new Vector2(loop.Progress01, 1f);
            bubbleText.text = loop.LastBubble;

            if (research.IsResearching)
            {
                string name = GameData.MenuById.TryGetValue(research.ResearchingId, out var rm) ? rm.Name : research.ResearchingId;
                researchText.text = $"연구 중: {name}  {research.Remaining:0.0}초 남음";
                researchBarFill.anchorMax = new Vector2(research.Progress01, 1f);
            }
            else
            {
                researchText.text = "연구 중인 레시피 없음";
                researchBarFill.anchorMax = new Vector2(0f, 1f);
            }

            foreach (var row in rows) UpdateRow(row);
        }

        void UpdateRow(MenuRow row)
        {
            var m = row.Menu;

            if (state.IsUnlocked(m.Id))
            {
                row.Label.color = Color.white;
                row.Label.text = $"{m.Name}   €{m.Price}   조리 {m.CookTime:0.#}초   판매 {state.GetMastery(m.Id)}";
                SetButton(row, false, "해금됨", ColBtnOff);
                return;
            }

            if (research.ResearchingId == m.Id)
            {
                row.Label.color = ColResearch;
                row.Label.text = $"{m.Name}   연구 중";
                SetButton(row, false, "연구 중", ColBtnOff);
                return;
            }

            if (!research.IsAvailable(m))
            {
                row.Label.color = ColDim;
                string prereqName = GameData.MenuById.TryGetValue(m.PrereqMenu, out var pm) ? pm.Name : m.PrereqMenu;
                row.Label.text = state.IsUnlocked(m.PrereqMenu)
                    ? $"??? — {prereqName} 숙련도 {state.GetMastery(m.PrereqMenu)}/{m.PrereqMastery}"
                    : "??? — 이전 메뉴 먼저 해금";
                SetButton(row, false, "잠김", ColBtnOff);
                return;
            }

            bool canStart = research.CanStart(m);
            row.Label.color = Color.white;
            row.Label.text = $"{m.Name}   연구 €{m.ResearchCost}   {m.ResearchTime:0.#}초";
            SetButton(row, canStart, canStart ? "연구" : (state.Euro < m.ResearchCost ? "돈 부족" : "대기"),
                      canStart ? ColBtnOn : ColBtnOff);
        }

        static void SetButton(MenuRow row, bool on, string label, Color color)
        {
            row.Button.interactable = on;
            row.ButtonImage.color = color;
            row.ButtonLabel.text = label;
            row.ButtonLabel.color = on ? Color.white : ColDim;
        }

        Transform MakeCanvas()
        {
            var go = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(transform, false);
            go.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;
            return go.transform;
        }

        RectTransform MakeBar(Transform parent, string name, float yMin, float yMax, Color fillColor)
        {
            var bg = MakeImage(parent, name, new Vector2(0.05f, yMin), new Vector2(0.95f, yMax), ColBarBg);
            bg.raycastTarget = false;
            var fill = MakeImage(bg.transform, "Fill", new Vector2(0, 0), new Vector2(0, 1), fillColor);
            fill.raycastTarget = false;
            return fill.rectTransform;
        }

        static void EnsureEventSystem()
        {
            if (FindFirstObjectByType<EventSystem>() != null) return;

            var es = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            var module = es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            module.AssignDefaultActions();
#else
            es.AddComponent<StandaloneInputModule>();
#endif
        }

        static Image MakeImage(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var img = go.GetComponent<Image>();
            img.color = color;
            return img;
        }

        static Text MakeText(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, int size, TextAnchor anchor, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var t = go.GetComponent<Text>();
            t.font = UiFont;
            t.fontSize = size;
            t.alignment = anchor;
            t.color = color;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }
    }
}
