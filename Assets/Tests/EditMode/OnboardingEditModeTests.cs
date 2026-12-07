using System;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public class OnboardingEditModeTests
{
    private string temporaryDirectory;
    private GameObject managerObject;
    private GameObject overlayObject;
    private object handler;
    private Type gameDataType;
    private Type managerType;

    [SetUp]
    public void SetUp()
    {
        temporaryDirectory = Path.Combine(Path.GetTempPath(), "CatchRhythmOnboarding_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(temporaryDirectory);
        gameDataType = FindProjectType("GameData");
        managerType = FindProjectType("DataPersistenceManager");
        handler = Activator.CreateInstance(FindProjectType("FileDataHandler"), temporaryDirectory, "onboarding.game", false);
    }

    [TearDown]
    public void TearDown()
    {
        if (overlayObject != null) UnityEngine.Object.DestroyImmediate(overlayObject);
        if (managerObject != null) UnityEngine.Object.DestroyImmediate(managerObject);
        if (Directory.Exists(temporaryDirectory)) Directory.Delete(temporaryDirectory, true);
        Time.timeScale = 1;
    }

    [Test]
    public void FreshGameDataHasNotCompletedTutorial()
    {
        object data = Activator.CreateInstance(gameDataType);
        Assert.IsFalse((bool)ReadField(data, "hasCompletedTutorial"));
    }

    [TestCase("{\"musics\":[{\"score\":8}],\"stars\":0,\"cristal\":250}")]
    [TestCase("{\"musics\":[],\"stars\":1,\"cristal\":250}")]
    public void LegacySaveWithProgressCompletesTutorial(string legacyJson)
    {
        File.WriteAllText(Path.Combine(temporaryDirectory, "onboarding.game"), legacyJson);
        object loaded = LoadData();

        Assert.IsTrue((bool)gameDataType.GetMethod("MigrateTutorialCompletion").Invoke(loaded, null));
        Assert.IsTrue((bool)ReadField(loaded, "hasCompletedTutorial"));
    }

    [Test]
    public void LegacySaveWithoutProgressAndNewSaveRoundTripRemainCompatible()
    {
        File.WriteAllText(Path.Combine(temporaryDirectory, "onboarding.game"), "{\"musics\":[],\"stars\":0,\"cristal\":250}");
        object legacy = LoadData();
        gameDataType.GetMethod("MigrateTutorialCompletion").Invoke(legacy, null);
        Assert.IsFalse((bool)ReadField(legacy, "hasCompletedTutorial"));

        gameDataType.GetField("hasCompletedTutorial").SetValue(legacy, true);
        Assert.IsTrue((bool)handler.GetType().GetMethod("Save").Invoke(handler, new[] { legacy }));
        object reloaded = LoadData();
        Assert.IsTrue((bool)ReadField(reloaded, "hasCompletedTutorial"));
        Assert.IsTrue((bool)handler.GetType().GetMethod("Save").Invoke(handler, new[] { reloaded }));
        Assert.IsTrue((bool)ReadField(LoadData(), "hasCompletedTutorial"));
    }

    [Test]
    public void CompletingAndSkippingPersistFlagAndRestoreGameTime()
    {
        managerObject = new GameObject("OnboardingPersistenceTest");
        Component manager = managerObject.AddComponent(managerType);
        managerType.GetProperty("instance").GetSetMethod(true).Invoke(null, new object[] { manager });
        object data = Activator.CreateInstance(gameDataType);
        managerType.GetField("gameData").SetValue(manager, data);
        managerType.GetField("dataPersistenceObjects").SetValue(manager, Activator.CreateInstance(managerType.GetField("dataPersistenceObjects").FieldType));
        SetPrivateField(manager, "dataHandler", handler);

        overlayObject = new GameObject("OnboardingOverlayTest");
        Component overlay = overlayObject.AddComponent(FindProjectType("OnboardingOverlayUI"));
        MethodInfo show = overlay.GetType().GetMethod("ShowIfNeeded");
        MethodInfo next = overlay.GetType().GetMethod("Next");
        MethodInfo skip = overlay.GetType().GetMethod("Skip");

        show.Invoke(overlay, new object[] { true });
        Assert.IsTrue((bool)overlay.GetType().GetProperty("IsVisible").GetValue(overlay));
        next.Invoke(overlay, null);
        next.Invoke(overlay, null);
        next.Invoke(overlay, null);
        Assert.IsTrue((bool)ReadField(data, "hasCompletedTutorial"));
        Assert.IsTrue((bool)ReadField(LoadData(), "hasCompletedTutorial"));
        Assert.IsFalse((bool)overlay.GetType().GetProperty("IsVisible").GetValue(overlay));

        gameDataType.GetField("hasCompletedTutorial").SetValue(data, false);
        show.Invoke(overlay, new object[] { true });
        Assert.IsTrue((bool)overlay.GetType().GetProperty("IsVisible").GetValue(overlay));
        skip.Invoke(overlay, null);
        Assert.IsTrue((bool)ReadField(data, "hasCompletedTutorial"));
        Assert.IsTrue((bool)ReadField(LoadData(), "hasCompletedTutorial"));
        Assert.IsFalse((bool)overlay.GetType().GetProperty("IsVisible").GetValue(overlay));
    }

    private object LoadData()
    {
        return handler.GetType().GetMethod("Load").Invoke(handler, null);
    }

    private static object ReadField(object target, string name)
    {
        return target.GetType().GetField(name).GetValue(target);
    }

    private static void SetPrivateField(object target, string name, object value)
    {
        target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
    }

    private static Type FindProjectType(string name)
    {
        foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type type = assembly.GetType(name);
            if (type != null) return type;
        }
        Assert.Fail("Project type was not loaded: " + name);
        return null;
    }
}
