using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class DataPersistenceManager : MonoBehaviour
{
    [Header("File Storage Config")]
    [SerializeField] private string fileName;

    [SerializeField] private bool useEncryption;

    public GameData gameData;
    public List<IDataPersistence> dataPersistenceObjects;
    private FileDataHandler dataHandler;

    public event System.Action GameDataLoaded;
    public bool IsLoaded { get; private set; }

    public bool HasUnreadableSave { get; private set; }
    public string UnreadableSaveBackupPath { get; private set; }

    public static DataPersistenceManager instance { get; private set; }

    private void Awake()
    {
        if (instance != null)
        {
            Debug.LogError("Found more than one Data Persistence Manager in the scene.");
        }
        instance = this;
    }

    private void Start()
    {
        this.dataHandler = new FileDataHandler(Application.persistentDataPath, fileName, useEncryption);
        this.dataPersistenceObjects = FindAllDataPersistenceObjects();
        LoadGame();
    }

    public void NewGame()
    {
        this.gameData = new GameData();
    }

    public void LoadGame()
    {
        // load any saved data from a file using the data handler
        this.gameData = dataHandler.Load();
        HasUnreadableSave = dataHandler.LastLoadFailed;
        UnreadableSaveBackupPath = dataHandler.BackupPath;

        // if no data can be loaded, initialize to a new game
        if (this.gameData == null)
        {
            Debug.Log(HasUnreadableSave ? "Unreadable save preserved; initializing a fresh in-memory game." : "No data was found. Initializing data to defaults.");
            NewGame();
        }

        MusicListSO catalog = Resources.Load<MusicListSO>(typeof(MusicListSO).Name);
        bool migrated = gameData.MigrateMusicProgress(catalog.musics);
        migrated |= gameData.MigrateTutorialCompletion();

        // push the loaded data to all other scripts that need it
        foreach (IDataPersistence dataPersistenceObj in dataPersistenceObjects)
        {
            dataPersistenceObj.LoadData(gameData);
        }
        if (migrated && !HasUnreadableSave)
            dataHandler.Save(gameData);
        IsLoaded = true;
        GameDataLoaded?.Invoke();
    }

    public bool SaveGame()
    {
        if (HasUnreadableSave)
        {
            Debug.LogError("Save blocked because an unreadable save must remain preserved at " + dataHandler.SavePath + ". Backup: " + UnreadableSaveBackupPath);
            return false;
        }
        Debug.Log("Save Game");
        // pass the data to other scripts so they can update it
        foreach (IDataPersistence dataPersistenceObj in dataPersistenceObjects)
        {
            dataPersistenceObj.SaveData(gameData);
        }

        // save that data to a file using the data handler
        return dataHandler.Save(gameData);
    }

    public bool TryPurchaseSong(MusicSO music, int cost)
    {
        if (HasUnreadableSave || music == null || cost < 0 || gameData == null || gameData.cristal < cost || music.canPlay)
            return false;

        int previousCrystals = gameData.cristal;
        SerializableMusic record = gameData.musicProgress.Find(item => item.songId == music.GetStableSongId());
        if (record == null)
        {
            record = music.GetSerializable();
            gameData.musicProgress.Add(record);
        }
        bool previousCanPlay = record.canPlay;
        gameData.cristal -= cost;
        record.canPlay = true;
        music.canPlay = true;
        gameData.musics = new List<SerializableMusic>(gameData.musicProgress);
        if (dataHandler.Save(gameData))
            return true;

        gameData.cristal = previousCrystals;
        record.canPlay = previousCanPlay;
        music.canPlay = false;
        gameData.musics = new List<SerializableMusic>(gameData.musicProgress);
        return false;
    }

    public bool TryGrantRunReward(int crystals, int stars)
    {
        if (HasUnreadableSave || gameData == null || crystals < 0 || stars < 0)
            return false;
        int previousCrystals = gameData.cristal;
        int previousStars = gameData.stars;
        gameData.cristal += crystals;
        gameData.stars += stars;
        if (SaveGame())
            return true;
        gameData.cristal = previousCrystals;
        gameData.stars = previousStars;
        return false;
    }

    private void OnApplicationQuit()
    {
        SaveGame();
    }

    private List<IDataPersistence> FindAllDataPersistenceObjects()
    {
        IEnumerable<IDataPersistence> dataPersistenceObjects = FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.InstanceID)
            .OfType<IDataPersistence>();
        return new List<IDataPersistence>(dataPersistenceObjects);
    }
}
