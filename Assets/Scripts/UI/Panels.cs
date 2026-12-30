using System;
using System.Collections.Generic;
using KFood.Core;
using KFood.Data;
using KFood.View;
using UnityEngine;
using UnityEngine.UI;
using static KFood.UI.UITheme;

namespace KFood.UI
{
    /// <summary>리뷰 한 줄. 알림 토스트와 리뷰 패널이 같이 쓴다.</summary>
    public static class ReviewRow
    {
        public static void Fill(Transform p, Review r, float w)
        {
            var bg = Box(p, "FaceBg", PaperDim, Pill, 1.7f);
            At(bg.rectTransform, CL, 14, 0, 74, 74);
            Icon(bg.transform, r.Face, C, 0, 0, 66);
            LabelAt(p, r.Author + (r.Regular ? "  <color=#F2557A>단골</color>" : ""), 22, SubInk, TL, 100, -10, w - 200, 28);
            var line = LabelAt(p, r.Text, 21, Ink, TL, 100, -40, w - 116, 54, TextAnchor.UpperLeft, true);
            line.lineSpacing = 1.05f;
            string sign = r.Buzz >= 0 ? "+" : "";
            LabelAt(p, sign + r.Buzz, 25, r.Buzz >= 0 ? Pink : SubInk, TR, -44, -8, 70, 32, TextAnchor.MiddleRight);
            Icon(p, "buzz", TR, -14, -11, 26);
        }
    }

    /// <summary>
    /// 오른쪽에서 열리는 패널 5종. 구조가 바뀔 때(GameState.Version)만 다시 그리고,
    /// 돈이 되는지 같은 자잘한 표시는 live 목록으로 갱신해 누르는 도중 버튼이 사라지지 않게 한다.
    /// </summary>
    public class PanelHost
    {
        const float W = 780;
        readonly GameState state;
        readonly ShopSim sim;
        readonly GameUI ui;
        readonly RectTransform sheet;
        RectTransform body;
        readonly Text title, sub;
        readonly List<Action> live = new List<Action>();
        string open = "";
        int version = -1, reviewHead;
        float slide = 1, liveTimer;
        public bool IsOpen => open.Length > 0;

        public PanelHost(RectTransform root, GameState s, ShopSim sm, GameUI g)
        {
            state = s; sim = sm; ui = g;
            var card = Card(root, "Sheet", Paper);
            sheet = card.rectTransform;
            sheet.anchorMin = new Vector2(1, 0); sheet.anchorMax = new Vector2(1, 1); sheet.pivot = new Vector2(1, .5f);
            sheet.sizeDelta = new Vector2(W, -48);
            title = LabelAt(sheet, "", 46, Ink, TL, 34, -22, 420, 60);
            sub = LabelAt(sheet, "", 22, SubInk, TL, 34, -80, W - 68, 32, TextAnchor.MiddleLeft, true);
            var x = Button(sheet, "Close", PaperDim, Close);
            At((RectTransform)x.transform, TR, -24, -22, 68, 68);
            LabelAt(x.Content, "×", 46, Ink, C, 0, 3, 60, 60, TextAnchor.MiddleCenter);
            sheet.gameObject.SetActive(false);
        }

        public void Toggle(string id) { if (open == id) Close(); else Open(id); }
        public void Close() { open = ""; }

        public void Open(string id)
        {
            open = id;
            sheet.gameObject.SetActive(true);
            sheet.SetAsLastSibling();
            Rebuild();
        }

        public void Tick()
        {
            slide = Mathf.MoveTowards(slide, IsOpen ? 0 : 1, Time.unscaledDeltaTime * 5f);
            float e = slide * slide * (3 - 2 * slide);
            sheet.anchoredPosition = new Vector2(-24 + e * (W + 60), 0);
            if (!IsOpen) { if (slide >= 1 && sheet.gameObject.activeSelf) sheet.gameObject.SetActive(false); return; }

            bool newReview = open == "sns" && sim.Reviews.Count > 0 && sim.Reviews[0].GetHashCode() != reviewHead;
            if (version != state.Version || newReview) Rebuild();
            liveTimer -= Time.unscaledDeltaTime;
            if (liveTimer <= 0) { liveTimer = .1f; foreach (var a in live) a(); }
        }

