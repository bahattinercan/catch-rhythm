using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour, IDataPersistence
{
    #region Variables

    public static GameManager instance;

    public event EventHandler OnGamePaused;

    public event EventHandler OnGameResumed;

    public event Action<int> OnGameFinished;

    public event Action<int> OnScoreChanged;

    public event Action<int> OnHpChanged;

    public event Action<int> OnKeyChanged;

    public event Action<int, int> OnComboChanged;

    // scriptable objects
    private MeshListSO playerMeshList;

    private PrefabSO colorChangePrefabSO;
    public MusicSO musicSO;
    private MaterialsSO materials;
    private PrefabListSO obsPrefabList;
    private AudioClipSO collectSound;

    // references
    public Transform player, playerMovement;

    private AudioSource audioSource;
    private BackgroundColorChanger backgroundColorChanger;
    private SpawnerWithAudio spawnerWithAudio;
    private ParticleSystem collectParticle;
    private OnboardingOverlayUI onboardingOverlay;
    private DataPersistenceManager dataPersistenceManager;

    // variables
    private int score;
    private int combo = 0;
    private int maxCombo = 0;
    private int comboMultiplier = 1;

    private int maxGoal = 1000; // maxGoal * .4 -> 1 star | .6 -> 2 star | 1 -> 3 star
    private int[] goals = new int[3];
    private int key;
    private int heath = 2;
    private float obsSpawnY = -3.5f;
    private float bgCubeScaleMultiplier = 3;
    public float spawnDistance = 92.85f;

    // game setting variables
    private float changeColorTime = 15f;

    public float obsRotationAngle = 40;
    public float spawnDelay;
    public float theLowestSpawnDelay;
    public float changeSpawnDelayValue;
    public float changeSpawnDelayTime = 30f;
    public int obsValue;
    public int cristalValue = 50;
    private int scoreToCristalDivider = 10;
    private int startStarNumber;
    private bool runFinalized;
    private bool runRewardApplied;

    // enums
    public EGameState eGameState;

    public EColor spawnColorType, antiColorType;
    private EShape spawnShapeType;

    public float ObsSpawnY { get => obsSpawnY; private set => obsSpawnY = value; }
    public float BgCubeScaleMultiplier { get => bgCubeScaleMultiplier; private set => bgCubeScaleMultiplier = value; }

    #endregion Variables

    #region Base Fuctions

    private void Awake()
    {
        instance = this;
        Application.targetFrameRate = 60;
        obsPrefabList = Resources.Load<PrefabListSO>("Obstacle_" + typeof(PrefabListSO).Name);
        colorChangePrefabSO = Resources.Load<PrefabSO>("ColorChange_" + typeof(PrefabSO).Name);
        materials = Resources.Load<MaterialsSO>(typeof(MaterialsSO).Name);
        collectSound = Resources.Load<AudioClipSO>("Collect_" + typeof(AudioClipSO).Name);
        playerMeshList = Resources.Load<MeshListSO>("Player_" + typeof(MeshListSO).Name);
        AwakeGameplaySettingsSetup();
        AwakeMusicSetup();
        CalculateGoals();
        CalculateEndCristalValue();
    }

    // Start is called before the first frame update
    private void Start()
    {
        player = GameObject.FindGameObjectWithTag(Tags.player).transform;
        playerMovement = player.parent;
        eGameState = EGameState.play;
        backgroundColorChanger = GameObject.Find("backgroundMusicVirtualization").GetComponent<BackgroundColorChanger>();
        spawnerWithAudio = GameObject.FindGameObjectWithTag(Tags.audioSpawner).GetComponent<SpawnerWithAudio>();
        collectParticle = playerMovement.Find("collectParticle").GetComponent<ParticleSystem>();
        audioSource = GetComponent<AudioSource>();

        spawnColorType = GetRandomColorType();
        spawnShapeType = GetRandomShapeType();
        ChangeGameTheme(spawnColorType, spawnShapeType);

        if (SoundFeedback.Instance == null)
        {
            GameObject soundFeedbackGO = new GameObject("SoundFeedback");
            soundFeedbackGO.AddComponent<SoundFeedback>();
        }

        if (ObjectPooler.Instance == null)
        {
            GameObject poolerGO = new GameObject("ObjectPooler");
            poolerGO.AddComponent<ObjectPooler>();
        }

        if (HapticFeedback.Instance == null)
        {
            GameObject hapticGO = new GameObject("HapticFeedback");
            hapticGO.AddComponent<HapticFeedback>();
        }

        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas != null)
        {
            if (canvas.GetComponentInChildren<DamageVignetteUI>() == null)
            {
                canvas.gameObject.AddComponent<DamageVignetteUI>();
            }
            if (canvas.GetComponentInChildren<ComboTextUI>() == null)
            {
                canvas.gameObject.AddComponent<ComboTextUI>();
            }
            onboardingOverlay = canvas.GetComponentInChildren<OnboardingOverlayUI>();
            if (onboardingOverlay == null)
                onboardingOverlay = canvas.gameObject.AddComponent<OnboardingOverlayUI>();
            dataPersistenceManager = DataPersistenceManager.instance;
            if (dataPersistenceManager != null)
            {
                if (dataPersistenceManager.IsLoaded)
                    ShowOnboardingForLoadedProfile();
                else
                    dataPersistenceManager.GameDataLoaded += ShowOnboardingForLoadedProfile;
            }
        }

        score = 0;
        OnHpChanged?.Invoke(heath);
        OnScoreChanged?.Invoke(score);


        InvokeRepeating("DecreaseTheSpawnDelay", changeSpawnDelayTime, changeSpawnDelayTime);
        InvokeRepeating("CheckAndSpawnChangeColor", 0, changeColorTime);
    }

    private void OnDestroy()
    {
        if (dataPersistenceManager != null)
            dataPersistenceManager.GameDataLoaded -= ShowOnboardingForLoadedProfile;
    }

    private void ShowOnboardingForLoadedProfile()
    {
        if (dataPersistenceManager != null)
            dataPersistenceManager.GameDataLoaded -= ShowOnboardingForLoadedProfile;
        onboardingOverlay?.ShowIfNeeded(dataPersistenceManager != null
            && dataPersistenceManager.gameData != null
            && !dataPersistenceManager.gameData.hasCompletedTutorial);
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (onboardingOverlay != null && onboardingOverlay.IsVisible)
            {
                onboardingOverlay.Skip();
                return;
            }
            if (SettingsModalUI.Instance != null && SettingsModalUI.Instance.isActiveAndEnabled)
            {
                SettingsModalUI.Instance.Close();
            }
            else if (eGameState == EGameState.play)
            {
                PauseGame();
            }
            else if (eGameState == EGameState.pause)
            {
                ResumeGame();
            }
        }
    }

    private void AwakeGameplaySettingsSetup()
    {
        GameplaySettingsSO settings = Resources.Load<GameplaySettingsSO>("Normal_" + typeof(GameplaySettingsSO).Name);

        changeColorTime = settings.changeColorTime;
        obsRotationAngle = settings.obsRotationAngle;
        spawnDelay = settings.spawnDelay;
        theLowestSpawnDelay = settings.theLowestSpawnDelay;
        changeSpawnDelayTime = settings.changeSpawnDelayTime;
        changeSpawnDelayValue = settings.changeSpawnDelayValue;
        obsValue = settings.obsValue;
        cristalValue = settings.cristalValue;
        scoreToCristalDivider = settings.scoreToCristalDivider;
    }

    private void AwakeMusicSetup()
    {
        MusicListSO musicListSO = Resources.Load<MusicListSO>(typeof(MusicListSO).Name);
        if (musicListSO == null)
            throw new InvalidOperationException("MusicListSO catalog asset was not found in Resources.");

        if (!PlayerPrefs.HasKey(Prefs.selectedMusicIndex))
            PlayerPrefs.SetInt(Prefs.selectedMusicIndex, 0);

        int storedIndex = PlayerPrefs.GetInt(Prefs.selectedMusicIndex);
        bool usedFallback;
        int validatedIndex = musicListSO.ValidateIndex(storedIndex, out usedFallback);
        if (usedFallback)
        {
            Debug.LogWarning("Invalid selectedMusicIndex " + storedIndex + "; using the first MusicListSO catalog entry.");
            PlayerPrefs.SetInt(Prefs.selectedMusicIndex, validatedIndex);
        }
        musicListSO.SetClip(validatedIndex);

        musicSO = musicListSO.GetClip();
        startStarNumber = musicSO.star;
    }

    #endregion Base Fuctions

    #region Other Functions

    public int GetMaxGoal()
    {
        return maxGoal;
    }

    private void CalculateEndCristalValue()
    {
        float musicTime = musicSO.clip.length;
        cristalValue = (int)(musicTime * .375f);
    }

    public int GetCristalValue()
    {         
        return score / scoreToCristalDivider;
    }

    private void CalculateGoals()
    {
        float musicTime=musicSO.clip.length;
        maxGoal=(int)(musicTime*15f);
        goals[0] = (maxGoal * 4) / 10;
        goals[1] = (maxGoal * 6) / 10;
        goals[2] = maxGoal;
    }

    public int GetScoreStar()
    {
        int star = 0;
        for (int i = 0; i < goals.Length; i++)
        {
            if (score > goals[i])
                star = i + 1;
        }
        return star;
    }

    public void AddScore(int value, bool playParticle = true, bool playSound = false)
    {
        if (value > 0)
        {
            combo++;
            if (combo > maxCombo)
                maxCombo = combo;

            if (combo >= 50) comboMultiplier = 4;
            else if (combo >= 25) comboMultiplier = 3;
            else if (combo >= 10) comboMultiplier = 2;
            else comboMultiplier = 1;

            score += value * comboMultiplier;
            OnComboChanged?.Invoke(combo, comboMultiplier);
        }
        else
        {
            score += value;
            if (value < 0)
            {
                combo = 0;
                comboMultiplier = 1;
                OnComboChanged?.Invoke(combo, comboMultiplier);
            }
        }

        UpdateScore();
        if (playParticle)
            PlayCollectParticle();
        if (playSound)
            PlayCollectSound();
    }

    public void UpdateScore()
    {
        OnScoreChanged?.Invoke(score);
    }

    public void UpdateKey()
    {
        OnKeyChanged?.Invoke(key);
    }

    public void PlayCollectParticle()
    {
        collectParticle.Play();
    }

    public void PlayCollectSound()
    {
        if (SoundFeedback.Instance != null && collectSound != null)
        {
            SoundFeedback.Instance.PlayCollect(collectSound.clip);
        }
        else if (collectSound != null)
        {
            audioSource.PlayOneShot(collectSound.clip);
        }
    }

    private void DecreaseTheSpawnDelay()
    {
        spawnDelay -= changeSpawnDelayValue;
        if (spawnDelay < theLowestSpawnDelay)
            spawnDelay = theLowestSpawnDelay;
    }

    #endregion Other Functions

    #region Color & Shape Functions

    public EColor GetRandomColorType()
    {
        return (EColor)UnityEngine.Random.Range(0, 4);
    }

    public EShape GetRandomShapeType()
    {
        return (EShape)UnityEngine.Random.Range(0, 4);
    }

    private void CheckAndSpawnChangeColor()
    {
        // get random spawnColorType
        EColor randomColorType = spawnColorType;
        do
        {
            randomColorType = GetRandomColorType();
        } while (spawnColorType == randomColorType);
        spawnColorType = randomColorType;

        // get random shapeType
        EShape randomShapeType = spawnShapeType;
        do
        {
            randomShapeType = GetRandomShapeType();
        } while (spawnShapeType == randomShapeType);
        spawnShapeType = randomShapeType;

        // spawn color changer
        GameObject colorchangerGO = Instantiate(colorChangePrefabSO.prefab,
            new Vector3(0, ObsSpawnY, playerMovement.position.z + spawnDistance),
            Quaternion.identity);

        Color color = materials.GetMaterial(spawnColorType).color;
        ChangeColorObs changeColorObs = colorchangerGO.transform.GetChild(0).GetChild(0).GetComponent<ChangeColorObs>();
        changeColorObs.GetComponent<MeshRenderer>().materials[1].color = color;
        changeColorObs.eColor = spawnColorType;
        changeColorObs.eShape = spawnShapeType;

        ChangeGameTheme();
    }

    public void ChangePlayerTheme()
    {
        ChangePlayerTheme(spawnColorType, spawnShapeType);
    }

    public void ChangePlayerTheme(EColor colorType, EShape shapeType)
    {
        Transform playerMesh = playerMovement.Find("mesh");

        // color
        Color newColor = materials.GetMaterial(colorType).color;
        player.GetComponent<PlayerColor>().color = colorType;
        playerMesh.GetComponent<MeshRenderer>().materials[0].color = newColor;
        
        var backParticleMain = playerMesh.Find("backParticle").GetComponent<ParticleSystem>().main;
        backParticleMain.startColor = newColor;
        var collectMain = collectParticle.main;
        collectMain.startColor = newColor;

        //backgroundColorChanger.ChangeColor(newColor);

        // shape
        playerMesh.GetComponent<MeshFilter>().mesh = playerMeshList.list[(int)shapeType];
        var backParticleRenderer = playerMesh.Find("backParticle").GetComponent<ParticleSystemRenderer>();
        backParticleRenderer.mesh = playerMeshList.list[(int)shapeType];
        backgroundColorChanger.ChangeMesh(shapeType);
    }

    public void ChangeGameTheme()
    {
        ChangeGameTheme(spawnColorType, spawnShapeType);
    }

    public void ChangeGameTheme(EColor colorType, EShape shapeType)
    {
        // color
        antiColorType = colorType;
        do
        {
            antiColorType = GetRandomColorType();
        } while (spawnColorType == antiColorType);

        // spawnlanacak küplerin rengini değiştir
        spawnerWithAudio.goodMat = materials.GetMaterial(spawnColorType);
        spawnerWithAudio.badMat = materials.GetMaterial(antiColorType);

        // shape
        spawnerWithAudio.obsPrefab = obsPrefabList.list[(int)shapeType].prefab;
    }

    #endregion Color & Shape Functions

    #region Game Functions

    public void SaveScore()
    {
        if (musicSO.score < score)
        {
            musicSO.score = score;
            musicSO.star = GetScoreStar();
        }
    }

    private void FinalizeRun()
    {
        if (runFinalized)
            return;
        SaveScore();
        DataPersistenceManager manager = DataPersistenceManager.instance;
        if (manager == null || manager.gameData == null)
        {
            runFinalized = true;
            return;
        }
        if (!runRewardApplied)
        {
            // Run rewards are deterministic: grant the existing score-to-crystal conversion once when the run ends.
            runRewardApplied = manager.TryGrantRunReward(GetCristalValue(), Mathf.Max(0, musicSO.star - startStarNumber));
        }
        runFinalized = runRewardApplied;
    }

    public void PauseGame()
    {
        eGameState = EGameState.pause;
        Time.timeScale = 0;
        OnGamePaused?.Invoke(this, EventArgs.Empty);
    }

    public void ResumeGame()
    {
        eGameState = EGameState.play;
        Time.timeScale = 1;
        OnGameResumed?.Invoke(this, EventArgs.Empty);
    }

    public void RandomStartGame()
    {
        Time.timeScale = 1;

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

    public void ExitGame()
    {
        Time.timeScale = 1;
        eGameState = EGameState.gameover;
        FinalizeRun();
        SceneManager.LoadScene(SceneList.menu);
    }

    public void Restart()
    {
        FinalizeRun();
        Time.timeScale = 1;
        PlayerPrefs.SetInt(Prefs.selectedMusicIndex, musicSO.id);
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public int GetMaxCombo()
    {
        return maxCombo;
    }

    public void Fail()
    {
        --heath;
        combo = 0;
        comboMultiplier = 1;
        OnComboChanged?.Invoke(combo, comboMultiplier);
        OnHpChanged?.Invoke(heath);
        if (SoundFeedback.Instance != null)
        {
            SoundFeedback.Instance.PlayDamage();
        }
        if (CameraShake.Instance != null)
        {
            CameraShake.Instance.InduceStress(0.85f);
        }
        if (heath < 0)
        {
            heath = 0;
            OnHpChanged?.Invoke(heath);
            GameOver();
        }
    }

    public void GameOver()
    {
        PauseGame();
        eGameState = EGameState.gameover;
        FinalizeRun();
        if (SoundFeedback.Instance != null)
        {
            SoundFeedback.Instance.PlayGameOver();
        }
        OnGameFinished?.Invoke(score);
    }

    public void Win()
    {
        PauseGame();
        eGameState = EGameState.win;
        FinalizeRun();
        if (SoundFeedback.Instance != null)
        {
            SoundFeedback.Instance.PlayVictory();
        }
        OnGameFinished?.Invoke(score);
    }

    public void LoadData(GameData data)
    {
        MusicListSO musicListSO = Resources.Load<MusicListSO>(typeof(MusicListSO).Name);
        for (int i = 0; i < data.musicProgress.Count; i++)
        {
            SerializableMusic saved = data.musicProgress[i];
            MusicSO target = musicListSO.musics.Find(music => music.GetStableSongId() == saved.songId);
            if (target != null)
                target.SetMusic(saved);
        }
    }

    public void SaveData(GameData data)
    {
        MusicListSO musicListSO = Resources.Load<MusicListSO>(typeof(MusicListSO).Name);
        data.musicProgress = musicListSO.GetSerializableMusics();
        data.musics = new List<SerializableMusic>(data.musicProgress);
    }

    #endregion Game Functions
}
