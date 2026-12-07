using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class HpPanel : MonoBehaviour
{
    private List<Image> images;
    private TextMeshProUGUI text;
    private TextMeshProUGUI labelText;

    private void Start()
    {
        images = new List<Image>();
        text = transform.GetChild(0).GetComponent<TextMeshProUGUI>();
        foreach (TextMeshProUGUI candidate in FindObjectsByType<TextMeshProUGUI>(FindObjectsSortMode.None))
            if (candidate.text == "HP") labelText = candidate;
        RefreshLabel();
        LocalizationManager.LanguageChanged += RefreshLabel;

        Transform lowerRoot = transform.GetChild(1);
        for (int i = 0; i < lowerRoot.childCount; i++)
        {
            images.Add(lowerRoot.GetChild(i).GetComponent<Image>());
        }

        GameManager.instance.OnHpChanged += OnHpChanged;
    }

    private void RefreshLabel() { if (labelText != null) labelText.text = LocalizationManager.Get("health.label"); }
    private void OnDestroy() { LocalizationManager.LanguageChanged -= RefreshLabel; }

    private void OnHpChanged(int hp)
    {
        text.text = LocalizationManager.Get("health.count", hp);
        Color c = images[0].color;
        for (int i = 0; i < images.Count; i++)
        {
            images[i].color = new Color(c.r, c.g, c.b, 0);
        }

        if (hp == 2)
        {
            images[0].color = new Color(c.r, c.g, c.b, 1);
            images[1].color = new Color(c.r, c.g, c.b, 1);
        }
        else if (hp == 1)
        {
            images[1].color = new Color(c.r, c.g, c.b, 1);
        }
        else
        {
            for (int i = 0; i < images.Count; i++)
            {
                images[i].color = new Color(c.r, c.g, c.b, 0);
            }
        }
    }
}
