using System;
using System.Collections.Generic;
using KFood.Core;
using KFood.Data;
using KFood.View;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static KFood.UI.UITheme;

namespace KFood.UI
{
    /// <summary>메인 HUD. 도시·재화·목표·메뉴판·바이럴 게이지와, 손님 머리 위 말풍선을 그린다.</summary>
    public class GameUI : MonoBehaviour
    {
        class Bubble { public RectTransform Root; public Image Card, Food; public Text Say, Name; public GameObject Heart; public Guest For; public float SayUntil; public UIBar Wait; }
        class Pop { public RectTransform Rt; public Text T; public CanvasGroup G; public float Born; public Vector2 Pos; }

        GameState state;
        ShopSim sim;
        WorldView world;
        Canvas canvas;
        RectTransform root, bubbleLayer, popLayer, boardRow, toastCol;
        PanelHost panels;
        PopupHost popups;

        Text cityName, buzzText, euroText, incomeText, goalText, goalCount, trendText, viralText, noticeText, fireSub;
        UIBar buzzBar, goalBar, viralBar;
        Image trendIcon, viralCard;
        UIButton goalBtn, fireBtn;
        RectTransform noticeRt;
        GameObject goalCard, mapDot, recipeDot, shopDot;
        CanvasGroup noticeGroup, viralGroup;
        float noticeUntil, euroPunch, slowTimer;
        int boardVersion = -1;
        double shownEuro;

        readonly List<Bubble> bubbles = new List<Bubble>();
        readonly Dictionary<Guest, Bubble> bubbleOf = new Dictionary<Guest, Bubble>();
        readonly List<Pop> pops = new List<Pop>();
        readonly List<(CanvasGroup g, float until)> toasts = new List<(CanvasGroup, float)>();
        readonly List<UIBar> stoveBars = new List<UIBar>();

        static readonly string[] SayGood = { "최고야!", "이 맛이야!", "또 올게요!", "우와, 맛있다!" };
        static readonly string[] SayOk = { "괜찮은데?", "맛있네!", "음, 좋아요" };
        static readonly string[] SayBad = { "내 입맛은 아니네", "음... 아쉬워", "다음엔 다른 걸로..." };

        public void Init(GameState s, ShopSim sm, WorldView w, double offline, double away)
        {
            state = s; sim = sm; world = w;
            shownEuro = s.Euro;
            BuildCanvas();
            BuildHud();
            panels = new PanelHost(root, state, sim, this);
            popups = new PopupHost(root, state);
            Hook();

            if (offline > 0) popups.Offline(offline, away);
            if (state.CanAttend) popups.Attend();
            canvas.enabled = false;
            TitleScreen.Show(transform, Begin);
        }

        bool begun;
        /// <summary>시작 화면을 누른 뒤에 HUD와 팝업, 음악을 켠다.</summary>
        void Begin()
        {
            begun = true;
            canvas.enabled = true;
            Sfx.Begin();
            Sfx.Play("click", .6f);
            if (state.Save.served == 0) Notice("어서 오세요! 가게는 알아서 돌아가요. 메뉴와 시설만 챙겨 주세요", 6f);
        }

        void Hook()
        {
            sim.Paid += (g, e) => OnPaid(g, e);
            sim.Ordered += g => Sfx.Play("pop", .28f);
            sim.FoodReady += g => Sfx.Play("ready", .3f);
            sim.Reviewed += r => { if (!panels.IsOpen) Toast(r); };
            sim.ViralStarted += () =>
            {
                Sfx.Play("fanfare");
                if (state.Save.reelSeen) { Notice("바이럴 대폭발! 손님이 몰려와요", 5f); return; }
                state.Save.reelSeen = true;                    // 첫 바이럴만 릴스 화면으로 보여 준다
                panels.Close();
                popups.Reel(world);
            };
            sim.BusAnnounced += () => Notice($"곧 {TraitName(sim.BusTrait)} 단체 버스가 와요! {LoveTaste(sim.BusTrait)} 메뉴를 준비해요", 8f);
            sim.BusArrived += () => { Notice($"{TraitName(sim.BusTrait)} 단체 손님 도착!", 4f); Sfx.Play("bus"); };
            state.MenuUnlocked += m => { popups.NewMenu(m); Sfx.Play("fanfare"); };
            state.MenuLevelUp += (m, lv) => { Notice($"{m.Name} Lv.{lv} 달성! 가격과 호평률이 올라요", 3.5f); Sfx.Play("levelup"); };
            state.Upgraded += (u, lv) => Sfx.Play("upgrade");
            state.GoalClaimed += g => Sfx.Play("coins");
            state.CityChanged += c => { ClearBubbles(); Notice($"{c.Name} 매장으로 이동했어요", 3f); };
            state.CityGoalCleared += c => { popups.CityClear(c); Sfx.Play("fanfare"); };
        }

