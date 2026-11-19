using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PurchaseConfirmationUI : MonoBehaviour
{
    public static PurchaseConfirmationUI Instance { get; private set; }

    private GameObject modalRoot;
    private TextMeshProUGUI titleText;
    private TextMeshProUGUI messageText;
    private Button confirmButton;
    private Button cancelButton;
    private Action onConfirmedAction;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        SetupModalUI();
    }

    private void SetupModalUI()
    {
        modalRoot = new GameObject("PurchaseModal", typeof(RectTransform), typeof(Image));
        modalRoot.transform.SetParent(transform, false);
        modalRoot.transform.SetAsLastSibling();

        RectTransform rootRect = modalRoot.GetComponent<RectTransform>();
        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.one;
        rootRect.sizeDelta = Vector2.zero;

        Image bg = modalRoot.GetComponent<Image>();
        bg.color = new Color(0.04f, 0.05f, 0.1f, 0.95f);

        // Card Container
        GameObject card = new GameObject("Card", typeof(RectTransform), typeof(Image));
        card.transform.SetParent(modalRoot.transform, false);
        RectTransform cardRect = card.GetComponent<RectTransform>();
        cardRect.sizeDelta = new Vector2(480f, 340f);
        Image cardImg = card.GetComponent<Image>();
        cardImg.color = new Color(0.12f, 0.14f, 0.22f, 1f);

        // Title
        titleText = CreateText(card.transform, "UNLOCK SONG", new Vector2(0, 110), 32f, Color.white);

        // Message
        messageText = CreateText(card.transform, "Do you want to unlock this song?", new Vector2(0, 25), 22f, new Color(0.85f, 0.85f, 0.9f));
        messageText.rectTransform.sizeDelta = new Vector2(420, 100);

        // Confirm Button
        GameObject confirmGO = new GameObject("ConfirmButton", typeof(RectTransform), typeof(Image), typeof(Button));
        confirmGO.transform.SetParent(card.transform, false);
        RectTransform confirmRect = confirmGO.GetComponent<RectTransform>();
        confirmRect.anchoredPosition = new Vector2(-100, -100);
        confirmRect.sizeDelta = new Vector2(170, 50);
        confirmGO.GetComponent<Image>().color = new Color(0.15f, 0.75f, 0.35f, 1f);
        confirmButton = confirmGO.GetComponent<Button>();
        confirmButton.onClick.AddListener(OnConfirmClicked);
        CreateText(confirmGO.transform, "CONFIRM", Vector2.zero, 22f, Color.white);

        // Cancel Button
        GameObject cancelGO = new GameObject("CancelButton", typeof(RectTransform), typeof(Image), typeof(Button));
        cancelGO.transform.SetParent(card.transform, false);
        RectTransform cancelRect = cancelGO.GetComponent<RectTransform>();
        cancelRect.anchoredPosition = new Vector2(100, -100);
        cancelRect.sizeDelta = new Vector2(170, 50);
        cancelGO.GetComponent<Image>().color = new Color(0.4f, 0.45f, 0.55f, 1f);
        cancelButton = cancelGO.GetComponent<Button>();
        cancelButton.onClick.AddListener(Close);
        CreateText(cancelGO.transform, "CANCEL", Vector2.zero, 22f, Color.white);

        modalRoot.SetActive(false);
    }

    public void PromptPurchase(int songId, string songTitle, int price, int currentCrystals, Action onConfirm)
    {
        onConfirmedAction = onConfirm;
        modalRoot.SetActive(true);
        SoundFeedback.Instance?.PlayUIClick();

        if (currentCrystals < price)
        {
            titleText.text = "NOT ENOUGH CRYSTALS";
            titleText.color = new Color(1f, 0.3f, 0.3f);
            messageText.text = $"You need <color=#FFD700>{price}</color> crystals to unlock this track.\nYou currently have <color=#00FFFF>{currentCrystals}</color>.";
            confirmButton.gameObject.SetActive(false);
            cancelButton.GetComponentInChildren<TextMeshProUGUI>().text = "OK";
            cancelButton.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -100);
        }
        else
        {
            titleText.text = "UNLOCK TRACK";
            titleText.color = Color.white;
            messageText.text = $"Unlock '<color=#00FFFF>{songTitle}</color>'\nfor <color=#FFD700>{price}</color> crystals?\nRemaining: {currentCrystals - price}";
            confirmButton.gameObject.SetActive(true);
            cancelButton.GetComponentInChildren<TextMeshProUGUI>().text = "CANCEL";
            cancelButton.GetComponent<RectTransform>().anchoredPosition = new Vector2(100, -100);
        }
    }

    private void OnConfirmClicked()
    {
        SoundFeedback.Instance?.PlayUIClick();
        modalRoot.SetActive(false);
        onConfirmedAction?.Invoke();
    }

    public void Close()
    {
        SoundFeedback.Instance?.PlayUIClick();
        modalRoot.SetActive(false);
    }

    private TextMeshProUGUI CreateText(Transform parent, string content, Vector2 pos, float fontSize, Color color)
    {
        GameObject textGO = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        textGO.transform.SetParent(parent, false);
        RectTransform rt = textGO.GetComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(400, 50);

        TextMeshProUGUI tmp = textGO.GetComponent<TextMeshProUGUI>();
        tmp.text = content;
        tmp.fontSize = fontSize;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;
        return tmp;
    }
}
