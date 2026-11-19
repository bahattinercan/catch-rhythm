using UnityEngine;
using UnityEngine.UI;

public class DamageVignetteUI : MonoBehaviour
{
    private Image flashImage;
    private float currentFlashAlpha = 0f;
    private int currentHp = 2;
    private int previousHp = 2;

    [Header("Settings")]
    public float flashDecaySpeed = 3.5f;
    public float maxFlashAlpha = 0.5f;
    public Color damageColor = new Color(1f, 0.08f, 0.08f, 1f);

    private void Awake()
    {
        SetupImage();
    }

    private void Start()
    {
        if (GameManager.instance != null)
        {
            GameManager.instance.OnHpChanged += HandleHpChanged;
        }
    }

    private void OnDestroy()
    {
        if (GameManager.instance != null)
        {
            GameManager.instance.OnHpChanged -= HandleHpChanged;
        }
    }

    private void SetupImage()
    {
        flashImage = GetComponent<Image>();
        if (flashImage == null)
        {
            GameObject overlay = new GameObject("DamageOverlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            overlay.transform.SetParent(transform, false);
            overlay.transform.SetAsFirstSibling();

            RectTransform rect = overlay.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.sizeDelta = Vector2.zero;
            rect.anchoredPosition = Vector2.zero;

            flashImage = overlay.GetComponent<Image>();
            flashImage.color = new Color(damageColor.r, damageColor.g, damageColor.b, 0f);
            flashImage.raycastTarget = false;
        }
    }

    private void HandleHpChanged(int hp)
    {
        if (hp < previousHp)
        {
            // Flash red on damage
            currentFlashAlpha = maxFlashAlpha;
        }
        currentHp = hp;
        previousHp = hp;
    }

    private void Update()
    {
        if (flashImage == null)
            return;

        // Decay damage flash
        if (currentFlashAlpha > 0f)
        {
            currentFlashAlpha = Mathf.Max(0f, currentFlashAlpha - Time.unscaledDeltaTime * flashDecaySpeed);
        }

        // Heartbeat pulse when HP == 1
        float pulseAlpha = 0f;
        if (currentHp == 1)
        {
            pulseAlpha = 0.12f + (0.08f * Mathf.Sin(Time.unscaledTime * 5.0f));
        }

        float finalAlpha = Mathf.Clamp01(currentFlashAlpha + pulseAlpha);
        flashImage.color = new Color(damageColor.r, damageColor.g, damageColor.b, finalAlpha);
    }
}