        public static string TraitName(Trait t) => t == Trait.Adventurer ? "모험파 강아지" : t == Trait.Conservative ? "보수파 고양이" : "미식파 여우";
        public static string TraitFace(Trait t) => t == Trait.Adventurer ? "face_cust_adv_local_1" : t == Trait.Conservative ? "face_cust_con_local_1" : "face_cust_gou_local_1";
        public static string LoveTaste(Trait t) => GameData.Tastes.Find(x => x.ByTrait[(int)t].Love == 2).Name;

        // ── 화면 구성 ─────────────────────────────────────
        void BuildCanvas()
        {
            if (FindAnyObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
                es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>().AssignDefaultActions();
#else
                es.AddComponent<StandaloneInputModule>();
#endif
            }
            var go = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(transform, false);
            canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var sc = go.GetComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1920, 1080);
            sc.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            root = (RectTransform)go.transform;

            bubbleLayer = Fill(Node(root, "Bubbles"));
            popLayer = Fill(Node(root, "Pops"));
        }

        void BuildHud()
        {
            // 왼쪽 위: 도시와 화제성
            var city = Card(root, "City", Paper);
            At(city.rectTransform, TL, 28, -24, 440, 128);
            cityName = LabelAt(city.transform, "", 40, Ink, TL, 24, -12, 190, 52);
            Icon(city.transform, "buzz", TL, 22, -70, 40);
            buzzBar = Bar(city.transform, Pink, PaperDim);
            At((RectTransform)buzzBar.transform, TL, 70, -92, 346, 18);
            buzzText = LabelAt(city.transform, "", 23, SubInk, TR, -24, -18, 250, 44, TextAnchor.MiddleRight);
            LabelAt(city.transform, "화제성", 22, SubInk, TL, 72, -64, 120, 26);

            // 오늘의 유행 맛: '무슨 맛'과 '몇 배'만 보이게 하고, 나머지는 눌렀을 때 알려 준다
            var trend = Button(root, "Trend", Paper, () => Notice($"오늘은 {state.Trend.Name} 메뉴가 비싸게 팔리고, 화제성도 {GameData.Config.F("trend_buzz_mult", 1.5f):0.#}배!", 4f));
            At((RectTransform)trend.transform, TL, 484, -24, 376, 91);
            trendIcon = Icon(trend.Content, "taste_spicy", CL, 14, 0, 66);
            LabelAt(trend.Content, "오늘의 유행", 21, SubInk, TL, 94, -8, 140, 28);
            trendText = LabelAt(trend.Content, "", 38, Ink, TL, 93, -33, 150, 48);
            var up = Box(trend.Content, "Up", Coral, null, 1.4f);
            At(up.rectTransform, CR, -14, 0, 122, 64);
            LabelAt(up.transform, "판매가", 18, new Color(1, 1, 1, .92f), TC, 0, -4, 116, 24, TextAnchor.MiddleCenter, true);
            LabelAt(up.transform, $"{GameData.Config.F("trend_price_mult", 1.3f):0.#}배", 32, Color.white, TC, 0, -24, 116, 38, TextAnchor.MiddleCenter);

            // 목표
            var goal = Card(root, "Goal", Paper);
            goalCard = goal.gameObject;
            At(goal.rectTransform, TL, 28, -168, 440, 104);
            Icon(goal.transform, "star", CL, 16, 0, 56);
            goalText = LabelAt(goal.transform, "", 25, Ink, TL, 86, -12, 338, 36);
            goalBar = Bar(goal.transform, Yellow, PaperDim);
            At((RectTransform)goalBar.transform, TL, 86, -66, 210, 16);
            goalCount = LabelAt(goal.transform, "", 21, SubInk, TL, 306, -56, 120, 36, TextAnchor.MiddleRight);
            goalBtn = Button(goal.transform, "Claim", Green, () => { if (!state.ClaimGoal()) OpenGoalPanel(); });
            At((RectTransform)goalBtn.transform, BR, -14, 12, 170, 50);
            Fill(Label(goalBtn.Content, "", 23, Color.white, TextAnchor.MiddleCenter).rectTransform);

            // 오른쪽 위: 유로
            var euro = Card(root, "Euro", Paper);
            At(euro.rectTransform, TR, -112, -24, 300, 84);
            Icon(euro.transform, "euro", CL, 14, 0, 58);
            euroText = LabelAt(euro.transform, "", 40, Ink, TR, -22, -8, 200, 46, TextAnchor.MiddleRight);
            incomeText = LabelAt(euro.transform, "", 20, Green, BR, -22, 8, 200, 26, TextAnchor.MiddleRight);
            var mute = Button(root, "Sound", Paper, null);
            At((RectTransform)mute.transform, TR, -28, -24, 70, 84);
            var mi = Icon(mute.Content, "sound", C, 0, 0, 48);
            mi.color = state.Save.muted ? new Color(1, 1, 1, .3f) : Color.white;
            mute.OnClick = () => { state.Save.muted = !state.Save.muted; Sfx.ApplyMute(); mi.color = state.Save.muted ? new Color(1, 1, 1, .3f) : Color.white; };

            // 낮·밤과 날씨
            var sky = Button(root, "Sky", Paper, () => panels.Toggle("sky"));
            At((RectTransform)sky.transform, TR, -424, -24, 78, 84);
            Icon(sky.Content, "nav_sky", C, 0, 0, 58);

            // 가운데 위: 바이럴 게이지
            viralCard = Card(root, "Viral", Paper);
            At(viralCard.rectTransform, TC, 150, -24, 426, 60);
            viralGroup = viralCard.gameObject.AddComponent<CanvasGroup>();
            Icon(viralCard.transform, "nav_sns", CL, 12, 0, 48);
            viralText = LabelAt(viralCard.transform, "바이럴", 24, Ink, CL, 66, 0, 130, 40);
            viralBar = Bar(viralCard.transform, Coral, PaperDim);
            At((RectTransform)viralBar.transform, CR, -20, 0, 202, 20);

            // 안내 문구
            var n = Box(root, "Notice", new Color(Ink.r, Ink.g, Ink.b, .9f), Pill, 1.9f);
            noticeRt = n.rectTransform;
            At(noticeRt, BC, 0, 164, 760, 62);          // 위쪽은 카드와 간판이 모여 있어, 하단 메뉴 바로 위 빈 곳에 띄운다
            noticeText = Label(n.transform, "", 27, Color.white, TextAnchor.MiddleCenter, true);
            Fill(noticeText.rectTransform, 20, 0, 20, 0);
            noticeGroup = n.gameObject.AddComponent<CanvasGroup>();
            noticeGroup.alpha = 0;

            toastCol = At(Node(root, "Toasts"), TR, -28, -128, 400, 420);

            // 왼쪽 아래: 내비게이션
            string[] icons = { "nav_board", "nav_recipe", "nav_shop", "nav_sns", "nav_map" }, names = { "메뉴판", "레시피", "매장", "리뷰", "지도" }, ids = { "board", "recipe", "shop", "sns", "map" };
            for (int i = 0; i < 5; i++)
            {
                string id = ids[i];
                var b = Button(root, "Nav_" + id, Paper, () => panels.Toggle(id));
                At((RectTransform)b.transform, BL, 28 + i * 126, 24, 116, 128);
                Icon(b.Content, icons[i], TC, 0, -10, 70);
                LabelAt(b.Content, names[i], 24, Ink, BC, 0, 6, 110, 32, TextAnchor.MiddleCenter);
                var dot = Box(b.transform, "Dot", Coral, Pill, 3f);
                At(dot.rectTransform, TR, 4, 4, 26, 26);
                dot.gameObject.SetActive(false);
                if (id == "map") mapDot = dot.gameObject;
                if (id == "recipe") recipeDot = dot.gameObject;
                if (id == "shop") shopDot = dot.gameObject;
            }

            // 가운데 아래: 현재 메뉴판
            boardRow = At(Node(root, "BoardRow"), BL, 684, 24, 640, 112);

            // 오른쪽 아래: 화력
            fireBtn = Button(root, "Fire", Coral, null, 1f);
#if UNITY_WEBGL && !UNITY_EDITOR
            const float fireY = 92;                    // itch.io 전체 화면 버튼이 오른쪽 아래 구석을 가린다
#else
            const float fireY = 24;
#endif
            At((RectTransform)fireBtn.transform, BR, -28, fireY, 230, 140);
            fireBtn.FireOnDown = true;
            fireBtn.OnClick = Tap;
            Icon(fireBtn.Content, "fire", CL, 10, 0, 92);
            LabelAt(fireBtn.Content, "불 세게!", 34, Color.white, CR, -14, 14, 126, 44, TextAnchor.MiddleCenter);
            fireSub = LabelAt(fireBtn.Content, "조리 가속", 22, new Color(1, .92f, .86f), CR, -14, -24, 126, 30, TextAnchor.MiddleCenter);
        }

