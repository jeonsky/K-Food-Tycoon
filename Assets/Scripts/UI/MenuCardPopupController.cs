using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class MenuCardPopupController : MonoBehaviour
{
    [System.Serializable]
    public struct PopupCardData
    {
        public string menuId;
        public string menuName;
        public string imageFileName;
        public string subInfo;
    }

    [Header("Popup UI")]
    [SerializeField] private GameObject popupRoot;
    [SerializeField] private Image dimBackdrop;
    [SerializeField] private MenuCardUI cardUI;
    [SerializeField] private Button confirmButton;

    [Header("Starter Menu")]
    [SerializeField] private bool showStarterOnStart = true;
    [SerializeField] private PopupCardData starterMenu = new PopupCardData
    {
        menuId = "m01",
        menuName = "떡볶이",
        imageFileName = "m01_tteokbokki",
        subInfo = "기본 판매 메뉴"
    };

    private readonly Queue<PopupCardData> pendingQueue = new Queue<PopupCardData>();
    private bool currentIsStarter;
    private bool isShowing;

    private void Awake()
    {
        if (confirmButton != null)
            confirmButton.onClick.AddListener(OnClickConfirm);

        if (popupRoot != null)
            popupRoot.SetActive(false);
    }

    private void Start()
    {
        if (showStarterOnStart)
            ShowStarterMenuCard(starterMenu);
    }

    // 게임 시작 시 기본 판매 메뉴 카드 표시
    public void ShowStarterMenuCard(PopupCardData data)
    {
        currentIsStarter = true;
        if (string.IsNullOrEmpty(data.subInfo))
            data.subInfo = "기본 판매 메뉴";

        DisplayCard(data, "기본 메뉴", true);
    }

    // 메뉴 연구/해금 완료 시 판매 시작 카드 큐에 추가
    public void EnqueueUnlockedMenuCard(PopupCardData data)
    {
        if (string.IsNullOrEmpty(data.subInfo))
            data.subInfo = "신규 메뉴 판매 시작!";

        pendingQueue.Enqueue(data);

        if (!isShowing)
            ShowNextFromQueue();
    }

    private void ShowNextFromQueue()
    {
        if (pendingQueue.Count == 0)
        {
            isShowing = false;
            if (popupRoot != null)
                popupRoot.SetActive(false);
            return;
        }

        PopupCardData next = pendingQueue.Dequeue();
        DisplayCard(next, "판매 해금!", false);
    }

    private void DisplayCard(PopupCardData data, string badge, bool isStarter)
    {
        isShowing = true;
        currentIsStarter = isStarter;

        if (popupRoot != null)
            popupRoot.SetActive(true);

        // 뒷배경이 비치지 않도록 불투명하게 유지
        if (dimBackdrop != null)
        {
            dimBackdrop.raycastTarget = true;
            dimBackdrop.color = new Color(0.08f, 0.07f, 0.06f, 0.92f);
        }

        if (cardUI != null)
            cardUI.Bind(data.menuId, data.menuName, data.imageFileName, badge, data.subInfo, isStarter);
    }

    private void OnClickConfirm()
    {
        if (pendingQueue.Count > 0)
            ShowNextFromQueue();
        else
        {
            isShowing = false;
            if (popupRoot != null)
                popupRoot.SetActive(false);
        }
    }
}