        void Rebuild()
        {
            version = state.Version;
            float keep = body != null && body.name == open ? body.GetComponentInChildren<ScrollRect>()?.verticalNormalizedPosition ?? 1 : 1;
            if (body != null) { body.gameObject.SetActive(false); UnityEngine.Object.Destroy(body.gameObject); }
            live.Clear();
            body = Fill(Node(sheet, open), 28, 24, 28, 122);
            switch (open)
            {
                case "board": BuildBoard(); break;
                case "recipe": BuildRecipe(); break;
                case "shop": BuildShop(); break;
                case "sns": BuildSns(); break;
                case "map": BuildMap(); break;
                case "sky": BuildSky(); break;
            }
            foreach (var a in live) a();
            var sr = body.GetComponentInChildren<ScrollRect>();
            if (sr != null) { Canvas.ForceUpdateCanvases(); sr.verticalNormalizedPosition = keep; }
        }

        void Head(string t, string s) { title.text = t; sub.text = s; }

        RectTransform Scroll(float top, float contentH)
        {
            var view = Node(body, "View");
            Fill(view, 0, 0, 0, top);
            view.gameObject.AddComponent<RectMask2D>();
            var hit = view.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            var content = Node(view, "Content");
            content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1); content.pivot = new Vector2(.5f, 1);
            content.sizeDelta = new Vector2(0, contentH);
            var sr = view.gameObject.AddComponent<ScrollRect>();
            sr.content = content; sr.viewport = view; sr.horizontal = false; sr.scrollSensitivity = 30;
            sr.movementType = ScrollRect.MovementType.Clamped;
            return content;
        }

        static Text ButtonText(UIButton b, string t, int size = 25)
        {
            var l = Label(b.Content, t, size, Color.white, TextAnchor.MiddleCenter);
            Fill(l.rectTransform);
            return l;
        }

        // ── 메뉴판 편성 ───────────────────────────────────
        void BuildBoard()
        {
            Head("오늘의 메뉴판", "배운 메뉴는 모두 팔려요. 대표 메뉴는 더 자주, 20% 비싸게!");
            float x = 0, w = (W - 56 - 24) / 3;
            for (int i = 0; i < 3; i++)
            {
                var t = (Trait)i;
                var c = Box(body, "Crowd", PaperDim);
                At(c.rectTransform, TL, x, 0, w, 104);
                Icon(c.transform, GameUI.TraitFace(t), CL, 8, 0, 78);
                LabelAt(c.transform, $"{state.City.TraitRatio[i] * 100:0}%", 32, Ink, TL, 92, -8, 120, 38);
                var love = GameData.Tastes.Find(k => k.ByTrait[i].Love == 2);
                Icon(c.transform, "taste_" + love.Id, BL, 90, 12, 36);
                LabelAt(c.transform, love.Name + " 선호", 21, TasteColor(love.Id), BL, 130, 14, 130, 32);
                x += w + 12;
            }

            state.Forecast(state.Board, out float good, out float income);
            var f = Box(body, "Forecast", Ink);
            At(f.rectTransform, TL, 0, -118, W - 56, 92);
            LabelAt(f.transform, "예상 호평률", 22, new Color(1, 1, 1, .7f), TL, 24, -10, 160, 30);
            LabelAt(f.transform, $"{good * 100:0}%", 40, good > .62f ? Yellow : Color.white, TL, 24, -38, 140, 46);
            LabelAt(f.transform, "손님당 매출", 22, new Color(1, 1, 1, .7f), TL, 196, -10, 160, 30);
            LabelAt(f.transform, $"€{income:0.0}", 40, Color.white, TL, 196, -38, 180, 46);
            var auto = Button(f.transform, "Auto", Green, () => { state.AutoBoard(); ui.Notice("지금 손님 구성에 맞춰 대표 메뉴를 골랐어요", 2.5f); });
            At((RectTransform)auto.transform, CR, -16, 0, 210, 64);
            ButtonText(auto, "자동 선택", 27);

            LabelAt(body, $"대표 메뉴 {state.Board.Count} / {state.BoardSlots}", 26, Ink, TL, 4, -224, 300, 36);
            LabelAt(body, "눌러서 대표 메뉴로 정해요", 21, SubInk, TR, -4, -224, 340, 36, TextAnchor.MiddleRight, true);

            var menus = GameData.Menus.FindAll(m => state.Selling.Contains(m.Id));
            const float ch = 212;
            var ct = Scroll(268, Mathf.Ceil(menus.Count / 3f) * (ch + 12));
            for (int i = 0; i < menus.Count; i++)
            {
                var m = menus[i];
                bool on = state.Board.Contains(m.Id);
                var b = Button(ct, m.Id, on ? new Color(1f, .90f, .62f) : PaperDim, null, 1.1f);
                b.OnClick = () =>
                {
                    if (state.ToggleBoard(m.Id)) return;
                    ui.Notice("대표 메뉴는 하나 이상 있어야 해요", 2.5f);
                };
                At((RectTransform)b.transform, TL, i % 3 * (w + 12), -(i / 3) * (ch + 12), w, ch);
                Icon(b.Content, "food_" + m.Id, TC, 0, -8, 100);
                LabelAt(b.Content, m.Name, 26, Ink, BC, 0, 62, w - 10, 34, TextAnchor.MiddleCenter);
                Icon(b.Content, "taste_" + m.Taste, BL, 16, 24, 32);
                LabelAt(b.Content, $"€{state.MenuPrice(m) * state.FeaturePrice(m.Id):0}", 24, TasteColor(m.Taste), BL, 54, 24, 80, 32);
                LabelAt(b.Content, "Lv." + state.MenuLevel(m.Id), 24, SubInk, BR, -16, 24, 80, 32, TextAnchor.MiddleRight);
                var bar = Bar(b.Content, TasteColor(m.Taste), Line);
                At((RectTransform)bar.transform, BC, 0, 10, w - 32, 9);
                live.Add(() => bar.Set(LevelProgress(m)));
                if (state.Trend.Id == m.Taste) Tag(b.Content, "유행", Coral);
                if (on) Tag(b.Content, "대표", Green, true);
            }
        }

