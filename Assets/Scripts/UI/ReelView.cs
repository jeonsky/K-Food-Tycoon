using System.Collections.Generic;
using KFood.Core;
using KFood.View;
using UnityEngine;
using UnityEngine.UI;
using static KFood.UI.UITheme;

namespace KFood.UI
{
    /// <summary>
    /// 첫 바이럴 때 한 번만 뜨는 "아웃스타그램 릴스" 화면. 지금 가게 모습을 세로 영상처럼 실시간으로 보여 주고
    /// 조회수와 좋아요가 치솟는다. 두 번째 바이럴부터는 기존 안내 문구만 나온다.
    /// </summary>
    public class ReelView : MonoBehaviour
    {
        static readonly string[] Who = { "먹깨비여우", "주말여행자", "치즈냥", "골목탐험대", "댕댕푸드", "야식요정" };
        static readonly string[] Say = { "여기 어디야?! 당장 간다", "소리만 들어도 배고파", "사장님 호랑이인 거 실화?", "토끼 알바생 너무 귀여워", "이번 주말 약속 여기로 바꿈", "저장 완료. 친구 소환!" };

        class Heart { public RectTransform Rt; public CanvasGroup G; public float Born, X, Sway; }

        WorldView world;
        Text views, likes, comments;
        RectTransform stage, chat;
        readonly List<Heart> hearts = new List<Heart>();
        readonly List<(RectTransform rt, CanvasGroup g)> lines = new List<(RectTransform, CanvasGroup)>();
        float born, nextHeart, nextLine = .9f;
        int line;

        public static void Build(RectTransform card, GameState state, WorldView world)
        {
            card.sizeDelta = new Vector2(1060, 900);
            var v = card.gameObject.AddComponent<ReelView>();
            v.world = world;
            v.born = Time.unscaledTime;

            // 왼쪽: 휴대폰
            var phone = Box(card, "Phone", new Color(.12f, .10f, .15f), null, .62f);
            At(phone.rectTransform, CL, 40, 0, 476, 836);
            var screen = Box(phone.transform, "Screen", Color.white, null, .8f);
            Fill(screen.rectTransform, 14, 14, 14, 14);
            screen.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            var video = Node(screen.transform, "Video").gameObject.AddComponent<RawImage>();
            video.texture = world.StartReel();
            video.raycastTarget = false;
            Fill(video.rectTransform);
            var shadeTop = Flat(screen.transform, "ShadeTop", new Color(0, 0, 0, .34f));
            At(shadeTop.rectTransform, TC, 0, 0, 460, 74);
            var shade = Flat(screen.transform, "Shade", new Color(0, 0, 0, .42f));
            At(shade.rectTransform, BC, 0, 0, 460, 150);
            v.stage = (RectTransform)screen.transform;

            LabelAt(screen.transform, "아웃스타그램", 30, Color.white, TL, 20, -16, 260, 42);
            LabelAt(screen.transform, "릴스", 24, new Color(1, 1, 1, .8f), TR, -20, -18, 90, 38, TextAnchor.MiddleRight);

            // 계정과 설명
            var face = Box(screen.transform, "Face", Paper, Pill, 2f);
            At(face.rectTransform, BL, 18, 82, 58, 58);
            Icon(face.transform, "face_staff_tiger", C, 0, 0, 52);
            LabelAt(screen.transform, "tiger_hansik", 25, Color.white, BL, 88, 104, 240, 34);
            LabelAt(screen.transform, $"호랭이 부뚜막 {state.City.Name}점", 20, new Color(1, 1, 1, .85f), BL, 88, 78, 260, 28, TextAnchor.MiddleLeft, true);
            LabelAt(screen.transform, "#호랭이부뚜막 #숨은맛집 #호랑이사장님", 21, new Color(.75f, .88f, 1f), BL, 20, 38, 420, 32, TextAnchor.MiddleLeft, true);
            v.views = LabelAt(screen.transform, "", 20, new Color(1, 1, 1, .85f), BL, 20, 10, 420, 28, TextAnchor.MiddleLeft, true);

            // 오른쪽 버튼 줄
            Icon(screen.transform, "buzz", BR, -18, 336, 58);
            v.likes = Count(screen.transform, 304);
            Icon(screen.transform, "nav_sns", BR, -18, 238, 54);
            v.comments = Count(screen.transform, 206);

            v.chat = At(Node(screen.transform, "Chat"), BL, 16, 168, 330, 230);

            // 오른쪽: 설명
            LabelAt(card, "릴스가 터졌어요!", 54, Ink, TL, 552, -92, 470, 70);
            LabelAt(card, "손님이 찍은 영상이 아웃스타그램에서\n빠르게 퍼지고 있어요", 27, SubInk, TL, 554, -172, 470, 80, TextAnchor.UpperLeft, true);
            Perk(card, "face_cust_adv_tourist_1", "손님이 2.5배 빠르게 몰려와요", -288);
            Perk(card, "buzz", "리뷰로 얻는 화제성이 2배", -398);
            Perk(card, "nav_sns", "호평이 쌓일 때마다 다시 터져요", -508);
        }

