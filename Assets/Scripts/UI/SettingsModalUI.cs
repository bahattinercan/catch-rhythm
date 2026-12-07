using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SettingsModalUI : MonoBehaviour
{
    public static SettingsModalUI Instance { get; private set; }

    private GameObject modalRoot;
    private Slider musicSlider;
    private Slider sfxSlider;
    private Slider sensSlider;
    private readonly System.Collections.Generic.Dictionary<string, TextMeshProUGUI> localizedLabels = new System.Collections.Generic.Dictionary<string, TextMeshProUGUI>();
    private TextMeshProUGUI languageValue;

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
        // Check if modal root already exists as a child
        Transform existing = transform.Find("SettingsModal");
        if (existing != null)
        {
            modalRoot = existing.gameObject;
            modalRoot.SetActive(false);
            return;
        }

        // Dynamically build clean dark modal overlay
        modalRoot = new GameObject("SettingsModal", typeof(RectTransform), typeof(Image));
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
        cardRect.sizeDelta = new Vector2(460f, 600f);
        Image cardImg = card.GetComponent<Image>();
        cardImg.color = new Color(0.12f, 0.14f, 0.22f, 1f);

        // Title
        AddLocalizedText(card.transform, "settings.title", new Vector2(0, 200), 38f, Color.white);

        // Music Volume
        AddLocalizedText(card.transform, "settings.music_volume", new Vector2(0, 130), 22f, new Color(0.8f, 0.8f, 0.8f));
        musicSlider = CreateSlider(card.transform, new Vector2(0, 90), Prefs.GetMusicVolume());
        musicSlider.onValueChanged.AddListener((v) =>
        {
            float volume = Prefs.SetMusicVolume(v);
            foreach (AudioPeer peer in FindObjectsByType<AudioPeer>(FindObjectsSortMode.None))
                peer.ApplyMusicVolume(volume);
        });

        // SFX Volume
        AddLocalizedText(card.transform, "settings.sfx_volume", new Vector2(0, 30), 22f, new Color(0.8f, 0.8f, 0.8f));
        sfxSlider = CreateSlider(card.transform, new Vector2(0, -10), Prefs.GetSfxVolume());
        sfxSlider.onValueChanged.AddListener((v) =>
        {
            float volume = Prefs.SetSfxVolume(v);
            SoundFeedback.Instance?.SetVolume(volume);
        });

        // Touch Sensitivity
        AddLocalizedText(card.transform, "settings.touch_sensitivity", new Vector2(0, -70), 22f, new Color(0.8f, 0.8f, 0.8f));
        sensSlider = CreateSlider(card.transform, new Vector2(0, -110), Mathf.InverseLerp(Prefs.MinimumTouchSensitivity, Prefs.MaximumTouchSensitivity, Prefs.GetTouchSensitivity()));
        sensSlider.onValueChanged.AddListener((v) =>
        {
            float sensitivity = Prefs.SetTouchSensitivity(Mathf.Lerp(Prefs.MinimumTouchSensitivity, Prefs.MaximumTouchSensitivity, v));
            foreach (PlayerMovement player in FindObjectsByType<PlayerMovement>(FindObjectsSortMode.None))
                player.ApplySensitivity(sensitivity);
        });

        AddLocalizedText(card.transform, "settings.language", new Vector2(0, -150), 20f, new Color(0.8f, 0.8f, 0.8f));
        GameObject languageButton = new GameObject("LanguageButton", typeof(RectTransform), typeof(Image), typeof(Button));
        languageButton.transform.SetParent(card.transform, false);
        RectTransform languageRect = languageButton.GetComponent<RectTransform>();
        languageRect.anchoredPosition = new Vector2(0, -180);
        languageRect.sizeDelta = new Vector2(180, 42);
        languageButton.GetComponent<Image>().color = new Color(0.2f, 0.25f, 0.35f, 1f);
        languageValue = CreateText(languageButton.transform, LocalizationManager.Get(LocalizationManager.CurrentLanguage == "en" ? "language.english" : "language.turkish"), Vector2.zero, 20f, Color.white);
        languageButton.GetComponent<Button>().onClick.AddListener(() => LocalizationManager.SetLanguage(LocalizationManager.CurrentLanguage == "en" ? "tr" : "en"));

        // Close Button
        GameObject closeBtnGO = new GameObject("CloseButton", typeof(RectTransform), typeof(Image), typeof(Button));
        closeBtnGO.transform.SetParent(card.transform, false);
        RectTransform btnRect = closeBtnGO.GetComponent<RectTransform>();
        btnRect.anchoredPosition = new Vector2(0, -250);
        btnRect.sizeDelta = new Vector2(240, 55);
        closeBtnGO.GetComponent<Image>().color = new Color(0.2f, 0.6f, 1f, 1f);
        closeBtnGO.GetComponent<Button>().onClick.AddListener(Close);
        AddLocalizedText(closeBtnGO.transform, "common.close", Vector2.zero, 24f, Color.white);
        LocalizationManager.LanguageChanged += RefreshLocalizedLabels;
        RefreshLocalizedLabels();

        modalRoot.SetActive(false);
    }

    private TextMeshProUGUI AddLocalizedText(Transform parent, string key, Vector2 pos, float fontSize, Color color)
    {
        TextMeshProUGUI text = CreateText(parent, LocalizationManager.Get(key), pos, fontSize, color);
        localizedLabels[key] = text;
        return text;
    }

    private void RefreshLocalizedLabels()
    {
        foreach (var label in localizedLabels) label.Value.text = LocalizationManager.Get(label.Key);
        if (languageValue != null) languageValue.text = LocalizationManager.Get(LocalizationManager.CurrentLanguage == "en" ? "language.english" : "language.turkish");
    }

    private void OnDestroy() { LocalizationManager.LanguageChanged -= RefreshLocalizedLabels; }

    public void Open()
    {
        if (modalRoot != null)
        {
            SoundFeedback.Instance?.PlayUIClick();
            modalRoot.SetActive(true);
        }
    }

    public void Close()
    {
        if (modalRoot != null)
        {
            SoundFeedback.Instance?.PlayUIClick();
            modalRoot.SetActive(false);
            PlayerPrefs.Save();
        }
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

    private Slider CreateSlider(Transform parent, Vector2 pos, float initialVal)
    {
        GameObject sliderGO = new GameObject("Slider", typeof(RectTransform), typeof(Slider));
        sliderGO.transform.SetParent(parent, false);
        RectTransform sRect = sliderGO.GetComponent<RectTransform>();
        sRect.anchoredPosition = pos;
        sRect.sizeDelta = new Vector2(300, 30);

        Slider slider = sliderGO.GetComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = initialVal;

        // Background
        GameObject bgGO = new GameObject("Background", typeof(RectTransform), typeof(Image));
        bgGO.transform.SetParent(sliderGO.transform, false);
        RectTransform bgRect = bgGO.GetComponent<RectTransform>();
        bgRect.anchorMin = new Vector2(0, 0.25f);
        bgRect.anchorMax = new Vector2(1, 0.75f);
        bgRect.sizeDelta = Vector2.zero;
        bgGO.GetComponent<Image>().color = new Color(0.2f, 0.25f, 0.35f, 1f);

        // Fill Area
        GameObject fillArea = new GameObject("Fill Area", typeof(RectTransform));
        fillArea.transform.SetParent(sliderGO.transform, false);
        RectTransform fillAreaRect = fillArea.GetComponent<RectTransform>();
        fillAreaRect.anchorMin = new Vector2(0, 0.25f);
        fillAreaRect.anchorMax = new Vector2(1, 0.75f);
        fillAreaRect.sizeDelta = Vector2.zero;

        GameObject fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        fill.transform.SetParent(fillArea.transform, false);
        RectTransform fillRect = fill.GetComponent<RectTransform>();
        fillRect.sizeDelta = Vector2.zero;
        fill.GetComponent<Image>().color = new Color(0.2f, 0.8f, 1f, 1f);
        slider.fillRect = fillRect;

        // Handle Area
        GameObject handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
        handleArea.transform.SetParent(sliderGO.transform, false);
        RectTransform handleAreaRect = handleArea.GetComponent<RectTransform>();
        handleAreaRect.anchorMin = Vector2.zero;
        handleAreaRect.anchorMax = Vector2.one;
        handleAreaRect.sizeDelta = Vector2.zero;

        GameObject handle = new GameObject("Handle", typeof(RectTransform), typeof(Image));
        handle.transform.SetParent(handleArea.transform, false);
        RectTransform handleRect = handle.GetComponent<RectTransform>();
        handleRect.sizeDelta = new Vector2(25, 25);
        handle.GetComponent<Image>().color = Color.white;
        slider.handleRect = handleRect;
        slider.targetGraphic = handle.GetComponent<Image>();

        return slider;
    }
}