        float LevelProgress(MenuData m)
        {
            int lv = state.MenuLevel(m.Id);
            if (lv >= GameData.MaxMenuLevel) return 1;
            int a = GameData.LevelSales[lv - 1], b = GameData.LevelSales[lv];
            return (state.Sales(m.Id) - a) / (float)(b - a);
        }

        static void Tag(Transform p, string text, Color c, bool right = false)
        {
            var t = Box(p, "Tag", c, Pill, 3.6f);
            At(t.rectTransform, right ? TR : TL, right ? -8 : 8, -8, 24 + text.Length * 19, 32);
            Fill(Label(t.transform, text, 19, Color.white, TextAnchor.MiddleCenter).rectTransform);
        }

        // ── 레시피 연구 ───────────────────────────────────
        void BuildRecipe()
        {
            Head("레시피 연구", "앱을 꺼 둬도 연구는 계속돼요. 한 번에 하나씩");
            var top = Box(body, "Research", PaperDim);
            At(top.rectTransform, TL, 0, 0, W - 56, 88);
            if (state.IsResearching)
            {
                var r = GameData.MenuById[state.Save.researchId];
                Icon(top.transform, "food_" + r.Id, CL, 14, 0, 72);
                LabelAt(top.transform, r.Name + " 연구 중", 27, Ink, TL, 100, -10, 360, 36);
                var bar = Bar(top.transform, Blue, Line);
                At((RectTransform)bar.transform, BL, 100, 16, 460, 18);
                var tx = LabelAt(top.transform, "", 25, Blue, CR, -18, 0, 140, 40, TextAnchor.MiddleRight);
                live.Add(() => { bar.Set(state.ResearchProgress); tx.text = Duration(state.ResearchRemaining); });
            }
            else
            {
                Icon(top.transform, "nav_recipe", CL, 16, 0, 62);
                LabelAt(top.transform, "연구할 레시피를 골라 주세요", 27, SubInk, CL, 100, 0, 520, 40);
            }

            const float rowH = 218, lab = 94;
            float cw = (W - 56 - lab - 24) / 3;
            var ct = Scroll(102, GameData.Tastes.Count * rowH + 250);
            for (int t = 0; t < GameData.Tastes.Count; t++)
            {
                var taste = GameData.Tastes[t];
                float y = -t * rowH;
                Icon(ct, "taste_" + taste.Id, TL, 12, y - 52, 62);
                LabelAt(ct, taste.Name, 23, TasteColor(taste.Id), TL, 0, y - 118, lab - 6, 32, TextAnchor.MiddleCenter);
                for (int tier = 1; tier <= 3; tier++)
                {
                    var m = GameData.Menus.Find(k => k.Taste == taste.Id && k.Tier == tier && !k.IsSpecial);
                    if (m != null) RecipeCard(ct, m, lab + (tier - 1) * (cw + 12), y, cw, rowH - 12);
                }
            }
            float sy = -GameData.Tastes.Count * rowH;
            LabelAt(ct, state.City.Name + " 한정", 26, Ink, TL, 4, sy - 2, 300, 36);
            int si = 0;
            foreach (var m in GameData.Menus)
                if (m.IsSpecial && m.City == state.Save.cityId) RecipeCard(ct, m, lab + si++ * (cw + 12), sy - 38, cw, rowH - 12);
        }

