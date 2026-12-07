using TMPro;
using UnityEngine;

public class ComboTextUI : MonoBehaviour
{
    private TextMeshProUGUI comboText;
    private RectTransform rectTransform;
    private Vector3 baseScale = Vector3.one;
    private float currentScale = 1.0f;
    private float targetScale = 1.0f;
    private float displayTimer = 0f;
    private int lastCombo = 0;
    private int lastMultiplier = 1;

    [Header("Colors per Multiplier Tier")]
    public Color tier1Color = new Color(0.2f, 0.9f, 1f, 1f);   // 1x (Cyan)
    public Color tier2Color = new Color(1f, 0.85f, 0.1f, 1f);  // 2x (Gold)
    public Color tier3Color = new Color(1f, 0.5f, 0.1f, 1f);   // 3x (Orange)
    public Color tier4Color = new Color(0.9f, 0.2f, 1f, 1f);   // 4x (Neon Purple)
    public Color breakColor = new Color(1f, 0.2f, 0.2f, 1f);   // Break (Red)

    private void Awake()
    {
        SetupUI();
    }

    private void Start()
    {
        if (GameManager.instance != null)
        {
            GameManager.instance.OnComboChanged += HandleComboChanged;
        }
        LocalizationManager.LanguageChanged += RefreshLocalizedText;
    }

    private void OnDestroy()
    {
        LocalizationManager.LanguageChanged -= RefreshLocalizedText;
        if (GameManager.instance != null)
        {
            GameManager.instance.OnComboChanged -= HandleComboChanged;
        }
    }

    private void RefreshLocalizedText()
    {
        if (comboText == null) return;
        if (lastCombo > 1) comboText.text = LocalizationManager.Get("combo.active", lastCombo, lastMultiplier);
        else if (lastCombo == 0 && displayTimer > 0f) comboText.text = LocalizationManager.Get("combo.lost");
    }

    private void SetupUI()
    {
        comboText = GetComponent<TextMeshProUGUI>();
        if (comboText == null)
        {
            GameObject comboGO = new GameObject("ComboText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            comboGO.transform.SetParent(transform, false);

            rectTransform = comboGO.GetComponent<RectTransform>();
            rectTransform.anchorMin = new Vector2(0.5f, 0.72f);
            rectTransform.anchorMax = new Vector2(0.5f, 0.72f);
            rectTransform.pivot = new Vector2(0.5f, 0.5f);
            rectTransform.anchoredPosition = Vector2.zero;
            rectTransform.sizeDelta = new Vector2(400f, 100f);

            comboText = comboGO.GetComponent<TextMeshProUGUI>();
            comboText.alignment = TextAlignmentOptions.Center;
            comboText.fontSize = 42f;
            comboText.fontStyle = FontStyles.Bold;
            comboText.raycastTarget = false;
        }
        else
        {
            rectTransform = comboText.rectTransform;
        }

        comboText.text = "";
        baseScale = rectTransform.localScale;
    }

    private void HandleComboChanged(int combo, int multiplier)
    {
        if (combo > 1)
        {
            // Active combo streak
            comboText.text = LocalizationManager.Get("combo.active", combo, multiplier);

            // Tier color
            if (multiplier >= 4) comboText.color = tier4Color;
            else if (multiplier >= 3) comboText.color = tier3Color;
            else if (multiplier >= 2) comboText.color = tier2Color;
            else comboText.color = tier1Color;

            // Punch scale
            currentScale = 1.35f;
            displayTimer = 1.5f;

            // Milestone sound
            if (combo == 10 || combo == 25 || combo == 50 || combo == 100)
            {
                SoundFeedback.Instance?.PlayVictory();
                CameraShake.Instance?.InduceStress(0.3f);
            }
        }
        else if (combo == 0 && lastCombo >= 5)
        {
            // Combo break
            comboText.text = LocalizationManager.Get("combo.lost");
            comboText.color = breakColor;
            currentScale = 1.25f;
            displayTimer = 0.8f;
        }
        else
        {
            comboText.text = "";
        }

        lastCombo = combo;
        lastMultiplier = multiplier;
    }

    private void Update()
    {
        if (rectTransform == null || comboText == null)
            return;

        // Smooth scale return
        if (currentScale > 1.0f)
        {
            currentScale = Mathf.Lerp(currentScale, 1.0f, Time.unscaledDeltaTime * 10f);
            rectTransform.localScale = baseScale * currentScale;
        }

        // Display timer and fade out
        if (displayTimer > 0f)
        {
            displayTimer -= Time.unscaledDeltaTime;
            if (displayTimer <= 0.4f)
            {
                Color c = comboText.color;
                c.a = Mathf.Clamp01(displayTimer / 0.4f);
                comboText.color = c;
            }
        }
        else if (comboText.text != "" && lastCombo <= 1)
        {
            comboText.text = "";
        }
    }
}