        public void RefreshSky() => world.Sky.Apply(false);

        void OpenGoalPanel()
        {
            if (state.Goal == null) return;
            if (state.Goal.Panel.Length > 0) panels.Open(state.Goal.Panel);
            else Notice("손님을 맞이하다 보면 자연스럽게 채워져요", 2.5f);
        }

        // ── 탭 ───────────────────────────────────────────
        float lastTap;
        /// <summary>"불 세게!" 버튼(또는 스페이스바)을 눌렀을 때만 조리를 앞당긴다.</summary>
        void Tap()
        {
            if (Time.unscaledTime - lastTap < .09f) return;       // 매크로로 과도하게 빨라지지 않게 초당 약 11회로 제한
            lastTap = Time.unscaledTime;
            if (sim.Tap()) { Sfx.Play("sizzle", .35f); AddPop(RectTransformUtility.WorldToScreenPoint(null, fireBtn.transform.position) + new Vector2(-115, 140) * canvas.scaleFactor, "화르륵!", 30, Yellow); }
        }

        // ── 말풍선 ────────────────────────────────────────
        Vector2 ToCanvas(Vector3 screen) => new Vector2(screen.x, screen.y) / canvas.scaleFactor;

        Bubble GetBubble(Guest g)
        {
            if (bubbleOf.TryGetValue(g, out var b)) return b;
            b = bubbles.Find(x => x.For == null);
            if (b == null)
            {
                b = new Bubble();
                b.Root = At(Node(bubbleLayer, "Bubble"), BL, 0, 0, 10, 10);
                b.Root.pivot = BC;
                b.Card = Box(b.Root, "Card", Paper, null, 1.3f);
                At(b.Card.rectTransform, BC, 0, 0, 68, 72);
                b.Food = Icon(b.Card.transform, "star", C, 0, 3, 52);
                b.Say = Label(b.Card.transform, "", 24, Ink, TextAnchor.MiddleCenter);
                Fill(b.Say.rectTransform);
                b.Wait = Bar(b.Card.transform, Green, PaperDim);
                At((RectTransform)b.Wait.transform, BC, 0, 5, 50, 8);
                b.Name = LabelAt(b.Root, "", 22, Color.white, BC, 12, -28, 160, 28, TextAnchor.MiddleCenter);
                b.Name.gameObject.AddComponent<Outline>().effectColor = new Color(Ink.r, Ink.g, Ink.b, .85f);
                b.Heart = Icon(b.Root, "buzz", BC, -44, -28, 26).gameObject;
                bubbles.Add(b);
            }
            b.For = g; b.SayUntil = 0;
            b.Root.gameObject.SetActive(true);
            bubbleOf[g] = b;
            return b;
        }