        void RecipeCard(Transform p, MenuData m, float x, float y, float w, float h)
        {
            bool have = state.IsUnlocked(m.Id), met = state.PrereqMet(m), now = state.Save.researchId == m.Id;
            var c = Box(p, m.Id, have ? new Color(.88f, .95f, .86f) : PaperDim);
            At(c.rectTransform, TL, x, y, w, h);
            var ic = Icon(c.transform, "food_" + m.Id, TC, 0, -6, 92);
            if (!have && !met) ic.color = new Color(.25f, .2f, .28f, .38f);
            LabelAt(c.transform, m.Name, 24, met || have ? Ink : SubInk, TC, 0, -98, w - 8, 32, TextAnchor.MiddleCenter);
            if (have)
            {
                LabelAt(c.transform, $"Lv.{state.MenuLevel(m.Id)}  €{state.MenuPrice(m):0}", 23, Green, BC, 0, 30, w, 30, TextAnchor.MiddleCenter);
                var bar = Bar(c.transform, Green, new Color(.76f, .87f, .74f));
                At((RectTransform)bar.transform, BC, 0, 16, w - 40, 10);
                live.Add(() => bar.Set(LevelProgress(m)));
                return;
            }
            if (now) { LabelAt(c.transform, "연구 중", 25, Blue, BC, 0, 22, w, 36, TextAnchor.MiddleCenter); return; }
            if (!met)
            {
                Icon(c.transform, "lock", TR, -8, -8, 34);
                string cond = m.IsSpecial && !state.IsCityOpen(m.City) ? GameData.City(m.City).Name + " 매장 필요"
                    : $"{GameData.MenuById[m.Prereq].Name}\nLv.{m.PrereqLevel} 필요";
                LabelAt(c.transform, cond, 20, SubInk, BC, 0, 10, w - 10, 56, TextAnchor.MiddleCenter, true);
                return;
            }
            var b = Button(c.transform, "Go", Blue, () => { if (state.StartResearch(m)) Sfx.Play("upgrade"); });
            At((RectTransform)b.transform, BC, 0, 10, w - 24, 58);
            ButtonText(b, $"€{Num(m.ResearchCost)} · {Duration(m.ResearchTime)}", 21);
            live.Add(() => b.SetOn(state.CanResearch(m)));
        }

