using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class MenuCardUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private Image cardBackground;
    [SerializeField] private Image foodArtwork;
    [SerializeField] private TMP_Text badgeText;
    [SerializeField] private TMP_Text menuNameText;
    [SerializeField] private TMP_Text descText;

    [Header("Card Colors")]
    [SerializeField] private Color starterCardColor = new Color(0.99f, 0.96f, 0.88f, 1f);
    [SerializeField] private Color unlockedCardColor = new Color(0.95f, 0.98f, 0.92f, 1f);

    public void Bind(string menuId, string menuName, string imageFileName, string badgeLabel, string subInfo, bool isStarter)
    {
        if (badgeText != null)
            badgeText.text = badgeLabel;

        if (menuNameText != null)
            menuNameText.text = menuName;

        if (descText != null)
            descText.text = subInfo;

        string cleanName = string.IsNullOrWhiteSpace(imageFileName)
            ? menuId
            : imageFileName.Replace(".png", "").Trim();

        Sprite sprite = Resources.Load<Sprite>($"MenuImages/{cleanName}");

        if (foodArtwork != null)
        {
            foodArtwork.sprite = sprite;
            foodArtwork.enabled = (sprite != null);
            foodArtwork.preserveAspect = true;
            foodArtwork.color = Color.white;
        }

        if (cardBackground != null)
            cardBackground.color = isStarter ? starterCardColor : unlockedCardColor;

        if (sprite == null)
            Debug.LogWarning($"[MenuCardUI] 스프라이트를 못 찾았어: Resources/MenuImages/{cleanName}");
    }
}
