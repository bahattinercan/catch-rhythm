using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class OnboardingOverlayUI : MonoBehaviour
{
    private static readonly string[] TitleKeys =
    {
        "onboarding.controls.title",
        "onboarding.colour.title",
        "onboarding.gates.title"
    };

    private static readonly string[] BodyKeys =
    {
        "onboarding.controls.body",
        "onboarding.colour.body",
        "onboarding.gates.body"
    };

    private GameObject overlayRoot;
    private TextMeshProUGUI titleLabel;
    private TextMeshProUGUI bodyLabel;
    private TextMeshProUGUI nextLabel;
    private TextMeshProUGUI skipLabel;
    private int step;
    private bool visible;
    private GameManager gameManager;

    public bool IsVisible => visible;

    private void Awake()
    {
        BuildOverlay();
        gameManager = GameManager.instance;
    }

    private void OnDestroy()
    {
        if (visible)
            RestoreGameTime();
        LocalizationManager.LanguageChanged -= RefreshLabels;
    }

    public void ShowIfNeeded(bool shouldShow)
    {
        if (!shouldShow || visible)
            return;

        if (overlayRoot == null)
            BuildOverlay();

        step = 0;
        visible = true;
        overlayRoot.SetActive(true);
        RefreshLabels();
        gameManager = GameManager.instance;
        if (gameManager != null)
        {
            gameManager.PauseGame();
            Time.timeScale = 0;
        }
        else
            Time.timeScale = 0;
    }

    public void Next()
    {
        if (!visible)
            return;

        if (step == TitleKeys.Length - 1)
        {
            CompleteTutorial();
            return;
        }

        step++;
        RefreshLabels();
    }

    public void Skip()
    {
        if (visible)
            CompleteTutorial();
    }

    public void CompleteTutorial()
    {
        if (!visible)
            return;

        DataPersistenceManager manager = DataPersistenceManager.instance;
        if (manager == null || manager.gameData == null)
        {
            Debug.LogError("Onboarding could not persist completion because GameData is unavailable.");
        }
        else
        {
            manager.gameData.hasCompletedTutorial = true;
            if (!manager.SaveGame())
                Debug.LogError("Onboarding completion could not be saved.");
        }

        visible = false;
        overlayRoot.SetActive(false);
        RestoreGameTime();
    }

    private void RestoreGameTime()
    {
        visible = false;
        if (gameManager != null && gameManager.eGameState == EGameState.pause)
            gameManager.ResumeGame();
        else
            Time.timeScale = 1;
    }

    private void BuildOverlay()
    {
        overlayRoot = new GameObject("OnboardingOverlay", typeof(RectTransform), typeof(Image));
        overlayRoot.transform.SetParent(transform, false);
        overlayRoot.transform.SetAsLastSibling();
        RectTransform rootRect = overlayRoot.GetComponent<RectTransform>();
        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.one;
        rootRect.sizeDelta = Vector2.zero;
        overlayRoot.GetComponent<Image>().color = new Color(0.04f, 0.05f, 0.1f, 0.95f);

        GameObject card = new GameObject("Card", typeof(RectTransform), typeof(Image));
        card.transform.SetParent(overlayRoot.transform, false);
        card.GetComponent<RectTransform>().sizeDelta = new Vector2(520f, 440f);
        card.GetComponent<Image>().color = new Color(0.12f, 0.14f, 0.22f, 1f);

        titleLabel = CreateText(card.transform, string.Empty, new Vector2(0, 140), 32f, Color.white, new Vector2(460, 70));
        bodyLabel = CreateText(card.transform, string.Empty, new Vector2(0, 20), 23f, new Color(0.85f, 0.87f, 0.92f), new Vector2(440, 160));

        CreateButton(card.transform, "NextButton", new Vector2(105, -145), "onboarding.next", Next, out nextLabel);
        CreateButton(card.transform, "SkipButton", new Vector2(-105, -145), "onboarding.skip", Skip, out skipLabel);
        overlayRoot.SetActive(false);
        LocalizationManager.LanguageChanged += RefreshLabels;
    }

    private void RefreshLabels()
    {
        if (titleLabel == null)
            return;
        titleLabel.text = LocalizationManager.Get(TitleKeys[step]);
        bodyLabel.text = LocalizationManager.Get(BodyKeys[step]);
        nextLabel.text = LocalizationManager.Get(step == TitleKeys.Length - 1 ? "onboarding.finish" : "onboarding.next");
        skipLabel.text = LocalizationManager.Get("onboarding.skip");
    }

    private static void CreateButton(Transform parent, string name, Vector2 position, string key, System.Action callback, out TextMeshProUGUI label)
    {
        GameObject buttonObject = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(parent, false);
        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(190, 55);
        buttonObject.GetComponent<Image>().color = new Color(0.2f, 0.6f, 1f, 1f);
        Button button = buttonObject.GetComponent<Button>();
        button.onClick.AddListener(() => callback());
        label = CreateText(buttonObject.transform, LocalizationManager.Get(key), Vector2.zero, 22f, Color.white, new Vector2(180, 50));
    }

    private static TextMeshProUGUI CreateText(Transform parent, string content, Vector2 position, float size, Color color, Vector2 dimensions)
    {
        GameObject textObject = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(parent, false);
        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.anchoredPosition = position;
        rect.sizeDelta = dimensions;
        TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
        text.text = content;
        text.fontSize = size;
        text.fontStyle = FontStyles.Bold;
        text.color = color;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        return text;
    }
}