        // ── 매장 업그레이드 ───────────────────────────────
        void BuildShop()
        {
            Head("매장 꾸미기", $"{state.City.Name} 매장에 적용돼요. 시설은 가게 모습에도 보여요");
            const float rh = 118;
            var ct = Scroll(0, GameData.Upgrades.Count * rh);
            for (int i = 0; i < GameData.Upgrades.Count; i++)
            {
                var u = GameData.Upgrades[i];
                int lv = state.UpgradeLevel(u.Id);
                var c = Box(ct, u.Id, PaperDim);
                At(c.rectTransform, TL, 0, -i * rh, W - 56, rh - 12);
                Icon(c.transform, u.Icon, CL, 14, 0, 82);
                LabelAt(c.transform, u.Name, 29, Ink, TL, 112, -10, 150, 38);
                for (int k = 0; k < u.Max; k++)
                {
                    var pip = Box(c.transform, "Pip", k < lv ? Yellow : Line, Pill, 7f);
                    At(pip.rectTransform, TL, 260 + k * 25, -22, 19, 15);
                }
                LabelAt(c.transform, u.Desc, 20, SubInk, TL, 112, -50, 370, 50, TextAnchor.UpperLeft, true);
                if (state.IsMaxed(u)) { LabelAt(c.transform, "완료", 28, Green, CR, -20, 0, 190, 40, TextAnchor.MiddleCenter); continue; }
                var b = Button(c.transform, "Buy", Coral, () => state.BuyUpgrade(u));
                At((RectTransform)b.transform, CR, -14, 0, 196, 72);
                ButtonText(b, $"€{Num(state.UpgradeCost(u))}", 29);
                live.Add(() => b.SetOn(state.Euro >= state.UpgradeCost(u)));
            }
        }

        // ── 리뷰·단골 ─────────────────────────────────────
        void BuildSns()
        {
            reviewHead = sim.Reviews.Count > 0 ? sim.Reviews[0].GetHashCode() : 0;
            Head("리뷰와 단골", "호평이 쌓이면 바이럴! 혹평엔 답글로 만회할 수 있어요");
            var regs = GameData.Regulars.FindAll(r => r.City == state.Save.cityId);
            float w = (W - 56 - 5 * 8) / 6;
            int need = GameData.Config.I("regular_hearts", 3);
            for (int i = 0; i < regs.Count; i++)
            {
                var r = regs[i];
                var rs = state.Save.regulars.Find(k => k.id == r.Id);
                bool met = rs != null && rs.visits > 0;
                var c = Box(body, r.Id, state.IsRegular(r.Id) ? new Color(1f, .87f, .88f) : PaperDim);
                At(c.rectTransform, TL, i * (w + 8), 0, w, 148);
                var g = new Guest { Trait = r.Trait, Variant = r.Variant };
                var ic = Icon(c.transform, "face_" + g.ModelKey(state.City.Key), TC, 0, -8, 76);
                if (!met) ic.color = new Color(.25f, .2f, .28f, .3f);
                LabelAt(c.transform, met ? r.Name : "???", 21, Ink, TC, 0, -84, w - 4, 28, TextAnchor.MiddleCenter);
                for (int h = 0; h < need; h++)
                {
                    var hi = Icon(c.transform, "buzz", BC, (h - (need - 1) / 2f) * 28, 10, 24);
                    if ((rs?.hearts ?? 0) <= h) hi.color = new Color(.4f, .3f, .35f, .22f);
                }
            }
            if (sim.Reviews.Count == 0)
            {
                LabelAt(body, "아직 리뷰가 없어요.\n손님이 식사를 마치면 여기에 올라와요", 26, SubInk, C, 0, -40, 600, 90, TextAnchor.MiddleCenter, true);
                return;
            }
            const float rh = 118;
            var ct = Scroll(164, sim.Reviews.Count * rh);
            for (int i = 0; i < sim.Reviews.Count; i++)
            {
                var r = sim.Reviews[i];
                var c = Box(ct, "Review", r.Grade == Grade.Bad ? new Color(.93f, .89f, .90f) : PaperDim);
                At(c.rectTransform, TL, 0, -i * rh, W - 56, rh - 12);
                bool canReply = r.Grade == Grade.Bad;
                ReviewRow.Fill(c.transform, r, canReply ? 560 : W - 56);
                if (!canReply) continue;
                if (r.Replied) { LabelAt(c.transform, "답글 완료", 22, Green, CR, -128, 0, 140, 40, TextAnchor.MiddleCenter); continue; }
                var b = Button(c.transform, "Reply", Blue, () => { if (sim.Reply(r)) ui.Notice("정성 어린 답글로 화제성을 되찾았어요", 2.5f); });
                At((RectTransform)b.transform, CR, -128, 0, 150, 66);
                var bt = ButtonText(b, "", 21);
                live.Add(() => { bt.text = $"답글 €{Num(sim.ReplyCost)}"; b.SetOn(state.Euro >= sim.ReplyCost); });
            }
        }

