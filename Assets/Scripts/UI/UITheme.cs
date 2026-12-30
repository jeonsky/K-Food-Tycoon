using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace KFood.UI
{
    /// <summary>화면 전체가 공유하는 색·폰트·모서리와 생성 헬퍼. 여기만 고치면 모든 화면에 반영된다.</summary>
    public static class UITheme
    {
        static Color Hex(int rgb) => new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);

        public static readonly Color Paper = Hex(0xFFF9EE), PaperDim = Hex(0xF4E8D3), Line = Hex(0xE6D5B8);
        public static readonly Color Ink = Hex(0x3B2A3F), SubInk = Hex(0x7A6875), Faint = Hex(0xB5A49A);
        public static readonly Color Coral = Hex(0xFF6B4A), Green = Hex(0x4FA66A), Yellow = Hex(0xFFC53D), Blue = Hex(0x4C8FC4), Pink = Hex(0xF2557A), Off = Hex(0xCDBFAE);

        public static Color TasteColor(string taste) => taste switch
        {
            "spicy" => Hex(0xE8503A), "mild" => Hex(0x5DA77F), "sweet" => Hex(0xF07FA3), "savory" => Hex(0xA8623C), _ => SubInk
        };

        static Font title, body;
        /// <summary>제목·숫자·버튼용 둥근 글꼴</summary>
        public static Font Title => title != null ? title : title = LoadFont("YeonSung");
        /// <summary>설명·리뷰 본문용 글꼴</summary>
        public static Font Body => body != null ? body : body = LoadFont("Pretendard-Bold");

        static Font LoadFont(string name)
        {
            var f = Resources.Load<Font>("Fonts/" + name);
            return f != null ? f : Font.CreateDynamicFontFromOSFont(new[] { "Apple SD Gothic Neo", "Malgun Gothic", "NanumGothic", "Arial" }, 32);
        }

        // ── 스프라이트 ────────────────────────────────────
        static Sprite round, pill;
        static Texture2D circle;
        public static Sprite Round => round != null ? round : round = MakeRound(96, 28);
        public static Sprite Pill => pill != null ? pill : pill = MakeRound(128, 62);
        public static Texture2D CircleTexture => circle != null ? circle : circle = RoundTexture(64, 31);

        static Texture2D RoundTexture(int size, float r)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float cx = Mathf.Clamp(x + .5f, r + 1, size - r - 1), cy = Mathf.Clamp(y + .5f, r + 1, size - r - 1);
                    float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(cx, cy));
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(r + .5f - d) * 255));
                }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        static Sprite MakeRound(int size, int r)
        {
            float b = r + 1;
            return Sprite.Create(RoundTexture(size, r), new Rect(0, 0, size, size), new Vector2(.5f, .5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
        }

        // ── 배치 ─────────────────────────────────────────
        /// <summary>부모의 한 지점(anchor)을 기준으로 고정 크기로 놓는다. 피벗도 같은 지점.</summary>
        public static RectTransform At(RectTransform rt, Vector2 anchor, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        public static readonly Vector2 TL = new Vector2(0, 1), TC = new Vector2(.5f, 1), TR = new Vector2(1, 1), CL = new Vector2(0, .5f), C = new Vector2(.5f, .5f),
            CR = new Vector2(1, .5f), BL = new Vector2(0, 0), BC = new Vector2(.5f, 0), BR = new Vector2(1, 0);

        public static RectTransform Fill(RectTransform rt, float l = 0, float b = 0, float r = 0, float t = 0)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(l, b); rt.offsetMax = new Vector2(-r, -t);
            return rt;
        }

        public static RectTransform Node(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        // ── 부품 ─────────────────────────────────────────
        public static Image Box(Transform parent, string name, Color c, Sprite s = null, float corner = 1f)
        {
            var img = Node(parent, name).gameObject.AddComponent<Image>();
            img.sprite = s != null ? s : Round;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = corner;       // 클수록 모서리가 작아진다
            img.color = c;
            img.raycastTarget = false;
            return img;
        }

        public static Image Flat(Transform parent, string name, Color c)
        {
            var img = Node(parent, name).gameObject.AddComponent<Image>();
            img.color = c;
            img.raycastTarget = false;
            return img;
        }

        /// <summary>그림자가 깔린 카드</summary>
        public static Image Card(Transform parent, string name, Color c, float corner = 1f)
        {
            var img = Box(parent, name, c, null, corner);
            var sh = img.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(.23f, .14f, .16f, .22f);
            sh.effectDistance = new Vector2(0, -6);
            img.raycastTarget = true;
            return img;
        }

        public static Image Icon(Transform parent, string icon, Vector2 anchor, float x, float y, float size)
        {
            var img = Flat(parent, "Icon", Color.white);
            SetIcon(img, icon);
            At(img.rectTransform, anchor, x, y, size, size);
            return img;
        }

        public static void SetIcon(Image img, string icon)
        {
            img.sprite = KFood.View.Assets3D.Icon(icon);
            img.preserveAspect = true;
            img.enabled = img.sprite != null;
        }

        /// <summary>붓글씨체는 같은 크기여도 작아 보여서 조금 키운다.</summary>
        public static int TitleSize(int size) => Mathf.RoundToInt(size * 1.12f);

        public static Text Label(Transform parent, string text, int size, Color c, TextAnchor a = TextAnchor.MiddleLeft, bool bodyFont = false)
        {
            var t = Node(parent, "Text").gameObject.AddComponent<Text>();
            // 붓글씨체는 작아지면 읽기 어려워서, 24 미만은 본문 글꼴로 바꾼다
            bool brush = !bodyFont && size >= 24;
            t.font = brush ? Title : Body;
            t.fontSize = brush ? TitleSize(size) : bodyFont ? size : size - 1;
            t.color = c;
            t.alignment = a;
            t.text = text;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        public static Text LabelAt(Transform parent, string text, int size, Color c, Vector2 anchor, float x, float y, float w, float h, TextAnchor a = TextAnchor.MiddleLeft, bool bodyFont = false)
        {
            var t = Label(parent, text, size, c, a, bodyFont);
            At(t.rectTransform, anchor, x, y, w, h);
            return t;
        }

        public static UIBar Bar(Transform parent, Color fill, Color back)
        {
            var bg = Box(parent, "Bar", back, Pill, 6f);
            var bar = bg.gameObject.AddComponent<UIBar>();
            bar.Fill = Box(bg.transform, "Fill", fill, Pill, 6f);
            bar.Set(0, true);
            return bar;
        }

        public static UIButton Button(Transform parent, string name, Color c, Action onClick, float corner = 1.3f)
        {
            var root = Node(parent, name);
            var hit = root.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            var b = root.gameObject.AddComponent<UIButton>();
            b.Lip = Box(root, "Lip", c, null, corner);
            Fill(b.Lip.rectTransform);
            b.Face = Box(root, "Face", c, null, corner);
            Fill(b.Face.rectTransform, 0, 7);
            b.OnClick = onClick;
            b.SetColor(c);
            return b;
        }

        public static string Num(double v)
        {
            if (v >= 1e9) return (v / 1e9).ToString("0.##") + "B";
            if (v >= 1e6) return (v / 1e6).ToString("0.##") + "M";
            if (v >= 1e5) return (v / 1e3).ToString("0.#") + "K";
            return Math.Floor(v).ToString("N0");
        }

        public static string Duration(double sec)
        {
            int s = (int)Math.Ceiling(sec), h = s / 3600, m = s % 3600 / 60;
            if (h > 0) return m > 0 ? $"{h}시간 {m}분" : $"{h}시간";
            if (m > 0) return s % 60 > 0 ? $"{m}분 {s % 60}초" : $"{m}분";
            return $"{s}초";
        }
    }

    /// <summary>값이 부드럽게 따라가는 진행 바</summary>
    public class UIBar : MonoBehaviour
    {
        public Image Fill;
        float target, cur;

        public void Set(float v, bool now = false) { target = Mathf.Clamp01(v); if (now) { cur = target; Apply(); } }

        void Apply()
        {
            Fill.enabled = cur > .004f;
            Fill.rectTransform.anchorMin = Vector2.zero;
            Fill.rectTransform.anchorMax = new Vector2(Mathf.Max(.03f, cur), 1);
            Fill.rectTransform.offsetMin = Fill.rectTransform.offsetMax = Vector2.zero;
        }

        void Update()
        {
            if (Mathf.Abs(cur - target) < .0005f) return;
            cur = Mathf.Lerp(cur, target, 1f - Mathf.Exp(-10f * Time.unscaledDeltaTime));
            Apply();
        }
    }

    /// <summary>아래쪽 턱이 있는 입체 버튼. 누르면 턱만큼 내려간다.</summary>
    public class UIButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
    {
        public Image Face, Lip;
        public Action OnClick;
        public bool FireOnDown;
        bool on = true;
        Color color;
        public RectTransform Content => Face.rectTransform;

        public void SetColor(Color c)
        {
            color = c;
            Face.color = on ? c : UITheme.Off;
            Color.RGBToHSV(Face.color, out float h, out float s, out float v);
            Lip.color = Color.HSVToRGB(h, Mathf.Min(1, s * 1.1f), v * .78f);
        }

        public void SetOn(bool v) { if (on == v) return; on = v; SetColor(color); }

        void Press(bool down)
        {
            Face.rectTransform.offsetMin = new Vector2(0, down ? 1 : 7);
            Face.rectTransform.offsetMax = new Vector2(0, down ? -6 : 0);
        }

        void OnDisable() { if (Face != null) Press(false); }
        public void OnPointerDown(PointerEventData e) { Press(true); if (FireOnDown && on) OnClick?.Invoke(); }
        public void OnPointerUp(PointerEventData e) => Press(false);

        public void OnPointerClick(PointerEventData e)
        {
            if (FireOnDown) return;
            KFood.View.Sfx.Play(on ? "click" : "deny", .5f);
            if (on) OnClick?.Invoke();
        }
    }

    /// <summary>빈 곳을 눌렀을 때 반응하는 투명 판</summary>
    public class TapCatcher : MonoBehaviour, IPointerDownHandler
    {
        public Action<Vector2> OnTap;
        public void OnPointerDown(PointerEventData e) => OnTap?.Invoke(e.position);
    }
}
