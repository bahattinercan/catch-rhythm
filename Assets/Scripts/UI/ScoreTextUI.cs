using TMPro;
using UnityEngine;

public class ScoreTextUI : MonoBehaviour
{
    private TextMeshProUGUI text;
    private Vector3 baseScale = Vector3.one;
    private float punchScale = 1.35f;
    private float returnSpeed = 8f;

    private void Start()
    {
        text = GetComponent<TextMeshProUGUI>();
        baseScale = transform.localScale;
        if (GameManager.instance != null)
        {
            GameManager.instance.OnScoreChanged += OnScoreChanged;
        }
    }

    private void OnDestroy()
    {
        if (GameManager.instance != null)
        {
            GameManager.instance.OnScoreChanged -= OnScoreChanged;
        }
    }

    private void OnScoreChanged(int val)
    {
        text.text = val.ToString();
        transform.localScale = baseScale * punchScale;
    }

    private void Update()
    {
        if (transform.localScale != baseScale)
        {
            transform.localScale = Vector3.Lerp(transform.localScale, baseScale, Time.unscaledDeltaTime * returnSpeed);
        }
    }
}