        // ── 낮·밤과 날씨 ──────────────────────────────────
        void BuildSky()
        {
            Head("가게 분위기", "원하는 시간과 날씨를 골라요. 매출에는 영향이 없어요");
            LabelAt(body, "시간", 30, Ink, TL, 4, 0, 300, 44);
            for (int i = 1; i <= 3; i++)
            {
                int k = i;
                var t = (DayTime)i;
                Color c = t == DayTime.Day ? new Color(.62f, .83f, .95f) : t == DayTime.Sunset ? new Color(1f, .72f, .55f) : new Color(.24f, .27f, .48f);
                Choice(i - 1, 3, -52, Atmosphere.TimeName(t), c, t == DayTime.Night, Mathf.Max(1, state.Save.timeMode) == i, () => state.Save.timeMode = k);
            }
            LabelAt(body, "날씨", 30, Ink, TL, 4, -236, 300, 44);
            for (int i = 1; i <= 4; i++)
            {
                int k = i;
                var w = (Weather)i;
                Color c = w == Weather.Clear ? new Color(1f, .89f, .56f) : w == Weather.Cloudy ? new Color(.80f, .83f, .87f) : w == Weather.Rain ? new Color(.60f, .72f, .86f) : new Color(.90f, .95f, 1f);
                Choice(i - 1, 4, -288, Atmosphere.WeatherName(w), c, false, Mathf.Max(1, state.Save.weatherMode) == i, () => state.Save.weatherMode = k);
            }
        }

        void Choice(int col, int cols, float y, string name, Color c, bool dark, bool on, Action pick)
        {
            float w = (W - 56 - (cols - 1) * 12) / cols;
            var b = Button(body, name, c, () => { pick(); state.Touch(); ui.RefreshSky(); }, 1.1f);
            At((RectTransform)b.transform, TL, col * (w + 12), y, w, 156);
            LabelAt(b.Content, name, 32, dark ? Color.white : Ink, C, 0, 0, w - 8, 44, TextAnchor.MiddleCenter);
            if (on) Tag(b.Content, "선택", Green, true);
        }

