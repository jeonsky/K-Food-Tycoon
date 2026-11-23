using KFood.Core;
using KFood.Data;
using UnityEngine;

namespace KFood.View
{
    /// <summary>
    /// 레퍼런스 시안(image_58f08e)처럼 과하지 않게 둥근 카드 프레임과 알약형 확인 버튼을 구현하는 불투명 팝업.
    /// </summary>
    public class MenuCardPopupUI : MonoBehaviour
    {
        GameState state;
        bool isFirstCardShown;

        Texture2D dimTex;
        Texture2D cardShadowTex;
        Texture2D cardBgTex;
        Texture2D photoFrameTex;
        Texture2D btnBevelTex;
        Texture2D btnNormalTex;
        Texture2D btnActiveTex;

        Texture2D currentPhoto;
        string loadedPhotoId;

        public void Init(GameState s)
        {
            state = s;
            isFirstCardShown = false;

            dimTex = MakeSolidTex(new Color(0.08f, 0.07f, 0.06f, 0.96f));

            // 카드: 적당히 둥근 모서리(반경 28) + 부드러운 아래 그림자
            cardShadowTex = MakeRoundedShapeTex(256, 300, 28f, new Color(0.14f, 0.10f, 0.06f, 0.24f), Color.clear, 0f);
            cardBgTex = MakeRoundedShapeTex(256, 300, 28f, new Color(0.992f, 0.968f, 0.914f, 1.0f), new Color(0.945f, 0.902f, 0.825f, 1.0f), 1.5f);

            // 사진 액자: 살짝만 둥근 모서리(반경 16)
            photoFrameTex = MakeRoundedShapeTex(220, 220, 16f, new Color(0.955f, 0.928f, 0.868f, 1.0f), new Color(0.895f, 0.858f, 0.785f, 1.0f), 1.5f);

            // 버튼: 둥근 알약 형태
            btnBevelTex = MakeRoundedShapeTex(260, 76, 38f, new Color(0.76f, 0.31f, 0.19f, 1.0f), Color.clear, 0f);
            btnNormalTex = MakeRoundedShapeTex(260, 76, 38f, new Color(0.905f, 0.435f, 0.285f, 1.0f), new Color(0.84f, 0.37f, 0.23f, 1.0f), 1.0f);
            btnActiveTex = MakeRoundedShapeTex(260, 76, 38f, new Color(0.80f, 0.35f, 0.21f, 1.0f), new Color(0.72f, 0.29f, 0.17f, 1.0f), 1.0f);
        }

        static Texture2D MakeSolidTex(Color col)
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            for (int y = 0; y < 2; y++)
                for (int x = 0; x < 2; x++)
                    tex.SetPixel(x, y, col);
            tex.Apply();
            return tex;
        }

        static Texture2D MakeRoundedShapeTex(int width, int height, float radius, Color fillColor, Color borderColor, float borderWidth)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;

            float maxR = Mathf.Min(width, height) * 0.5f - 1f;
            float r = Mathf.Clamp(radius, 1f, maxR);
            float innerR = Mathf.Max(0.5f, r - borderWidth);

            float minX = r;
            float maxX = width - r;
            float minY = r;
            float maxY = height - r;

