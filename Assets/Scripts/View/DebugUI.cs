using System.Collections.Generic;
using KFood.Core;
using KFood.Data;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace KFood.View
{
    /// <summary>
    /// 메인 화면 UI.
    /// 배경: 돌바닥 광장 + 멀리 보이는 콜로세움(Resources/UI/rome_bg) 위에 아이소메트릭 가게(Resources/UI/shop_room)를 얹는다.
    /// 좌상단: 다음 해금 메뉴 카드 / 우상단: 재화·조리·도시 / 손님 머리 위: [단골] [성향 방문유형] [주문 메뉴].
    /// 이미지가 없으면 단색으로 대체되므로 Play는 항상 가능하다.
    /// </summary>
    public class DebugUI : MonoBehaviour
    {
        class Chip
        {
            public GameObject Root;
            public Image Bg;
            public Text Label;
        }

        class CustomerSlotUI
        {
            public GameObject Root;
            public RectTransform Avatar;
            public Image AvatarImg;
            public RectTransform LabelRoot;
            public Chip Regular, Type, Menu;
            public RectTransform CookFill;
            public CustomerOrder Shown;
        }

        // 가게 이미지(shop_room.png) 픽셀 기준 크기와 화면 배치
        const float RoomW = 1500f, RoomH = 1060f, RoomScale = 0.95f;
        const float CustW = 210f, CustH = 340f;

        // 손님 발 위치(가게 이미지 왼쪽 아래 기준 px). 0번 = 지금 조리 중인 손님(카운터 앞)
        static readonly Vector2[] SlotFeet =
        {
            new Vector2(706, 502),
            new Vector2(519, 386),
            new Vector2(926, 392),
            new Vector2(1129, 318),
            new Vector2(330, 430),
        };

        GameState state;
        RestaurantLoop loop;
        ResearchManager research;

        // 우측 HUD
        Text euroText, buzzText, cityText, cookText, queueText, bubbleText;
        Button cityUnlockBtn, tapBtn;
        Text cityUnlockBtnLabel;
        Image cityUnlockBtnImg;
        RectTransform cookBarFill;

        // 좌측 상단 해금 카드
        Image targetFoodImg;
        Text targetTitleText, targetSubText, targetProgressText;
        Button targetUnlockBtn;
        Image targetUnlockBtnImg;
        Text targetUnlockBtnLabel;
        RectTransform targetBarFill;
        MenuData currentTargetMenu;

        // 가게 안 손님
        CustomerSlotUI[] customerSlots;
        readonly List<CustomerOrder> shownOrders = new List<CustomerOrder>();

        static readonly Color ColSkyRoma = new Color(0.30f, 0.38f, 0.60f);
        static readonly Color ColShopFloor = new Color(0.90f, 0.76f, 0.58f);
        static readonly Color ColCardCream = new Color(0.992f, 0.972f, 0.928f, 0.97f);
        static readonly Color ColCardSoft = new Color(0.955f, 0.922f, 0.855f, 0.97f);
        static readonly Color ColBarBg = new Color(0.86f, 0.81f, 0.72f);

        static readonly Color ColCook = new Color(0.92f, 0.48f, 0.25f);
        static readonly Color ColTap = new Color(0.905f, 0.435f, 0.285f);
        static readonly Color ColUnlockReady = new Color(0.24f, 0.68f, 0.42f);
        static readonly Color ColResearching = new Color(0.25f, 0.56f, 0.84f);
        static readonly Color ColCityOn = new Color(0.68f, 0.42f, 0.82f);
        static readonly Color ColBtnOff = new Color(0.82f, 0.78f, 0.71f);

        static readonly Color ColInk = new Color(0.22f, 0.17f, 0.14f);
        static readonly Color ColSubInk = new Color(0.43f, 0.37f, 0.31f);
        static readonly Color ColGold = new Color(0.82f, 0.48f, 0.06f);
        static readonly Color ColBuzz = new Color(0.86f, 0.32f, 0.36f);
        static readonly Color ColRegularBadge = new Color(0.88f, 0.34f, 0.24f);
        static readonly Color ColTouristBadge = new Color(0.22f, 0.52f, 0.78f);
        static readonly Color ColLocalBadge = new Color(0.38f, 0.59f, 0.43f);

        static Sprite roundedCardSprite;
        static Sprite roundedPillSprite;
        static Sprite circleSprite;
        static readonly Dictionary<string, Sprite> spriteCache = new Dictionary<string, Sprite>();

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

        static Sprite RoundedCardSprite => roundedCardSprite ??= CreateRoundedSprite(96, 96, 24f, 24);
        static Sprite RoundedPillSprite => roundedPillSprite ??= CreateRoundedSprite(96, 96, 44f, 44);
        static Sprite CircleSprite => circleSprite ??= CreateRoundedSprite(96, 96, 48f, 0);

        /// <summary>Resources/UI/{name} 을 Sprite로 읽는다. Texture로 임포트돼 있어도 Sprite로 감싸서 쓴다.</summary>
        static Sprite LoadUI(string name)
        {
            if (spriteCache.TryGetValue(name, out var cached)) return cached;

            var s = Resources.Load<Sprite>("UI/" + name);
            if (s == null)
            {
                var t = Resources.Load<Texture2D>("UI/" + name);
                if (t != null)
                    s = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100f);
            }
            if (s == null)
                Debug.LogWarning($"[UI] Resources/UI/{name} 이미지를 못 찾았어. 대체 색으로 표시할게.");

            spriteCache[name] = s;
            return s;
        }

        static Sprite CreateRoundedSprite(int w, int h, float radius, int border)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;

            float r = Mathf.Clamp(radius, 1f, Mathf.Min(w, h) * 0.5f - 1f);
            float minX = r, maxX = w - r, minY = r, maxY = h - r;

            for (int y = 0; y < h; y++)
            {
                float py = y + 0.5f;
                for (int x = 0; x < w; x++)
                {
                    float px = x + 0.5f;
                    float cx = Mathf.Clamp(px, minX, maxX);
                    float cy = Mathf.Clamp(py, minY, maxY);
                    float dist = Vector2.Distance(new Vector2(px, py), new Vector2(cx, cy));

                    if (dist > r + 0.7f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                    else
                    {
                        float alpha = Mathf.Clamp01((r + 0.7f - dist) / 1.4f);
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                    }
                }
            }

            tex.Apply();
            return Sprite.Create(
                tex,
                new Rect(0, 0, w, h),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(border, border, border, border)
            );
        }

        public void Init(GameState s, RestaurantLoop l, ResearchManager r)
        {
            state = s;
            loop = l;
            research = r;
            BuildUI();
        }

        // ───────────────────────── 화면 구성 ─────────────────────────

        void BuildUI()
        {
            EnsureEventSystem();
            Transform root = MakeCanvas();

            BuildBackground(root);
            BuildRoom(root);
            BuildUnlockCard(root);
            BuildTopRightHud(root);
            BuildBottomHud(root);
        }

        void BuildBackground(Transform root)
        {
            var bgGo = new GameObject("RomeBackground", typeof(RectTransform), typeof(Image));
            bgGo.transform.SetParent(root, false);
            var rt = (RectTransform)bgGo.transform;
            var img = bgGo.GetComponent<Image>();
            img.raycastTarget = false;

            Sprite photo = LoadUI("rome_bg");
            if (photo != null)
            {
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                img.sprite = photo;
                img.color = Color.white;
                var fit = bgGo.AddComponent<AspectRatioFitter>();
                fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fit.aspectRatio = photo.rect.width / photo.rect.height;
            }
            else
            {
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = rt.offsetMax = Vector2.zero;
                img.color = ColSkyRoma;
            }

            var dim = MakeImage(root, "BgDim", Vector2.zero, Vector2.one, new Color(0f, 0f, 0f, 0.0f));
            dim.raycastTarget = false;
        }

        void BuildRoom(Transform root)
        {
            var roomGo = new GameObject("ShopRoom", typeof(RectTransform));
            roomGo.transform.SetParent(root, false);
            var rt = (RectTransform)roomGo.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.sizeDelta = new Vector2(RoomW, RoomH);
            rt.anchoredPosition = new Vector2(0f, 14f);
            rt.localScale = Vector3.one * RoomScale;

            var roomImg = MakeImage(roomGo.transform, "RoomImage", Vector2.zero, Vector2.one, Color.white);
            roomImg.raycastTarget = false;
            Sprite room = LoadUI("shop_room");
            if (room != null) roomImg.sprite = room;
            else roomImg.color = ColShopFloor;

            BuildCustomerSlots(roomGo.transform);
        }

        void BuildCustomerSlots(Transform room)
        {
            customerSlots = new CustomerSlotUI[SlotFeet.Length];

            var order = new List<int>();
            for (int i = 0; i < SlotFeet.Length; i++) order.Add(i);
            order.Sort((a, b) => SlotFeet[b].y.CompareTo(SlotFeet[a].y));

            foreach (int idx in order)
                customerSlots[idx] = BuildSlot(room, idx);
        }

        CustomerSlotUI BuildSlot(Transform room, int idx)
        {
            var root = new GameObject($"CustomerSlot_{idx}", typeof(RectTransform));
            root.transform.SetParent(room, false);
            var rt = (RectTransform)root.transform;
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.pivot = new Vector2(0.5f, 0f);
            rt.sizeDelta = new Vector2(CustW, CustH);
            rt.anchoredPosition = SlotFeet[idx];

            var avatar = MakeImage(root.transform, "Avatar", Vector2.zero, Vector2.one, Color.white);
            avatar.preserveAspect = true;
            avatar.raycastTarget = false;

            var labelGo = new GameObject("Labels", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            labelGo.transform.SetParent(root.transform, false);
            var lrt = (RectTransform)labelGo.transform;
            lrt.anchorMin = lrt.anchorMax = new Vector2(0.5f, 1f);
            lrt.pivot = new Vector2(0.5f, 0f);
            lrt.anchoredPosition = new Vector2(0f, 8f);
            lrt.sizeDelta = Vector2.zero;

            var vlg = labelGo.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 5f;
            vlg.childAlignment = TextAnchor.LowerCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = false;
            vlg.childForceExpandHeight = false;

            var fit = labelGo.GetComponent<ContentSizeFitter>();
            fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var regular = MakeChip(labelGo.transform, "Chip_Regular", ColRegularBadge, Color.white);
            regular.Label.text = "단골";
            var type = MakeChip(labelGo.transform, "Chip_Type", ColLocalBadge, Color.white);
            var menu = MakeChip(labelGo.transform, "Chip_Menu", ColCardCream, ColInk);

            RectTransform cookFill = null;
            if (idx == 0)
                cookFill = MakeBar(root.transform, "CookMini", new Vector2(0.08f, -0.10f), new Vector2(0.92f, -0.03f), ColCook);

            root.SetActive(false);

            return new CustomerSlotUI
            {
                Root = root,
                Avatar = avatar.rectTransform,
                AvatarImg = avatar,
                LabelRoot = lrt,
                Regular = regular,
                Type = type,
                Menu = menu,
                CookFill = cookFill
            };
        }

        Chip MakeChip(Transform parent, string name, Color bgColor, Color textColor)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
            go.transform.SetParent(parent, false);

            var bg = go.GetComponent<Image>();
            bg.sprite = RoundedPillSprite;
            bg.type = Image.Type.Sliced;
            bg.color = bgColor;
            bg.raycastTarget = false;

            var lg = go.GetComponent<HorizontalLayoutGroup>();
            lg.padding = new RectOffset(14, 14, 3, 3);
            lg.childAlignment = TextAnchor.MiddleCenter;
            lg.childControlWidth = true;
            lg.childControlHeight = true;
            lg.childForceExpandWidth = false;
            lg.childForceExpandHeight = false;

            var fit = go.GetComponent<ContentSizeFitter>();
            fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var tgo = new GameObject("Text", typeof(RectTransform), typeof(Text));
            tgo.transform.SetParent(go.transform, false);
            var t = tgo.GetComponent<Text>();
            t.font = UiFont;
            t.fontSize = 22;
            t.fontStyle = FontStyle.Bold;
            t.alignment = TextAnchor.MiddleCenter;
            t.color = textColor;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;

            return new Chip { Root = go, Bg = bg, Label = t };
        }

        void BuildUnlockCard(Transform root)
        {
            var unlockCard = MakeRoundedCard(root, "LeftSequentialUnlockCard", new Vector2(0.02f, 0.60f), new Vector2(0.215f, 0.975f), ColCardCream);
            unlockCard.raycastTarget = false;

            var badgePill = MakeRoundedPill(unlockCard.transform, "NextMenuBadge", new Vector2(0.08f, 0.88f), new Vector2(0.92f, 0.96f), new Color(0.96f, 0.86f, 0.72f));
            badgePill.raycastTarget = false;
            var badgeTxt = MakeText(badgePill.transform, "BadgeTxt", Vector2.zero, Vector2.one, 22, TextAnchor.MiddleCenter, ColInk);
            badgeTxt.fontStyle = FontStyle.Bold;
            badgeTxt.text = "다음 해금 메뉴";

            var photoBox = MakeRoundedCard(unlockCard.transform, "TargetPhotoBox", new Vector2(0.18f, 0.57f), new Vector2(0.82f, 0.85f), ColCardSoft);
            photoBox.raycastTarget = false;
            targetFoodImg = MakeImage(photoBox.transform, "TargetFoodImg", new Vector2(0.08f, 0.08f), new Vector2(0.92f, 0.92f), Color.white);
            targetFoodImg.preserveAspect = true;
            targetFoodImg.raycastTarget = false;

            targetTitleText = MakeText(unlockCard.transform, "TargetTitle", new Vector2(0.06f, 0.44f), new Vector2(0.94f, 0.55f), 32, TextAnchor.MiddleCenter, ColInk);
            targetTitleText.fontStyle = FontStyle.Bold;

            targetSubText = MakeText(unlockCard.transform, "TargetSub", new Vector2(0.06f, 0.34f), new Vector2(0.94f, 0.44f), 22, TextAnchor.MiddleCenter, ColSubInk);

            targetProgressText = MakeText(unlockCard.transform, "TargetProgress", new Vector2(0.08f, 0.24f), new Vector2(0.92f, 0.34f), 23, TextAnchor.MiddleCenter, ColInk);
            targetProgressText.fontStyle = FontStyle.Bold;

            targetBarFill = MakeBar(unlockCard.transform, "TargetProgressBar", new Vector2(0.08f, 0.19f), new Vector2(0.92f, 0.235f), ColCook);

            targetUnlockBtnImg = MakeRoundedPill(unlockCard.transform, "TargetUnlockBtn", new Vector2(0.12f, 0.04f), new Vector2(0.88f, 0.16f), ColBtnOff);
            targetUnlockBtn = targetUnlockBtnImg.gameObject.AddComponent<Button>();
            targetUnlockBtn.targetGraphic = targetUnlockBtnImg;
            targetUnlockBtn.onClick.AddListener(OnClickTargetUnlock);
            targetUnlockBtnLabel = MakeText(targetUnlockBtnImg.transform, "BtnLabel", Vector2.zero, Vector2.one, 26, TextAnchor.MiddleCenter, Color.white);
            targetUnlockBtnLabel.fontStyle = FontStyle.Bold;
        }

        void BuildTopRightHud(Transform root)
        {
            var euroPill = MakeRoundedPill(root, "EuroPill", new Vector2(0.745f, 0.915f), new Vector2(0.862f, 0.975f), ColCardCream);
            euroPill.raycastTarget = false;
            AddIcon(euroPill.transform, "EuroIcon", "icon_euro");
            euroText = MakeText(euroPill.transform, "EuroText", new Vector2(0.28f, 0f), new Vector2(0.94f, 1f), 34, TextAnchor.MiddleRight, ColGold);
            euroText.fontStyle = FontStyle.Bold;
            euroText.horizontalOverflow = HorizontalWrapMode.Overflow;

            var buzzPill = MakeRoundedPill(root, "BuzzPill", new Vector2(0.872f, 0.915f), new Vector2(0.985f, 0.975f), ColCardCream);
            buzzPill.raycastTarget = false;
            AddIcon(buzzPill.transform, "BuzzIcon", "icon_buzz");
            buzzText = MakeText(buzzPill.transform, "BuzzText", new Vector2(0.28f, 0f), new Vector2(0.94f, 1f), 34, TextAnchor.MiddleRight, ColBuzz);
            buzzText.fontStyle = FontStyle.Bold;
            buzzText.horizontalOverflow = HorizontalWrapMode.Overflow;

            var cookCard = MakeRoundedCard(root, "CookCard", new Vector2(0.745f, 0.785f), new Vector2(0.985f, 0.905f), ColCardCream);
            cookCard.raycastTarget = false;

            cookText = MakeText(cookCard.transform, "CookText", new Vector2(0.05f, 0.52f), new Vector2(0.95f, 0.95f), 26, TextAnchor.MiddleLeft, ColInk);
            cookText.fontStyle = FontStyle.Bold;
            cookBarFill = MakeBar(cookCard.transform, "CookBar", new Vector2(0.05f, 0.35f), new Vector2(0.95f, 0.47f), ColCook);
            queueText = MakeText(cookCard.transform, "QueueText", new Vector2(0.05f, 0.04f), new Vector2(0.95f, 0.32f), 22, TextAnchor.MiddleLeft, ColSubInk);

            var cityCard = MakeRoundedCard(root, "CityCard", new Vector2(0.745f, 0.665f), new Vector2(0.985f, 0.775f), ColCardCream);
            cityCard.raycastTarget = false;

            cityText = MakeText(cityCard.transform, "CityText", new Vector2(0.05f, 0.56f), new Vector2(0.95f, 0.96f), 26, TextAnchor.MiddleLeft, ColInk);
            cityText.fontStyle = FontStyle.Bold;

            cityUnlockBtnImg = MakeRoundedPill(cityCard.transform, "CityUnlockBtn", new Vector2(0.05f, 0.08f), new Vector2(0.95f, 0.52f), ColBtnOff);
            cityUnlockBtn = cityUnlockBtnImg.gameObject.AddComponent<Button>();
            cityUnlockBtn.targetGraphic = cityUnlockBtnImg;
            cityUnlockBtn.onClick.AddListener(() => state.TryUnlockNextCity());
            cityUnlockBtnLabel = MakeText(cityUnlockBtnImg.transform, "Label", Vector2.zero, Vector2.one, 24, TextAnchor.MiddleCenter, Color.white);
            cityUnlockBtnLabel.fontStyle = FontStyle.Bold;
        }

        void BuildBottomHud(Transform root)
        {
            var bubbleBox = MakeRoundedCard(root, "ReactionCard", new Vector2(0.02f, 0.035f), new Vector2(0.30f, 0.15f), ColCardCream);
            bubbleBox.raycastTarget = false;
            bubbleText = MakeText(bubbleBox.transform, "BubbleText", new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.94f), 24, TextAnchor.MiddleLeft, ColInk);

            var tapImg = MakeRoundedPill(root, "TapBtn", new Vector2(0.74f, 0.035f), new Vector2(0.975f, 0.135f), ColTap);
            tapBtn = tapImg.gameObject.AddComponent<Button>();
            tapBtn.targetGraphic = tapImg;
            tapBtn.onClick.AddListener(() => loop.Tap());
            var tapLabel = MakeText(tapImg.transform, "Label", Vector2.zero, Vector2.one, 36, TextAnchor.MiddleCenter, Color.white);
            tapLabel.fontStyle = FontStyle.Bold;
            tapLabel.text = "탭! 조리 가속";
        }

        void AddIcon(Transform parent, string name, string spriteName)
        {
            var img = MakeImage(parent, name, new Vector2(0.03f, 0.08f), new Vector2(0.27f, 0.92f), Color.white);
            img.preserveAspect = true;
            img.raycastTarget = false;
            Sprite s = LoadUI(spriteName);
            if (s != null) img.sprite = s;
            else img.color = new Color(1f, 1f, 1f, 0f);
        }

        // ───────────────────────── 매 프레임 갱신 ─────────────────────────

        void Update()
        {
            if (state == null || euroText == null) return;

            UpdateRightHud();
            UpdateCustomersInShop();
            UpdateSequentialTargetMenu();
        }

        void UpdateRightHud()
        {
            euroText.text = state.Euro.ToString("N0");
            buzzText.text = state.Buzz.ToString("N0");

            var curCity = state.CurrentCity;
            cityText.text = curCity != null
                ? $"{curCity.Name}  관광객 {curCity.TouristRatio * 100f:0}%"
                : "도시 없음";

            var nextCity = state.NextCity;
            if (nextCity != null)
            {
                bool canUnlock = state.CanUnlockNextCity();
                cityUnlockBtn.interactable = canUnlock;
                cityUnlockBtnImg.color = canUnlock ? ColCityOn : ColBtnOff;
                cityUnlockBtnLabel.color = canUnlock ? Color.white : ColSubInk;
                cityUnlockBtnLabel.text = canUnlock
                    ? $"{nextCity.Name} 진출!"
                    : $"{nextCity.Name} 화제성 {state.Buzz}/{nextCity.UnlockBuzz}";
            }
            else
            {
                cityUnlockBtn.interactable = false;
                cityUnlockBtnImg.color = ColBtnOff;
                cityUnlockBtnLabel.color = ColSubInk;
                cityUnlockBtnLabel.text = "최종 도시 달성";
            }

            queueText.text = $"대기 손님 {loop.QueueCount}/{loop.MaxQueue}  |  누적 판매 {loop.TotalServed}";

            if (loop.CurrentOrder != null)
                cookText.text = $"조리 중: {loop.CurrentOrder.Menu.Name}";
            else
                cookText.text = "손님을 기다리는 중";

            cookBarFill.anchorMax = new Vector2(loop.Progress01, 1f);
            bubbleText.text = loop.LastBubble;
        }

        void UpdateCustomersInShop()
        {
            if (customerSlots == null) return;

            shownOrders.Clear();
            if (loop.CurrentOrder != null) shownOrders.Add(loop.CurrentOrder);
            loop.CopyPending(shownOrders);

            for (int i = 0; i < customerSlots.Length; i++)
            {
                var slot = customerSlots[i];

                if (i >= shownOrders.Count)
                {
                    if (slot.Root.activeSelf) slot.Root.SetActive(false);
                    slot.Shown = null;
                    continue;
                }

                var order = shownOrders[i];
                if (!slot.Root.activeSelf) slot.Root.SetActive(true);
                if (!ReferenceEquals(slot.Shown, order)) ApplyOrderToSlot(slot, order);

                float bob = Mathf.Abs(Mathf.Sin(Time.time * 2.2f + i * 1.3f)) * 6f;
                slot.Avatar.anchoredPosition = new Vector2(0f, bob);

                if (slot.CookFill != null)
                    slot.CookFill.anchorMax = new Vector2(loop.Progress01, 1f);
            }
        }

        void ApplyOrderToSlot(CustomerSlotUI slot, CustomerOrder o)
        {
            slot.Shown = o;

            Sprite spr = LoadUI($"cust_{TraitKey(o.Trait)}_{(o.IsTourist ? "tourist" : "local")}");
            if (spr != null)
            {
                slot.AvatarImg.sprite = spr;
                slot.AvatarImg.color = Color.white;
            }
            else
            {
                slot.AvatarImg.sprite = CircleSprite;
                slot.AvatarImg.color = o.IsTourist ? ColTouristBadge : ColRegularBadge;
            }

            slot.Regular.Root.SetActive(o.IsRevisit);
            slot.Type.Label.text = $"{o.TraitLabel} {o.TypeLabel}";
            slot.Type.Bg.color = o.IsTourist ? ColTouristBadge : ColLocalBadge;
            slot.Menu.Label.text = o.Menu.Name;

            LayoutRebuilder.ForceRebuildLayoutImmediate(slot.LabelRoot);
        }

        static string TraitKey(Trait t)
        {
            switch (t)
            {
                case Trait.Adventurer: return "adv";
                case Trait.Conservative: return "con";
                default: return "gou";
            }
        }

        void UpdateSequentialTargetMenu()
        {
            MenuData nextTarget = FindNextSequentialMenu();
            currentTargetMenu = nextTarget;

            if (nextTarget == null)
            {
                targetFoodImg.enabled = false;
                targetTitleText.text = "전체 메뉴 해금 완료!";
                targetSubText.text = "모든 메뉴를 열었습니다";
                targetProgressText.text = "100%";
                targetBarFill.anchorMax = new Vector2(1f, 1f);
                targetUnlockBtn.interactable = false;
                targetUnlockBtnImg.color = ColBtnOff;
                targetUnlockBtnLabel.text = "완료";
                return;
            }

            targetTitleText.text = nextTarget.Name;
            Sprite sprite = Resources.Load<Sprite>($"MenuImages/{nextTarget.Id}");
            if (sprite == null)
                sprite = Resources.Load<Sprite>($"MenuImages/{nextTarget.Id}_{nextTarget.Name}");

            targetFoodImg.enabled = (sprite != null);
            targetFoodImg.sprite = sprite;

            string prereqId = nextTarget.PrereqMenu;
            int reqCount = Mathf.Max(1, nextTarget.PrereqMastery);
            int curCount = !string.IsNullOrEmpty(prereqId) ? state.GetMastery(prereqId) : loop.TotalServed;
            float ratio = Mathf.Clamp01((float)curCount / reqCount);

            string prereqName = (!string.IsNullOrEmpty(prereqId) && GameData.MenuById.TryGetValue(prereqId, out var pm))
                ? pm.Name
                : "초기 판매";

            targetSubText.text = $"{prereqName} 판매 목표";
            targetProgressText.text = $"{curCount} / {reqCount} 판매";
            targetBarFill.anchorMax = new Vector2(ratio, 1f);

            bool prereqMet = curCount >= reqCount;

            if (research.ResearchingId == nextTarget.Id)
            {
                targetUnlockBtn.interactable = false;
                targetUnlockBtnImg.color = ColResearching;
                targetUnlockBtnLabel.text = $"연구중 {research.Remaining:0.0}s";
                return;
            }

            if (!prereqMet)
            {
                targetUnlockBtn.interactable = false;
                targetUnlockBtnImg.color = ColBtnOff;
                targetUnlockBtnLabel.text = $"{curCount}/{reqCount} 필요";
                return;
            }

            bool canAfford = state.Euro >= nextTarget.ResearchCost;
            targetUnlockBtn.interactable = canAfford;
            targetUnlockBtnImg.color = canAfford ? ColUnlockReady : ColBtnOff;
            targetUnlockBtnLabel.text = canAfford ? $"해금 (€{nextTarget.ResearchCost})" : $"€{nextTarget.ResearchCost} 필요";
        }

        MenuData FindNextSequentialMenu()
        {
            for (int i = 0; i < GameData.Menus.Count; i++)
            {
                var m = GameData.Menus[i];
                if (!state.IsUnlocked(m.Id))
                    return m;
            }
            return null;
        }

        void OnClickTargetUnlock()
        {
            if (currentTargetMenu == null) return;
            research.TryStart(currentTargetMenu);
        }

        // ───────────────────────── 공통 헬퍼 ─────────────────────────

        Transform MakeCanvas()
        {
            var go = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(transform, false);
            go.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            return go.transform;
        }

        RectTransform MakeBar(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Color fillColor)
        {
            var bg = MakeRoundedPill(parent, name, anchorMin, anchorMax, ColBarBg);
            bg.raycastTarget = false;
            var fill = MakeRoundedPill(bg.transform, "Fill", new Vector2(0, 0), new Vector2(0, 1), fillColor);
            fill.raycastTarget = false;
            return fill.rectTransform;
        }

        static void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null) return;

            var es = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            var module = es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            module.AssignDefaultActions();
#else
            es.AddComponent<StandaloneInputModule>();
#endif
        }

        static Image MakeRoundedCard(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Color color)
        {
            var img = MakeImage(parent, name, anchorMin, anchorMax, color);
            img.sprite = RoundedCardSprite;
            img.type = Image.Type.Sliced;
            return img;
        }

        static Image MakeRoundedPill(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Color color)
        {
            var img = MakeImage(parent, name, anchorMin, anchorMax, color);
            img.sprite = RoundedPillSprite;
            img.type = Image.Type.Sliced;
            return img;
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