        // ── 도시 지도 ─────────────────────────────────────
        void BuildMap()
        {
            Head("유럽 지도", "화제성 목표를 달성하면 다음 도시에 매장을 열 수 있어요");
            const float rh = 268;
            float y = 0;
            foreach (var c in GameData.Cities)
            {
                bool opened = state.IsCityOpen(c.Id), here = state.Save.cityId == c.Id;
                var cs = state.CityOf(c.Id);
                var card = Box(body, c.Id, here ? new Color(1f, .90f, .62f) : PaperDim);
                At(card.rectTransform, TL, 0, y, W - 56, rh - 16);
                y -= rh;
                LabelAt(card.transform, c.Name, 42, Ink, TL, 26, -16, 220, 54);
                if (here) Tag(card.transform, "영업 중", Green, true);
                LabelAt(card.transform, c.Desc, 21, SubInk, TL, 26, -72, W - 110, 34, TextAnchor.MiddleLeft, true);
                float x = 26;
                for (int i = 0; i < 3; i++)
                {
                    Icon(card.transform, GameUI.TraitFace((Trait)i), TL, x, -112, 50);
                    LabelAt(card.transform, $"{c.TraitRatio[i] * 100:0}%", 24, Ink, TL, x + 58, -118, 80, 36);
                    x += 138;
                }
                var sp = GameData.Menus.Find(m => m.City == c.Id);
                if (sp != null)
                {
                    Icon(card.transform, "food_" + sp.Id, TL, x + 6, -108, 58);
                    LabelAt(card.transform, "한정 메뉴", 21, SubInk, TL, x + 72, -118, 130, 36);
                }

                if (opened)
                {
                    Icon(card.transform, "buzz", BL, 24, 24, 38);
                    var bar = Bar(card.transform, Pink, Line);
                    At((RectTransform)bar.transform, BL, 72, 34, 250, 18);
                    var t = LabelAt(card.transform, "", 22, SubInk, BL, 334, 24, 170, 38);
                    live.Add(() => { bar.Set((float)(cs.buzz / c.GoalBuzz)); t.text = cs.goalCleared ? "정복 완료!" : $"{Num(cs.buzz)} / {Num(c.GoalBuzz)}"; });
                    if (here) continue;
                    var go = Button(card.transform, "Go", Blue, () => { state.MoveTo(c); Close(); });
                    At((RectTransform)go.transform, BR, -20, 18, 190, 66);
                    ButtonText(go, "이동하기", 27);
                    continue;
                }
                var prev = state.PrevCity(c);
                if (!state.CityConditionMet(c))
                {
                    Icon(card.transform, "lock", BL, 24, 22, 42);
                    LabelAt(card.transform, $"{prev.Name} 화제성 {Num(prev.GoalBuzz)} 달성 시 개방", 24, SubInk, BL, 78, 24, 520, 38);
                    continue;
                }
                var b = Button(card.transform, "Open", Coral, () => { if (state.OpenCity(c)) { Sfx.Play("fanfare"); Close(); } });
                At((RectTransform)b.transform, BR, -20, 18, 300, 70);
                ButtonText(b, $"2호점 열기 €{Num(c.OpenCost)}", 27);
                live.Add(() => b.SetOn(state.CanOpenCity(c)));
            }
            var next = Box(body, "Next", new Color(.93f, .90f, .85f));
            At(next.rectTransform, TL, 0, y, W - 56, 96);
            Icon(next.transform, "nav_map", CL, 20, 0, 60);
            LabelAt(next.transform, "다음 도시는 준비 중이에요", 26, SubInk, CL, 96, 0, 500, 40);
            LabelAt(body, "", 24, Green, TL, 4, y - 110, W - 60, 36);
            var inc = LabelAt(body, "", 24, Green, TL, 6, y - 110, W - 60, 36);
            live.Add(() => inc.text = state.Save.cities.Count > 1 ? $"다른 지점에서 초당 €{state.BranchIncome:0.0} 들어오는 중" : "");
        }
    }

    /// <summary>화면 가운데 뜨는 팝업. 여러 개가 겹치면 순서대로 하나씩 보여 준다.</summary>
    public class PopupHost
    {
        readonly RectTransform root;
        readonly GameState state;
        readonly Queue<Action<RectTransform>> queue = new Queue<Action<RectTransform>>();
        RectTransform cur, card;
        CanvasGroup group;
        float born;
        public bool IsOpen => cur != null;

        public PopupHost(RectTransform r, GameState s) { root = r; state = s; }

        void Show(Action<RectTransform> build) { queue.Enqueue(build); }

        public void Tick()
        {
            if (cur == null)
            {
                if (queue.Count == 0) return;
                var dim = Flat(root, "Popup", new Color(.13f, .08f, .15f, .62f));
                dim.raycastTarget = true;
                cur = Fill(dim.rectTransform);
                group = dim.gameObject.AddComponent<CanvasGroup>();
                card = Card(cur, "Card", Paper, .8f).rectTransform;
                At(card, C, 0, 0, 640, 660);
                born = Time.unscaledTime;
                queue.Dequeue()(card);
            }
            float k = Mathf.Clamp01((Time.unscaledTime - born) / .28f), e = 1 - Mathf.Pow(1 - k, 3);
            group.alpha = k;
            card.localScale = Vector3.one * (.82f + .18f * e + Mathf.Sin(k * Mathf.PI) * .03f);
            cur.SetAsLastSibling();
        }

        void Done() { if (cur != null) UnityEngine.Object.Destroy(cur.gameObject); cur = null; }

        void Ok(string text, Color c, Action act)
        {
            var b = Button(card, "Ok", c, () => { act?.Invoke(); Done(); }, 1f);
            At((RectTransform)b.transform, BC, 0, 34, 420, 92);
            Fill(Label(b.Content, text, 36, Color.white, TextAnchor.MiddleCenter).rectTransform);
        }

        void Titles(string small, string big, Color c)
        {
            LabelAt(card, small, 28, c, TC, 0, -34, 560, 38, TextAnchor.MiddleCenter);
            LabelAt(card, big, 50, Ink, TC, 0, -76, 600, 64, TextAnchor.MiddleCenter);
        }

        public void Reel(WorldView world) => Show(p =>
        {
            ReelView.Build(p, state, world);
            var b = Button(p, "Ok", Coral, Done, 1f);
            At((RectTransform)b.transform, BR, -40, 60, 468, 96);
            Fill(Label(b.Content, "손님 맞으러 가기", 34, Color.white, TextAnchor.MiddleCenter).rectTransform);
        });

        public void Offline(double amount, double away) => Show(p =>
        {
            float cap = GameData.Config.F("offline_cap_hours", 4);
            Titles($"{Duration(away)} 동안 자리를 비웠어요", "가게가 열심히 일했어요", Green);
            Icon(p, "face_staff_tiger", TC, -100, -164, 176);
            Icon(p, "face_staff_bunny", TC, 100, -164, 176);
            Icon(p, "euro", C, -120, -74, 84);
            LabelAt(p, Num(amount), 66, Ink, C, 50, -74, 260, 84);
            LabelAt(p, $"방치 수익은 최대 {cap:0}시간까지 쌓여요", 23, SubInk, BC, 0, 146, 540, 34, TextAnchor.MiddleCenter, true);
            Ok("받기", Green, () => { state.AddEuro(amount); Sfx.Play("coins"); });
        });

        public void Attend() => Show(p =>
        {
            int today = state.AttendDayIfClaimed;
            card.sizeDelta = new Vector2(900, 560);
            Titles("매일 들르면 보상이 커져요", $"출석 {today}일차", Coral);
            for (int d = 1; d <= 7; d++)
            {
                bool got = d < today, now = d == today;
                var c = Box(p, "Day", now ? new Color(1f, .90f, .62f) : PaperDim);
                At(c.rectTransform, TC, (d - 4) * 118, -170, 108, 196);
                LabelAt(c.transform, d + "일", 24, now ? Ink : SubInk, TC, 0, -8, 100, 32, TextAnchor.MiddleCenter);
                var ic = Icon(c.transform, d == 7 ? "gift" : "euro", C, 0, 2, 70);
                if (got) ic.color = new Color(1, 1, 1, .3f);
                LabelAt(c.transform, got ? "완료" : Num(state.AttendReward(d)), 25, got ? Green : Ink, BC, 0, 10, 104, 34, TextAnchor.MiddleCenter);
            }
            Ok("보상 받기", Coral, () => { state.ClaimAttend(); Sfx.Play("coins"); });
        });

        public void NewMenu(MenuData m) => Show(p =>
        {
            Titles("새 레시피 완성!", m.Name, TasteColor(m.Taste));
            var bg = Box(p, "Plate", PaperDim, Pill, .5f);
            At(bg.rectTransform, TC, 0, -160, 250, 250);
            Icon(bg.transform, "food_" + m.Id, C, 0, 0, 216);
            var taste = GameData.TasteById[m.Taste];
            Icon(p, "taste_" + m.Taste, BC, -130, 190, 44);
            LabelAt(p, $"{taste.Name}   €{state.MenuPrice(m):0}", 30, Ink, BC, 40, 190, 280, 44);
            LabelAt(p, m.Desc, 23, SubInk, BC, 0, 146, 580, 34, TextAnchor.MiddleCenter, true);
            Ok(state.SoldHere(m) ? "바로 판매 시작!" : "좋아요!", TasteColor(m.Taste), null);
        });

        public void CityClear(CityData c) => Show(p =>
        {
            int i = GameData.Cities.IndexOf(c);
            bool last = i == GameData.Cities.Count - 1;
            Titles("화제성 목표 달성!", last ? "유럽이 반한 한식집" : $"{c.Name} 정복!", Pink);
            Icon(p, "star", TC, 0, -160, 200);
            string msg = last
                ? $"대접한 손님 {state.Save.served:N0}명   ·   레시피 {state.Save.menus.Count}/{GameData.Menus.Count}\n단골 {state.RegularCount}명   ·   바이럴 {state.Save.viralCount}번\n\n가게는 계속 운영할 수 있어요"
                : $"이제 {GameData.Cities[i + 1].Name}에 2호점을 열 수 있어요.\n{c.Name} 매장은 지점이 되어 계속 돈을 벌어다 줘요";
            LabelAt(p, msg, 25, Ink, BC, 0, 146, 580, 130, TextAnchor.MiddleCenter, true);
            Ok("좋았어!", Pink, () => { if (last) state.Save.endingSeen = true; });
        });
    }
}