        static Text Count(Transform p, float y)
        {
            var t = LabelAt(p, "", 21, Color.white, BR, -4, y, 90, 28, TextAnchor.MiddleCenter);
            t.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, .5f);
            return t;
        }

        static void Perk(Transform p, string icon, string text, float y)
        {
            var c = Box(p, "Perk", PaperDim);
            At(c.rectTransform, TL, 552, y, 468, 96);
            Icon(c.transform, icon, CL, 16, 0, 66);
            LabelAt(c.transform, text, 26, Ink, CL, 98, 0, 360, 44);
        }

        static string Big(double v) => v >= 10000 ? $"{v / 10000:0.#}만" : Num(v);

        void Update()
        {
            float t = Time.unscaledTime - born, k = Mathf.Clamp01(t / 4.5f), e = Mathf.Pow(k, 2.6f);
            views.text = $"조회수 {Big(128 + e * 1284000 + t * 900 * e)}회";
            likes.text = Big(12 + e * 96400 + t * 70 * e);
            comments.text = Big(3 + e * 5210 + t * 6 * e);

            if (t > nextHeart) { nextHeart = t + Mathf.Lerp(.5f, .13f, k); AddHeart(t); }
            for (int i = hearts.Count - 1; i >= 0; i--)
            {
                var h = hearts[i];
                float a = (t - h.Born) / 1.9f;
                if (a >= 1) { Destroy(h.Rt.gameObject); hearts.RemoveAt(i); continue; }
                h.Rt.anchoredPosition = new Vector2(h.X + Mathf.Sin(a * 7f + h.Sway) * 16f, 384 + a * 360);
                h.Rt.localScale = Vector3.one * Mathf.Min(1, a * 6f);
                h.G.alpha = Mathf.Clamp01((1 - a) * 2f);
            }

            if (t > nextLine) { nextLine = t + 1.15f; AddLine(); }
            for (int i = 0; i < lines.Count; i++)
            {
                float to = (lines.Count - 1 - i) * 74;
                var p = lines[i].rt.anchoredPosition;
                lines[i].rt.anchoredPosition = Vector2.Lerp(p, new Vector2(0, to), 1 - Mathf.Exp(-9 * Time.unscaledDeltaTime));
                lines[i].g.alpha = Mathf.MoveTowards(lines[i].g.alpha, lines.Count - 1 - i > 2 ? 0 : 1, Time.unscaledDeltaTime * 5);
            }
        }

        void AddHeart(float t)
        {
            if (hearts.Count > 18) return;
            var ic = Icon(stage, "buzz", BR, -30, 384, Random.Range(26, 48));
            hearts.Add(new Heart { Rt = ic.rectTransform, G = ic.gameObject.AddComponent<CanvasGroup>(), Born = t, X = Random.Range(-52f, -14f), Sway = Random.value * 6 });
        }

        void AddLine()
        {
            var c = Box(chat, "Line", new Color(0, 0, 0, .46f), null, 1.4f);
            At(c.rectTransform, BL, 0, -60, 326, 66);
            LabelAt(c.transform, Who[line % Who.Length], 18, new Color(1f, .85f, .55f), TL, 14, -5, 290, 26, TextAnchor.MiddleLeft, true);
            LabelAt(c.transform, Say[line % Say.Length], 21, Color.white, TL, 14, -29, 304, 30, TextAnchor.MiddleLeft, true);
            line++;
            var g = c.gameObject.AddComponent<CanvasGroup>();
            g.alpha = 0;
            lines.Add((c.rectTransform, g));
            if (lines.Count > 5) { Destroy(lines[0].rt.gameObject); lines.RemoveAt(0); }
        }

        void OnDestroy() { if (world != null) world.StopReel(); }
    }
}