        void ClearBubbles()
        {
            foreach (var b in bubbles) { b.For = null; b.Root.gameObject.SetActive(false); }
            bubbleOf.Clear();
        }

        void UpdateBubbles()
        {
            foreach (var b in bubbles)
                if (b.For != null && !sim.Guests.Contains(b.For)) { bubbleOf.Remove(b.For); b.For = null; b.Root.gameObject.SetActive(false); }

            foreach (var g in sim.Guests)
            {
                bool waiting = g.State == GuestState.Waiting, regular = g.Regular != null && state.IsRegular(g.Regular.Id);
                bool saying = bubbleOf.TryGetValue(g, out var b) && Time.time < b.SayUntil;
                if (!waiting && !saying && !regular)
                {
                    if (b != null) { b.For = null; b.Root.gameObject.SetActive(false); bubbleOf.Remove(g); }
                    continue;
                }
                b = GetBubble(g);
                if (!world.HeadPoint(g, out var sp)) { b.Root.gameObject.SetActive(false); continue; }
                b.Root.gameObject.SetActive(true);
                b.Root.anchoredPosition = ToCanvas(sp);

                b.Card.gameObject.SetActive(waiting || saying);
                b.Food.gameObject.SetActive(waiting); b.Wait.gameObject.SetActive(waiting);
                b.Say.gameObject.SetActive(saying);
                b.Name.gameObject.SetActive(regular); b.Heart.SetActive(regular);
                if (regular) b.Name.text = g.Regular.Name;
                if (waiting)
                {
                    b.Card.rectTransform.sizeDelta = new Vector2(68, 72);
                    SetIcon(b.Food, "food_" + g.Menu.Id);
                    float left = 1f - g.Wait / GameData.Config.F("food_patience", 15);
                    b.Wait.Set(left);
                    b.Wait.Fill.color = left > .5f ? Green : left > .2f ? Yellow : Coral;
                }
                else if (saying) b.Card.rectTransform.sizeDelta = new Vector2(b.Say.preferredWidth + 40, 52);
            }
        }

