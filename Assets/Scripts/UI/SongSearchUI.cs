using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SongSearchUI : MonoBehaviour
{
    private TMP_InputField searchInput;
    private Transform musicButtonContainer;
    private Button clearButton;
    private TextMeshProUGUI placeholderText;
    private List<Transform> cachedPanels = new List<Transform>();

    private void Start()
    {
        musicButtonContainer = GameObject.Find("musicButtonContainer")?.transform;
        SetupSearchBar();
        LocalizationManager.LanguageChanged += RefreshPlaceholder;
    }

    private void OnDestroy() { LocalizationManager.LanguageChanged -= RefreshPlaceholder; }
    private void RefreshPlaceholder() { if (placeholderText != null) placeholderText.text = LocalizationManager.Get("search.placeholder"); }

    private void SetupSearchBar()
    {
        // Container for Search Bar
        GameObject searchBarGO = new GameObject("SongSearchBar", typeof(RectTransform), typeof(Image));
        searchBarGO.transform.SetParent(transform, false);

        RectTransform rt = searchBarGO.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.88f);
        rt.anchorMax = new Vector2(0.5f, 0.88f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(480f, 50f);
        rt.anchoredPosition = new Vector2(0, 0);

        Image bg = searchBarGO.GetComponent<Image>();
        bg.color = new Color(0.1f, 0.12f, 0.2f, 0.95f);

        // Input Field
        GameObject inputGO = new GameObject("InputField", typeof(RectTransform), typeof(TMP_InputField));
        inputGO.transform.SetParent(searchBarGO.transform, false);
        RectTransform inputRT = inputGO.GetComponent<RectTransform>();
        inputRT.anchorMin = new Vector2(0, 0);
        inputRT.anchorMax = new Vector2(0.85f, 1);
        inputRT.sizeDelta = Vector2.zero;
        inputRT.anchoredPosition = new Vector2(10, 0);

        // Text Component
        GameObject textGO = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        textGO.transform.SetParent(inputGO.transform, false);
        RectTransform textRT = textGO.GetComponent<RectTransform>();
        textRT.sizeDelta = Vector2.zero;
        textRT.anchorMin = Vector2.zero;
        textRT.anchorMax = Vector2.one;

        TextMeshProUGUI tmpText = textGO.GetComponent<TextMeshProUGUI>();
        tmpText.fontSize = 20f;
        tmpText.color = Color.white;
        tmpText.alignment = TextAlignmentOptions.MidlineLeft;

        // Placeholder
        GameObject placeholderGO = new GameObject("Placeholder", typeof(RectTransform), typeof(TextMeshProUGUI));
        placeholderGO.transform.SetParent(inputGO.transform, false);
        RectTransform phRT = placeholderGO.GetComponent<RectTransform>();
        phRT.sizeDelta = Vector2.zero;
        phRT.anchorMin = Vector2.zero;
        phRT.anchorMax = Vector2.one;

        placeholderText = placeholderGO.GetComponent<TextMeshProUGUI>();
        placeholderText.text = LocalizationManager.Get("search.placeholder");
        placeholderText.fontSize = 20f;
        placeholderText.fontStyle = FontStyles.Italic;
        placeholderText.color = new Color(0.6f, 0.65f, 0.75f, 0.7f);
        placeholderText.alignment = TextAlignmentOptions.MidlineLeft;

        searchInput = inputGO.GetComponent<TMP_InputField>();
        searchInput.textComponent = tmpText;
        searchInput.placeholder = placeholderText;
        searchInput.onValueChanged.AddListener(OnSearchChanged);

        // Clear Button (X)
        GameObject clearGO = new GameObject("ClearButton", typeof(RectTransform), typeof(Image), typeof(Button));
        clearGO.transform.SetParent(searchBarGO.transform, false);
        RectTransform clearRT = clearGO.GetComponent<RectTransform>();
        clearRT.anchorMin = new Vector2(0.88f, 0.15f);
        clearRT.anchorMax = new Vector2(0.98f, 0.85f);
        clearRT.sizeDelta = Vector2.zero;

        clearGO.GetComponent<Image>().color = new Color(0.3f, 0.35f, 0.45f, 1f);
        clearButton = clearGO.GetComponent<Button>();
        clearButton.onClick.AddListener(() =>
        {
            searchInput.text = "";
            OnSearchChanged("");
        });

        GameObject xTextGO = new GameObject("XText", typeof(RectTransform), typeof(TextMeshProUGUI));
        xTextGO.transform.SetParent(clearGO.transform, false);
        TextMeshProUGUI xTMP = xTextGO.GetComponent<TextMeshProUGUI>();
        xTMP.text = "X";
        xTMP.fontSize = 20f;
        xTMP.fontStyle = FontStyles.Bold;
        xTMP.alignment = TextAlignmentOptions.Center;
        xTMP.color = Color.white;
        xTextGO.GetComponent<RectTransform>().sizeDelta = Vector2.zero;
        xTextGO.GetComponent<RectTransform>().anchorMin = Vector2.zero;
        xTextGO.GetComponent<RectTransform>().anchorMax = Vector2.one;
    }

    private void CachePanelsIfNeeded()
    {
        if (cachedPanels.Count == 0 && musicButtonContainer != null)
        {
            foreach (Transform child in musicButtonContainer)
            {
                cachedPanels.Add(child);
            }
        }
    }

    private void OnSearchChanged(string query)
    {
        CachePanelsIfNeeded();
        string cleanQuery = query.Trim().ToLowerInvariant();

        for (int i = 0; i < cachedPanels.Count; i++)
        {
            Transform panel = cachedPanels[i];
            if (string.IsNullOrEmpty(cleanQuery))
            {
                panel.gameObject.SetActive(true);
            }
            else
            {
                // Check song name and singer name text components
                string songName = panel.Find("panel/musicNamePanel/text")?.GetComponent<TextMeshProUGUI>()?.text ?? "";
                string singerName = panel.Find("panel/singerNamePanel/text")?.GetComponent<TextMeshProUGUI>()?.text ?? "";

                bool match = songName.ToLowerInvariant().Contains(cleanQuery) ||
                             singerName.ToLowerInvariant().Contains(cleanQuery);
                panel.gameObject.SetActive(match);
            }
        }
    }
}