            for (int y = 0; y < height; y++)
            {
                float py = y + 0.5f;
                for (int x = 0; x < width; x++)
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
                        Color col = fillColor;

                        if (borderWidth > 0f && dist > innerR - 0.5f)
                        {
                            float t = Mathf.Clamp01((dist - (innerR - 0.5f)) / Mathf.Max(0.5f, borderWidth));
                            col = Color.Lerp(fillColor, borderColor, t);
                        }

                        col.a *= alpha;
                        tex.SetPixel(x, y, col);
                    }
                }
            }

            tex.Apply();
            return tex;
        }

        Texture2D GetFoodPhoto(string menuId)
        {
            if (loadedPhotoId == menuId) return currentPhoto;
            loadedPhotoId = menuId;
            currentPhoto = Resources.Load<Texture2D>($"MenuImages/{menuId}");
            return currentPhoto;
        }

        void OnGUI()
        {
            if (state == null || !state.HasPendingCard) return;

            MenuData card = state.CurrentPendingCard;
            if (card == null) return;

            if (cardBgTex == null)
                Init(state);

            // 1. 불투명 배경 레이어
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), dimTex, ScaleMode.StretchToFill);

            // 2. 두 번째 시안 비율의 둥근 카드 + 그림자
            float maxW = Screen.width - 48f;
            float maxH = Screen.height - 48f;
            float w = Mathf.Min(430f, maxW);
            float h = Mathf.Min(525f, maxH);
            if (h / w > 1.24f) w = h / 1.24f;
            else h = w * 1.22f;

            float x = (Screen.width - w) * 0.5f;
            float y = (Screen.height - h) * 0.5f;

            GUI.DrawTexture(new Rect(x - 3f, y + 6f, w + 6f, h + 8f), cardShadowTex, ScaleMode.StretchToFill);
            GUI.DrawTexture(new Rect(x, y, w, h), cardBgTex, ScaleMode.StretchToFill);

            var badgeStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.RoundToInt(w * 0.033f),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.88f, 0.43f, 0.27f) }
            };
            var titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.RoundToInt(w * 0.068f),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.24f, 0.19f, 0.15f) }
            };
            var specStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.RoundToInt(w * 0.036f),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.32f, 0.27f, 0.22f) }
            };
            var btnStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = Mathf.RoundToInt(w * 0.062f),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { background = btnNormalTex, textColor = Color.white },
                hover = { background = btnNormalTex, textColor = Color.white },
                active = { background = btnActiveTex, textColor = Color.white }
            };
            var footerStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.RoundToInt(w * 0.035f),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.84f, 0.45f, 0.30f) }
            };
            var fallbackStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.RoundToInt(w * 0.036f),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.45f, 0.39f, 0.33f) }
            };

            string badge = !isFirstCardShown && card.StartUnlocked
                ? "ROAST & STREET • 로마 야시장 첫 메뉴"
                : "NEW MENU • 새 메뉴 획득!";

            float padX = w * 0.07f;
            float badgeY = y + h * 0.055f;
            float badgeH = h * 0.05f;
            GUI.Label(new Rect(x + padX, badgeY, w - padX * 2f, badgeH), badge, badgeStyle);

            float titleY = badgeY + badgeH + h * 0.008f;
            float titleH = h * 0.082f;
            GUI.Label(new Rect(x + padX, titleY, w - padX * 2f, titleH), card.Name, titleStyle);

            // 3. 중앙 정사각형에 가까운 음식 액자
            float frameSize = Mathf.Min(w * 0.5f, h * 0.4f);
            float frameX = x + (w - frameSize) * 0.5f;
            float frameY = titleY + titleH + h * 0.025f;

            GUI.DrawTexture(new Rect(frameX, frameY, frameSize, frameSize), photoFrameTex, ScaleMode.StretchToFill);

            Texture2D photo = GetFoodPhoto(card.Id);
            float inset = frameSize * 0.075f;
            Rect innerRect = new Rect(frameX + inset, frameY + inset, frameSize - inset * 2f, frameSize - inset * 2f);

            if (photo != null)
            {
                float texAspect = (float)photo.width / Mathf.Max(1f, photo.height);
                float boxAspect = innerRect.width / Mathf.Max(1f, innerRect.height);
                Rect drawRect = innerRect;

                if (texAspect > boxAspect)
                {
                    float fittedH = innerRect.width / texAspect;
                    drawRect = new Rect(innerRect.x, innerRect.y + (innerRect.height - fittedH) * 0.5f, innerRect.width, fittedH);
                }
                else
                {
                    float fittedW = innerRect.height * texAspect;
                    drawRect = new Rect(innerRect.x + (innerRect.width - fittedW) * 0.5f, innerRect.y, fittedW, innerRect.height);
                }

                GUI.DrawTexture(drawRect, photo, ScaleMode.StretchToFill);
            }
            else
            {
                GUI.Label(innerRect, $"음식 사진 영역\n({card.Id})", fallbackStyle);
            }

            // 4. 스펙 줄 -> 둥근 확인 버튼 -> 하단 안내 문구
            float specY = frameY + frameSize + h * 0.032f;
            float specH = h * 0.055f;
            GUI.Label(
                new Rect(x + 12f, specY, w - 24f, specH),
                $"카테고리: {card.Category}  |  판매가: €{card.Price}  |  조리: {card.CookTime:0.#}초",
                specStyle
            );

            float btnW = w * 0.65f;
            float btnH = h * 0.122f;
            float btnX = x + (w - btnW) * 0.5f;
            float btnY = specY + specH + h * 0.032f;

            GUI.DrawTexture(new Rect(btnX, btnY + 4f, btnW, btnH), btnBevelTex, ScaleMode.StretchToFill);
            if (GUI.Button(new Rect(btnX, btnY, btnW, btnH), "확인", btnStyle))
            {
                isFirstCardShown = true;
                state.ConfirmCurrentCard();
            }

            float footerY = btnY + btnH + h * 0.028f;
            float footerH = h * 0.05f;
            GUI.Label(
                new Rect(x + 16f, footerY, w - 32f, footerH),
                "확인 버튼을 클릭하여 메뉴를 추가합니다!",
                footerStyle
            );
        }
    }
}