        void OnPaid(Guest g, long euro)
        {
            Sfx.Play("coin", .32f);
            euroPunch = 1;
            var b = GetBubble(g);
            var pool = g.Grade == Grade.Good ? SayGood : g.Grade == Grade.Normal ? SayOk : SayBad;
            b.Say.text = pool[UnityEngine.Random.Range(0, pool.Length)];
            b.Say.color = g.Grade == Grade.Good ? Pink : g.Grade == Grade.Normal ? Ink : SubInk;
            b.SayUntil = Time.time + 2.2f;
            if (world.HeadPoint(g, out var sp)) AddPop((Vector2)sp + new Vector2(0, 62 * canvas.scaleFactor), $"+€{Num(euro)}", 34, Yellow);
        }

        void AddPop(Vector2 screen, string text, int size, Color c)
        {
            var p = pops.Find(x => !x.Rt.gameObject.activeSelf);
            if (p == null)
            {
                if (pops.Count > 24) return;
                p = new Pop { T = Label(popLayer, "", 30, c, TextAnchor.MiddleCenter) };
                p.Rt = At(p.T.rectTransform, BL, 0, 0, 240, 50);
                p.Rt.pivot = BC;
                var o = p.T.gameObject.AddComponent<Outline>();
                o.effectColor = new Color(Ink.r, Ink.g, Ink.b, .9f); o.effectDistance = new Vector2(2, -2);
                p.G = p.T.gameObject.AddComponent<CanvasGroup>();
                pops.Add(p);
            }
            p.T.text = text; p.T.fontSize = TitleSize(size); p.T.color = c;
            p.Born = Time.unscaledTime;
            p.Pos = ToCanvas(screen) + new Vector2(UnityEngine.Random.Range(-14f, 14f), 0);
            p.Rt.gameObject.SetActive(true);
        }

        // ── 알림 ─────────────────────────────────────────
        public void Notice(string text, float sec)
        {
            noticeText.text = text;
            noticeRt.sizeDelta = new Vector2(Mathf.Min(1000, noticeText.preferredWidth + 72), 62);
            noticeUntil = Time.unscaledTime + sec;
        }

