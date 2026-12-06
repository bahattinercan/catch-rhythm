using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class Menu : MonoBehaviour, IDataPersistence
{
    public static Menu instance;

    public event Action<int> OnCristalChanged;

    [SerializeField] private MusicListSO musicListSO;
    private IntSO cristals;
    private IntSO stars;

    private Sprite closedLock, openedLock;

    private Transform musicButtonContainer;
    private GameObject musicButtonPrefab;
    private TextMeshProUGUI cristalText;
    private TextMeshProUGUI starText;
    private Color filledStarColor;

    public Button selectedButton;

    private void Awake()
    {
        instance = this;
        musicListSO = Resources.Load<MusicListSO>(typeof(MusicListSO).Name);
        musicButtonPrefab = Resources.Load<PrefabSO>("MusicButton_" + typeof(PrefabSO).Name).prefab;
        musicButtonContainer = GameObject.Find("musicButtonContainer").transform;
        filledStarColor = Resources.Load<ColorSO>("FilledStar_" + typeof(ColorSO).Name).color;
        cristals = Resources.Load<IntSO>("PlayerCristals_" + typeof(IntSO).Name);
        stars = Resources.Load<IntSO>("PlayerStars_" + typeof(IntSO).Name);
        closedLock= Resources.Load<Sprite>("ClosedLock_"+typeof(Sprite).Name);
        openedLock = Resources.Load<Sprite>("OpenedLock_" + typeof(Sprite).Name);

        if (SoundFeedback.Instance == null)
        {
            GameObject soundFeedbackGO = new GameObject("SoundFeedback");
            soundFeedbackGO.AddComponent<SoundFeedback>();
        }
    }

    // Start is called before the first frame update
    private void Start()
    {
        cristalText = GameObject.Find("cristalHolder/text").GetComponent<TextMeshProUGUI>();
        starText = GameObject.Find("starHolder/text").GetComponent<TextMeshProUGUI>();
        GameObject.Find("randomMusicButton").GetComponent<Button>().onClick.AddListener(RandomPlayButton);

        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas != null)
        {
            if (canvas.GetComponentInChildren<SettingsModalUI>() == null)
                canvas.gameObject.AddComponent<SettingsModalUI>();

            if (canvas.GetComponentInChildren<PurchaseConfirmationUI>() == null)
                canvas.gameObject.AddComponent<PurchaseConfirmationUI>();

            if (canvas.GetComponentInChildren<SongSearchUI>() == null)
                canvas.gameObject.AddComponent<SongSearchUI>();

            CreateSettingsButton(canvas.transform);
        }
    }

    private void CreateSettingsButton(Transform canvasTransform)
    {
        GameObject btnGO = new GameObject("SettingsButton", typeof(RectTransform), typeof(Image), typeof(Button));
        btnGO.transform.SetParent(canvasTransform, false);

        RectTransform rt = btnGO.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.92f, 0.95f);
        rt.anchorMax = new Vector2(0.92f, 0.95f);
        rt.sizeDelta = new Vector2(50, 50);

        btnGO.GetComponent<Image>().color = new Color(0.2f, 0.25f, 0.35f, 0.9f);
        btnGO.GetComponent<Button>().onClick.AddListener(() =>
        {
            SettingsModalUI.Instance?.Open();
        });

        GameObject iconGO = new GameObject("Icon", typeof(RectTransform), typeof(TextMeshProUGUI));
        iconGO.transform.SetParent(btnGO.transform, false);
        TextMeshProUGUI tmp = iconGO.GetComponent<TextMeshProUGUI>();
        tmp.text = "*";
        tmp.fontSize = 32f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        iconGO.GetComponent<RectTransform>().sizeDelta = Vector2.zero;
        iconGO.GetComponent<RectTransform>().anchorMin = Vector2.zero;
        iconGO.GetComponent<RectTransform>().anchorMax = Vector2.one;
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (SettingsModalUI.Instance != null && SettingsModalUI.Instance.isActiveAndEnabled)
            {
                SettingsModalUI.Instance.Close();
            }
            else if (PurchaseConfirmationUI.Instance != null && PurchaseConfirmationUI.Instance.isActiveAndEnabled)
            {
                PurchaseConfirmationUI.Instance.Close();
            }
            else
            {
                Application.Quit();
            }
        }
    }

    public void SetMusicPanel(MusicSO music, Transform musicPanel)
    {
        musicPanel.name = "musicPanel-" + music.id;
        musicPanel.SetParent(musicButtonContainer);
        musicPanel.localScale = Vector3.one;
        musicPanel.Find("image").GetComponent<Image>().sprite = music.image;

        string trackName = music.clip.name;
        string artistName = "Catch Rhythm";

        string[] musicStringList = music.clip.name.Split('-');
        if (musicStringList.Length >= 3)
        {
            trackName = musicStringList[1].Trim();
            artistName = musicStringList[2].Trim();
        }
        else if (musicStringList.Length == 2)
        {
            trackName = musicStringList[0].Trim();
            artistName = musicStringList[1].Trim();
        }

        musicPanel.Find("panel/musicNamePanel/text").GetComponent<TextMeshProUGUI>().text = trackName;
        musicPanel.Find("panel/singerNamePanel/text").GetComponent<TextMeshProUGUI>().text = artistName;
        
        TimeSpan time = TimeSpan.FromSeconds(music.clip.length);
        musicPanel.Find("panel/musicTimePanel/text").GetComponent<TextMeshProUGUI>().text = time.ToString(@"m\:ss");

        // stars
        List<Image> starImages = new List<Image>();
        foreach (Transform child in musicPanel.Find("panel/starImages"))
        {
            if (child.name == "star")
                starImages.Add(child.GetComponent<Image>());
        }
        for (int j = 0; j < music.star; j++)
        {
            starImages[j].color = filledStarColor;
        }

        int price = (int)music.clip.length * 4;

        Transform cristalButtonT = musicPanel.Find("panel/buttonsPanel/cristalButton");
        cristalButtonT.name = "cristalButton-" + music.id;
        cristalButtonT.GetComponent<MusicCristalButtonUI>().SetCristalCost(price);
        cristalButtonT.GetComponent<MenuMusicButtonUI>().SetCristalCost(price);
        cristalButtonT.Find("text").GetComponent<TextMeshProUGUI>().text = price.ToString();

        musicPanel.Find("panel/buttonsPanel/reklamButton").name = "reklamButton-" + music.id;
        musicPanel.Find("panel/buttonsPanel/playButton").name = "playButton-" + music.id;

        // panel buttons
        MusicPanelButtons(music, musicPanel,price);
    }

    public void MusicPanelButtons(MusicSO music, Transform musicPanel,int price)
    {
        Button cristalButton = musicPanel.Find("panel/buttonsPanel").GetChild(0).GetComponent<Button>();
        Button reklamButton = musicPanel.Find("panel/buttonsPanel").GetChild(1).GetComponent<Button>();
        Button playButton = musicPanel.Find("panel/buttonsPanel").GetChild(2).GetComponent<Button>();

        Image lockImage = musicPanel.Find("panel/detailPanel/lockImage").GetComponent<Image>();               

        // if music bought, play button will be visible
        if (music.canPlay)
        {
            cristalButton.gameObject.SetActive(false);
            reklamButton.gameObject.SetActive(false);
            playButton.gameObject.SetActive(true);
            lockImage.sprite = openedLock;
        }
        // else cristal and ad(reklam) button will be visible
        else
        {
            cristalButton.gameObject.SetActive(true);
            if (cristals.value >= price)
            {
                cristalButton.interactable = true;
            }
            else
            {
                cristalButton.interactable = false;
            }
            reklamButton.gameObject.SetActive(true);
            playButton.gameObject.SetActive(false);
            lockImage.sprite = closedLock;
        }
    }

    public void CristalButton(int id, int cristalCost, Transform musicPanel)
    {
        string songTitle = musicPanel.Find("panel/musicNamePanel/text")?.GetComponent<TextMeshProUGUI>()?.text ?? "Song";
        if (PurchaseConfirmationUI.Instance != null)
        {
            PurchaseConfirmationUI.Instance.PromptPurchase(id, songTitle, cristalCost, cristals.value, () =>
            {
                cristals.value -= cristalCost;
                cristalText.text = cristals.value.ToString();
                OnCristalChanged?.Invoke(cristals.value);
                musicListSO.musics[id].canPlay = true;
                MusicPanelButtons(musicListSO.musics[id], musicPanel, cristalCost);
                DataPersistenceManager.instance.SaveGame();
                SoundFeedback.Instance?.PlayVictory();
            });
        }
        else
        {
            cristals.value -= cristalCost;
            cristalText.text = cristals.value.ToString();
            OnCristalChanged?.Invoke(cristals.value);
            musicListSO.musics[id].canPlay = true;
            MusicPanelButtons(musicListSO.musics[id], musicPanel, cristalCost);
        }
    }

    public void ReklamButton(int id)
    {
        musicListSO.musics[id].canPlay = true;
        Transform musicPanel = musicButtonContainer.Find("musicPanel-" + id);
        if (musicPanel != null)
        {
            int price = (int)musicListSO.musics[id].clip.length * 4;
            MusicPanelButtons(musicListSO.musics[id], musicPanel, price);
        }
        DataPersistenceManager.instance.SaveGame();
        SoundFeedback.Instance?.PlayVictory();
    }

    public void PlayButton(int id)
    {
        PlayerPrefs.SetInt(Prefs.selectedMusicIndex, id);
        SceneManager.LoadScene(SceneList.gameplay);
        DataPersistenceManager.instance.SaveGame();
    }

    public void RandomPlayButton()
    {
        // satın alınmış şarkılar içinden random şarkı seç ver selected music indexe ekle
        MusicListSO musicListSO = Resources.Load<MusicListSO>(typeof(MusicListSO).Name);
        List<MusicSO> boughtMusics = new List<MusicSO>();
        foreach (MusicSO music in musicListSO.musics)
        {
            if (music.canPlay == true)
            {
                // this music bought
                boughtMusics.Add(music);
            }
        }
        if (boughtMusics.Count == 1)
        {
            PlayerPrefs.SetInt(Prefs.selectedMusicIndex, boughtMusics[0].id);
            DataPersistenceManager.instance.SaveGame();
            SceneManager.LoadScene(SceneList.gameplay);
        }
        else if (boughtMusics.Count > 1)
        {
            PlayerPrefs.SetInt(Prefs.selectedMusicIndex, boughtMusics[UnityEngine.Random.Range(0, boughtMusics.Count)].id);
            DataPersistenceManager.instance.SaveGame();
            SceneManager.LoadScene(SceneList.gameplay);
        }
    }

    #region IDataPersistance

    public void LoadData(GameData data)
    {
        // load music datas
        MusicListSO musicListSO = Resources.Load<MusicListSO>(typeof(MusicListSO).Name);
        for (int i = 0; i < data.musics.Count; i++)
        {
            musicListSO.musics[i].SetMusic(data.musics[i]);
        }

        // cristal and star texts
        cristals.value = data.cristal;
        stars.value = data.stars;
        cristalText.text = cristals.value.ToString();
        starText.text = stars.value.ToString();

        // create music panel
        for (int i = 0; i < musicListSO.musics.Count; i++)
        {
            MusicSO music = musicListSO.musics[i];
            Transform musicPanel = Instantiate(musicButtonPrefab).transform;
            SetMusicPanel(music, musicPanel);
        }
    }

    public void SaveData(GameData data)
    {
        MusicListSO musicListSO = Resources.Load<MusicListSO>(typeof(MusicListSO).Name);
        if (data.musics.Count == 0)
        {
            for (int i = 0; i < musicListSO.musics.Count; i++)
            {
                SerializableMusic music = musicListSO.musics[i].GetSerializable();
                if (!data.musics.Contains(music))
                {
                    data.musics.Add(music);
                }
            }
        }
        else
        {
            for (int i = 0; i < musicListSO.musics.Count; i++)
            {
                data.musics[i] = musicListSO.musics[i].GetSerializable();
            }
        }
        data.cristal = cristals.value;
        data.stars = stars.value;
        cristalText.text = cristals.value.ToString();
        starText.text = stars.value.ToString();
    }

    #endregion IDataPersistance
}