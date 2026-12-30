using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static KFood.UI.UITheme;

namespace KFood.UI
{
    /// <summary>시작 화면. 브라우저는 첫 클릭 전까지 소리를 막기 때문에, 한 번 눌러야 음악과 게임이 시작된다.</summary>
    public class TitleScreen : MonoBehaviour, IPointerDownHandler
    {
        Action start;
        CanvasGroup group;
        RectTransform logo, prompt;
        float born, leaving = -1;

        public static void Show(Transform parent, Action onStart)
        {
            var go = new GameObject("Title", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(parent, false);
            var c = go.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 10;
            var sc = go.GetComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1920, 1080);
            sc.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            var t = go.AddComponent<TitleScreen>();
            t.start = onStart;
            t.group = go.AddComponent<CanvasGroup>();
            t.born = Time.unscaledTime;
            var dim = Flat(go.transform, "Dim", new Color(.13f, .08f, .15f, .38f));
            dim.raycastTarget = true;
            Fill(dim.rectTransform);

            var card = Card(go.transform, "Logo", Paper, .7f);
            card.raycastTarget = false;
            t.logo = At(card.rectTransform, C, 0, 40, 860, 380);
            Icon(card.transform, "face_cust_gou_tourist_1", TC, -330, 112, 190);
            Icon(card.transform, "face_staff_bunny", TC, -170, 150, 220);
            Icon(card.transform, "face_staff_tiger", TC, 0, 146, 260);
            Icon(card.transform, "face_cust_con_local_1", TC, 172, 128, 210);
            Icon(card.transform, "face_cust_adv_local_2", TC, 334, 100, 190);
            LabelAt(card.transform, "K-Food Tycoon", 108, Ink, TC, 0, -122, 840, 130, TextAnchor.MiddleCenter);
            LabelAt(card.transform, "호랑이 사장님의 세계 정복 한식당", 34, Coral, TC, 0, -262, 800, 50, TextAnchor.MiddleCenter);

            var p = Box(go.transform, "Prompt", Coral, Pill, 1.1f);
            p.raycastTarget = false;
            t.prompt = At(p.rectTransform, C, 0, -262, 460, 96);
            Fill(Label(p.transform, "눌러서 시작하기", 40, Color.white, TextAnchor.MiddleCenter).rectTransform);
            LabelAt(go.transform, $"v{Application.version}   © 2026 jeonsky   음악 무단 사용 금지", 22, new Color(1, 1, 1, .85f), BC, 0, 28, 900, 34, TextAnchor.MiddleCenter, true);
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (leaving >= 0) return;
            leaving = 0;
            start?.Invoke();
        }

        void Update()
        {
            float t = Time.unscaledTime - born;
            float k = Mathf.Clamp01(t / .5f), e = 1 - Mathf.Pow(1 - k, 3);
            logo.localScale = Vector3.one * (.86f + .14f * e);
            prompt.localScale = Vector3.one * (1 + Mathf.Sin(t * 3.4f) * .035f);
            if (leaving < 0) return;
            leaving += Time.unscaledDeltaTime * 3.2f;
            group.alpha = 1 - leaving;
            if (leaving >= 1) Destroy(gameObject);
        }
    }
}