        void Toast(Review r)
        {
            while (toasts.Count >= 3) { Destroy(toasts[0].g.gameObject); toasts.RemoveAt(0); }
            var c = Card(toastCol, "Toast", Paper);
            c.raycastTarget = false;
            ReviewRow.Fill(c.transform, r, 400);
            toasts.Add((c.gameObject.AddComponent<CanvasGroup>(), Time.unscaledTime + 5f));
            At(c.rectTransform, TR, 420, -(toasts.Count - 1) * 112, 400, 102);
        }

        // ── 매 프레임 ─────────────────────────────────────
        void Update()
        {
            if (state == null) return;
#if ENABLE_INPUT_SYSTEM
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (begun && kb != null && kb.spaceKey.wasPressedThisFrame && !popups.IsOpen) Tap();
            if (kb != null && kb.escapeKey.wasPressedThisFrame) panels.Close();
#endif
            float udt = Time.unscaledDeltaTime;
            world.PanelShift = panels.IsOpen ? 1 : 0;
            viralGroup.alpha = Mathf.MoveTowards(viralGroup.alpha, panels.IsOpen ? 0 : 1, udt * 6);   // 패널에 반쯤 가려지느니 숨긴다

            shownEuro = Math.Abs(shownEuro - state.Euro) < 1 ? state.Euro : shownEuro + (state.Euro - shownEuro) * (1 - Math.Exp(-10 * udt));
            euroText.text = Num(shownEuro);
            euroPunch = Mathf.Max(0, euroPunch - udt * 4);
            euroText.transform.localScale = Vector3.one * (1 + euroPunch * .12f);

            slowTimer -= udt;
            if (slowTimer <= 0) { slowTimer = .15f; SlowRefresh(); }
            if (boardVersion != state.Version) { boardVersion = state.Version; RebuildBoardRow(); }

            for (int i = 0; i < toasts.Count; i++)
            {
                var (g, until) = toasts[i];
                float left = until - Time.unscaledTime;
                var rt = (RectTransform)g.transform;
                rt.anchoredPosition = Vector2.Lerp(rt.anchoredPosition, new Vector2(0, -i * 112), 1 - Mathf.Exp(-10 * udt));
                g.alpha = panels.IsOpen ? 0 : Mathf.Clamp01(left * 2);
                if (left <= 0) { Destroy(g.gameObject); toasts.RemoveAt(i--); }
            }
            foreach (var p in pops)
            {
                if (!p.Rt.gameObject.activeSelf) continue;
                float k = (Time.unscaledTime - p.Born) / 1.1f;
                if (k >= 1) { p.Rt.gameObject.SetActive(false); continue; }
                p.Rt.anchoredPosition = p.Pos + Vector2.up * (Mathf.Sqrt(k) * 74f);
                p.G.alpha = Mathf.Clamp01((1 - k) * 2.5f);
            }
            noticeGroup.alpha = Mathf.MoveTowards(noticeGroup.alpha, Time.unscaledTime < noticeUntil ? 1 : 0, udt * 5);
            // 안내 문구가 패널 밑으로 들어가지 않게 함께 옮긴다
            float nx = panels.IsOpen ? -260 : 0;
            noticeRt.anchoredPosition = Vector2.Lerp(noticeRt.anchoredPosition, new Vector2(nx, 164), 1 - Mathf.Exp(-10 * udt));
            panels.Tick();
            if (begun) popups.Tick();
        }

        void LateUpdate()
        {
            if (state == null) return;
            UpdateBubbles();
            while (stoveBars.Count < sim.Stoves.Count)
            {
                var b = Bar(bubbleLayer, Coral, Paper);
                ((RectTransform)b.transform).pivot = C;
                stoveBars.Add(b);
            }
            for (int i = 0; i < stoveBars.Count; i++)
            {
                bool show = i < sim.Stoves.Count && sim.Stoves[i].Guest != null && i < state.StoveCount;
                if (stoveBars[i].gameObject.activeSelf != show) stoveBars[i].gameObject.SetActive(show);
                if (!show) continue;
                At((RectTransform)stoveBars[i].transform, BL, 0, 0, 92, 16);
                ((RectTransform)stoveBars[i].transform).pivot = C;
                ((RectTransform)stoveBars[i].transform).anchoredPosition = ToCanvas(world.StovePoint(i));
                stoveBars[i].Set(sim.Stoves[i].Progress, sim.Stoves[i].Progress < .08f);
            }
        }

