using System;
using System.Collections;
using System.IO;
using System.Reflection;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class PersistenceEditModeTests
{
    private string temporaryDirectory;
    private GameObject managerObject;

    [SetUp]
    public void SetUp()
    {
        temporaryDirectory = Path.Combine(Path.GetTempPath(), "CatchRhythmTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(temporaryDirectory);
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(temporaryDirectory))
            Directory.Delete(temporaryDirectory, true);
        if (managerObject != null)
            UnityEngine.Object.DestroyImmediate(managerObject);
    }

    [Test]
    public void MissingSaveReturnsNull()
    {
        object handler = CreateFileDataHandler("missing.game");
        Assert.IsNull(handler.GetType().GetMethod("Load").Invoke(handler, null));
    }

    [Test]
    public void MalformedSaveDoesNotLoadAsGameData()
    {
        File.WriteAllText(Path.Combine(temporaryDirectory, "corrupt.game"), "{not valid json");
        object handler = CreateFileDataHandler("corrupt.game");
        LogAssert.Expect(LogType.Error, new Regex("Unreadable save at .*corrupt\\.game was preserved; backup created at .*Reason:", RegexOptions.Singleline));
        Assert.IsNull(handler.GetType().GetMethod("Load").Invoke(handler, null));
    }

    [Test]
    public void MalformedSaveIsBackedUpAndFreshGameIsInMemoryWithoutOverwritingOriginal()
    {
        string original = "{not valid json";
        string originalPath = Path.Combine(temporaryDirectory, "corrupt.game");
        File.WriteAllText(originalPath, original);
        Type managerType = FindProjectType("DataPersistenceManager");
        managerObject = new GameObject("DataPersistenceManagerTest");
        Component manager = managerObject.AddComponent(managerType);
        SetPrivateField(manager, "dataHandler", CreateFileDataHandler("corrupt.game"));
        FieldInfo persistenceObjectsField = managerType.GetField("dataPersistenceObjects");
        persistenceObjectsField.SetValue(manager, Activator.CreateInstance(persistenceObjectsField.FieldType));

        LogAssert.Expect(LogType.Error, new Regex("Unreadable save at .*corrupt\\.game was preserved", RegexOptions.Singleline));
        managerType.GetMethod("LoadGame").Invoke(manager, null);
        LogAssert.Expect(LogType.Error, new Regex("Save blocked because an unreadable save must remain preserved at .*corrupt\\.game", RegexOptions.Singleline));
        Assert.IsFalse((bool)managerType.GetMethod("SaveGame").Invoke(manager, null));

        Assert.IsNotNull(managerType.GetField("gameData").GetValue(manager));
        Assert.AreEqual(original, File.ReadAllText(originalPath));
        string backupPath = (string)managerType.GetProperty("UnreadableSaveBackupPath").GetValue(manager);
        Assert.IsTrue(File.Exists(backupPath));
        Assert.AreEqual(original, File.ReadAllText(backupPath));
        Assert.IsTrue((bool)managerType.GetProperty("HasUnreadableSave").GetValue(manager));
    }

    [Test]
    public void MissingAndMalformedSavesAreDistinguishable()
    {
        object missing = CreateFileDataHandler("missing.game");
        File.WriteAllText(Path.Combine(temporaryDirectory, "corrupt.game"), "{not valid json");
        object malformed = CreateFileDataHandler("corrupt.game");

        object missingResult = missing.GetType().GetMethod("Load").Invoke(missing, null);
        LogAssert.Expect(LogType.Error, new Regex("Unreadable save at .*corrupt\\.game was preserved", RegexOptions.Singleline));
        object malformedResult = malformed.GetType().GetMethod("Load").Invoke(malformed, null);
        Assert.IsFalse((bool)missing.GetType().GetProperty("LastLoadFailed").GetValue(missing));
        Assert.IsTrue((bool)malformed.GetType().GetProperty("LastLoadFailed").GetValue(malformed));
    }

    [Test]
    public void LegacyIndexSaveLoadsAndMigratesToStableSongIds()
    {
        File.WriteAllText(Path.Combine(temporaryDirectory, "legacy.game"), "{\"musics\":[{\"id\":1,\"canPlay\":true,\"score\":42,\"star\":2}],\"stars\":2,\"cristal\":90}");
        object handler = CreateFileDataHandler("legacy.game");
        object loaded = handler.GetType().GetMethod("Load").Invoke(handler, null);
        object first = CreateMusic("First - Artist", 0);
        object second = CreateMusic("Second - Artist", 1);
        InvokeMigration(loaded, first, second);
        Assert.AreEqual(90, ReadField(loaded, "cristal"));
        IList progress = (IList)ReadField(loaded, "musicProgress");
        Assert.AreEqual("second|artist", ReadField(progress[0], "songId"));
        Assert.IsTrue((bool)ReadField(progress[0], "canPlay"));
        UnityEngine.Object.DestroyImmediate((UnityEngine.Object)first);
        UnityEngine.Object.DestroyImmediate((UnityEngine.Object)second);
    }

    [Test]
    public void MigrationDropsUnknownIdsAndKeepsFirstDuplicate()
    {
        object song = CreateMusic("  Song   Name - Artist  ", 0);
        object data = Activator.CreateInstance(FindProjectType("GameData"));
        Type recordType = FindProjectType("SerializableMusic");
        IList records = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(recordType));
        string stableId = (string)song.GetType().GetMethod("GetStableSongId").Invoke(song, null);
        records.Add(CreateRecord(recordType, song, " song   name | artist ", 10));
        records.Add(CreateRecord(recordType, song, stableId, 99));
        records.Add(CreateRecord(recordType, song, "removed|artist", 50));
        data.GetType().GetField("musicProgress").SetValue(data, records);
        InvokeMigration(data, song);
        IList migrated = (IList)ReadField(data, "musicProgress");
        Assert.AreEqual(1, migrated.Count);
        Assert.AreEqual(10, ReadField(migrated[0], "score"));
        Assert.AreEqual("song name|artist", ReadField(migrated[0], "songId"));
        UnityEngine.Object.DestroyImmediate((UnityEngine.Object)song);
    }

    [Test]
    public void PurchasePersistsDeductionAndUnlockAcrossReload()
    {
        object song = CreateMusic("Track - Artist", 0);
        object data = Activator.CreateInstance(FindProjectType("GameData"));
        data.GetType().GetField("cristal").SetValue(data, 100);
        InvokeMigration(data, song);
        Type managerType = FindProjectType("DataPersistenceManager");
        managerObject = new GameObject("PurchasePersistenceTest");
        Component manager = managerObject.AddComponent(managerType);
        SetPrivateField(manager, "dataHandler", CreateFileDataHandler("purchase.game"));
        managerType.GetField("gameData").SetValue(manager, data);
        bool purchased = (bool)managerType.GetMethod("TryPurchaseSong").Invoke(manager, new object[] { song, 40 });
        Assert.IsTrue(purchased);
        Assert.AreEqual(60, ReadField(data, "cristal"));
        Assert.IsTrue((bool)ReadField(song, "canPlay"));
        object handler = CreateFileDataHandler("purchase.game");
        object reloaded = handler.GetType().GetMethod("Load").Invoke(handler, null);
        Assert.AreEqual(60, ReadField(reloaded, "cristal"));
        Assert.IsTrue((bool)ReadField(((IList)ReadField(reloaded, "musicProgress"))[0], "canPlay"));
        UnityEngine.Object.DestroyImmediate((UnityEngine.Object)song);
    }

    [Test]
    public void RunRewardPersistsAcrossSimulatedRestart()
    {
        Type managerType = FindProjectType("DataPersistenceManager");
        managerObject = new GameObject("RunRewardPersistenceTest");
        Component manager = managerObject.AddComponent(managerType);
        SetPrivateField(manager, "dataHandler", CreateFileDataHandler("reward.game"));
        Type gameDataType = FindProjectType("GameData");
        object data = Activator.CreateInstance(gameDataType);
        gameDataType.GetField("cristal").SetValue(data, 15);
        gameDataType.GetField("stars").SetValue(data, 1);
        managerType.GetField("gameData").SetValue(manager, data);
        managerType.GetField("dataPersistenceObjects").SetValue(manager, Activator.CreateInstance(managerType.GetField("dataPersistenceObjects").FieldType));

        Assert.IsTrue((bool)managerType.GetMethod("TryGrantRunReward").Invoke(manager, new object[] { 12, 2 }));
        object restartedHandler = CreateFileDataHandler("reward.game");
        object restartedData = restartedHandler.GetType().GetMethod("Load").Invoke(restartedHandler, null);
        Assert.AreEqual(27, ReadField(restartedData, "cristal"));
        Assert.AreEqual(3, ReadField(restartedData, "stars"));
    }

    [Test]
    public void PurchaseFailureRollsBackCrystalDeductionAndUnlock()
    {
        object song = CreateMusic("Track - Artist", 0);
        Type managerType = FindProjectType("DataPersistenceManager");
        managerObject = new GameObject("FailedPurchasePersistenceTest");
        Component manager = managerObject.AddComponent(managerType);
        string blockedPath = Path.Combine(temporaryDirectory, "blocked.game");
        Directory.CreateDirectory(blockedPath);
        SetPrivateField(manager, "dataHandler", Activator.CreateInstance(FindProjectType("FileDataHandler"), temporaryDirectory, "blocked.game", false));
        object data = Activator.CreateInstance(FindProjectType("GameData"));
        data.GetType().GetField("cristal").SetValue(data, 100);
        InvokeMigration(data, song);
        managerType.GetField("gameData").SetValue(manager, data);
        LogAssert.Expect(LogType.Error, new Regex("Error occured when trying to save data to file:.*blocked\\.game", RegexOptions.Singleline));

        Assert.IsFalse((bool)managerType.GetMethod("TryPurchaseSong").Invoke(manager, new object[] { song, 40 }));
        Assert.AreEqual(100, ReadField(data, "cristal"));
        Assert.IsFalse((bool)ReadField(song, "canPlay"));
        UnityEngine.Object.DestroyImmediate((UnityEngine.Object)song);
    }

    private static object CreateMusic(string clipName, int id)
    {
        Type musicType = FindProjectType("MusicSO");
        UnityEngine.Object music = ScriptableObject.CreateInstance(musicType);
        musicType.GetField("id").SetValue(music, id);
        musicType.GetField("clip").SetValue(music, AudioClip.Create(clipName, 128, 1, 44100, false));
        return music;
    }

    private static object CreateRecord(Type recordType, object music, string songId, int score)
    {
        object record = Activator.CreateInstance(recordType, music);
        recordType.GetField("songId").SetValue(record, songId);
        recordType.GetField("score").SetValue(record, score);
        return record;
    }

    private static void InvokeMigration(object data, params object[] songs)
    {
        Type musicType = FindProjectType("MusicSO");
        IList catalog = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(musicType));
        foreach (object song in songs)
            catalog.Add(song);
        data.GetType().GetMethod("MigrateMusicProgress").Invoke(data, new object[] { catalog });
    }

    private static object ReadField(object target, string name)
    {
        return target.GetType().GetField(name).GetValue(target);
    }

    private object CreateFileDataHandler(string fileName)
    {
        Type handlerType = FindProjectType("FileDataHandler");
        return Activator.CreateInstance(handlerType, temporaryDirectory, fileName, false);
    }

    private static Type FindProjectType(string typeName)
    {
        Type type = AppDomain.CurrentDomain.GetAssemblies().Select(assembly => assembly.GetType(typeName)).FirstOrDefault(found => found != null);
        Assert.IsNotNull(type, "Project type was not loaded: " + typeName);
        return type;
    }

    private static void SetPrivateField(object target, string fieldName, object value)
    {
        FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsNotNull(field, "Expected test seam field was not found: " + fieldName);
        field.SetValue(target, value);
    }
}



