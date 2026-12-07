using System;
using NUnit.Framework;
using UnityEngine;

public class SettingsPersistenceEditModeTests
{
    private GameObject consumerObject;

    [SetUp]
    public void SetUp()
    {
        DeleteSettingKeys();
    }

    [TearDown]
    public void TearDown()
    {
        DeleteSettingKeys();
        if (consumerObject != null)
            UnityEngine.Object.DestroyImmediate(consumerObject);
    }

    [Test]
    public void SavedSettingsRoundTripAndReachConsumers()
    {
        float sensitivity = SetSetting("SetTouchSensitivity", 2f);
        float musicVolume = SetSetting("SetMusicVolume", 0.35f);
        float sfxVolume = SetSetting("SetSfxVolume", 0.65f);
        PlayerPrefs.Save();

        consumerObject = new GameObject("SettingsConsumers");
        Component player = consumerObject.AddComponent(FindProjectType("PlayerMovement"));
        InvokeApply(player, "ApplySensitivity", GetSetting("GetTouchSensitivity"));
        Component music = consumerObject.AddComponent(FindProjectType("AudioPeer"));
        InvokeApply(music, "ApplyMusicVolume", GetSetting("GetMusicVolume"));
        Component sfx = consumerObject.AddComponent(FindProjectType("SoundFeedback"));
        SetPrivateField(sfx, "sfxAudioSource", consumerObject.AddComponent<AudioSource>());
        InvokeApply(sfx, "ApplySfxVolume", GetSetting("GetSfxVolume"));

        Assert.AreEqual(sensitivity, ReadPrivateFloat(player, "movementSensitivity"));
        Assert.AreEqual(musicVolume, consumerObject.GetComponent<AudioSource>().volume);
        Assert.AreEqual(sfxVolume, ((AudioSource)ReadPrivateField(sfx, "sfxAudioSource")).volume);
    }

    [Test]
    public void MissingKeysInitializeAndPersistDocumentedDefaults()
    {
        float defaultSensitivity = GetConstant("DefaultTouchSensitivity");
        float defaultVolume = GetConstant("DefaultVolume");
        Assert.AreEqual(defaultSensitivity, GetSetting("GetTouchSensitivity"));
        Assert.AreEqual(defaultVolume, GetSetting("GetMusicVolume"));
        Assert.AreEqual(defaultVolume, GetSetting("GetSfxVolume"));

        Assert.IsTrue(PlayerPrefs.HasKey(GetKey("TouchSensitivityKey")));
        Assert.IsTrue(PlayerPrefs.HasKey(GetKey("MusicVolumeKey")));
        Assert.IsTrue(PlayerPrefs.HasKey(GetKey("SfxVolumeKey")));
        Assert.AreEqual(defaultSensitivity, PlayerPrefs.GetFloat(GetKey("TouchSensitivityKey")));
        Assert.AreEqual(defaultVolume, PlayerPrefs.GetFloat(GetKey("MusicVolumeKey")));
        Assert.AreEqual(defaultVolume, PlayerPrefs.GetFloat(GetKey("SfxVolumeKey")));
    }

    [Test]
    public void StoredValuesAreClampedAndPersistedOnLoad()
    {
        PlayerPrefs.SetFloat(GetKey("TouchSensitivityKey"), 8f);
        PlayerPrefs.SetFloat(GetKey("MusicVolumeKey"), -2f);
        PlayerPrefs.SetFloat(GetKey("SfxVolumeKey"), 3f);

        Assert.AreEqual(GetConstant("MaximumTouchSensitivity"), GetSetting("GetTouchSensitivity"));
        Assert.AreEqual(GetConstant("MinimumVolume"), GetSetting("GetMusicVolume"));
        Assert.AreEqual(GetConstant("MaximumVolume"), GetSetting("GetSfxVolume"));
        Assert.AreEqual(GetConstant("MaximumTouchSensitivity"), PlayerPrefs.GetFloat(GetKey("TouchSensitivityKey")));
        Assert.AreEqual(GetConstant("MinimumVolume"), PlayerPrefs.GetFloat(GetKey("MusicVolumeKey")));
        Assert.AreEqual(GetConstant("MaximumVolume"), PlayerPrefs.GetFloat(GetKey("SfxVolumeKey")));
    }

    private static void InvokeApply(object target, string methodName, float value)
    {
        target.GetType().GetMethod(methodName, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(target, new object[] { value });
    }

    private static object ReadPrivateField(object target, string fieldName)
    {
        return target.GetType().GetField(fieldName, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(target);
    }

    private static void SetPrivateField(object target, string fieldName, object value)
    {
        target.GetType().GetField(fieldName, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(target, value);
    }

    private static float ReadPrivateFloat(object target, string fieldName)
    {
        return (float)ReadPrivateField(target, fieldName);
    }

    private static Type FindProjectType(string typeName)
    {
        foreach (System.Reflection.Assembly assembly in System.AppDomain.CurrentDomain.GetAssemblies())
        {
            Type type = assembly.GetType(typeName);
            if (type != null)
                return type;
        }
        Assert.Fail("Project type not found: " + typeName);
        return null;
    }

    private static float SetSetting(string methodName, float value)
    {
        return (float)FindProjectType("Prefs").GetMethod(methodName).Invoke(null, new object[] { value });
    }

    private static float GetSetting(string methodName)
    {
        return (float)FindProjectType("Prefs").GetMethod(methodName).Invoke(null, null);
    }

    private static string GetKey(string fieldName)
    {
        return (string)FindProjectType("Prefs").GetField(fieldName).GetValue(null);
    }

    private static float GetConstant(string fieldName)
    {
        return (float)FindProjectType("Prefs").GetField(fieldName).GetValue(null);
    }

    private static void DeleteSettingKeys()
    {
        PlayerPrefs.DeleteKey(GetKey("TouchSensitivityKey"));
        PlayerPrefs.DeleteKey(GetKey("MusicVolumeKey"));
        PlayerPrefs.DeleteKey(GetKey("SfxVolumeKey"));
    }
}