        void SlowRefresh()
        {
            var c = state.City;
            cityName.text = c.Name;
            buzzText.text = state.CitySave.goalCleared ? $"{Num(state.Buzz)}  정복 완료" : $"{Num(state.Buzz)} / {Num(c.GoalBuzz)}";
            buzzBar.Set((float)(state.Buzz / c.GoalBuzz));
            incomeText.text = $"초당 €{(state.CitySave.incomePerSec + state.BranchIncome):0.0}";

            var trend = state.Trend;
            trendText.text = trend.Name;
            trendText.color = TasteColor(trend.Id);
            SetIcon(trendIcon, "taste_" + trend.Id);

            var goal = state.Goal;
            goalCard.SetActive(goal != null);
            if (goal != null)
            {
                int p = Mathf.Min(goal.Count, state.GoalProgress(goal));
                bool done = state.GoalDone;
                goalText.text = goal.Text;
                goalBar.Set((float)p / goal.Count);
                goalCount.text = $"{p}/{goal.Count}";
                goalBar.gameObject.SetActive(!done);
                goalCount.gameObject.SetActive(!done);
                goalBtn.gameObject.SetActive(done);
                goalBtn.GetComponentInChildren<Text>().text = $"받기 €{Num(goal.Reward)}";
                goalBtn.transform.localScale = Vector3.one * (1 + (done ? Mathf.Sin(Time.unscaledTime * 6) * .03f : 0));
            }

            if (sim.IsViral) { viralText.text = $"폭발 {Mathf.CeilToInt(sim.ViralLeft)}초"; viralBar.Set(sim.ViralLeft / GameData.Config.F("viral_duration", 25)); viralCard.color = Yellow; }
            else { viralText.text = "바이럴"; viralBar.Set(state.Save.viralGauge / 100f); viralCard.color = Paper; }

            recipeDot.SetActive(GameData.Menus.Exists(state.CanResearch));
            shopDot.SetActive(GameData.Upgrades.Exists(u => !state.IsMaxed(u) && state.Euro >= state.UpgradeCost(u)));
            mapDot.SetActive(GameData.Cities.Exists(state.CanOpenCity));
        }

        void RebuildBoardRow()
        {
            for (int i = boardRow.childCount - 1; i >= 0; i--) Destroy(boardRow.GetChild(i).gameObject);
            int n = state.BoardSlots;
            for (int i = 0; i < n; i++)
            {
                bool has = i < state.Board.Count;
                var b = Button(boardRow, "Slot" + i, has ? Paper : PaperDim, () => panels.Open("board"));
                At((RectTransform)b.transform, BL, i * 116, 0, 106, 112);
                if (!has) { LabelAt(b.Content, "+", 50, Faint, C, 0, 0, 80, 60, TextAnchor.MiddleCenter); continue; }
                var m = GameData.MenuById[state.Board[i]];
                Icon(b.Content, "food_" + m.Id, TC, 0, -6, 70);
                LabelAt(b.Content, "Lv." + state.MenuLevel(m.Id), 21, TasteColor(m.Taste), BC, 0, 3, 100, 26, TextAnchor.MiddleCenter);
                Icon(b.Content, "star", TL, -6, 8, 38);
            }
            var all = Button(boardRow, "All", PaperDim, () => panels.Open("board"));
            At((RectTransform)all.transform, BL, n * 116, 0, 138, 112);
            LabelAt(all.Content, $"{state.Selling.Count}종", 34, Ink, C, 0, 16, 130, 44, TextAnchor.MiddleCenter);
            LabelAt(all.Content, "판매 중", 22, SubInk, C, 0, -22, 130, 30, TextAnchor.MiddleCenter);
        }
    }
}
