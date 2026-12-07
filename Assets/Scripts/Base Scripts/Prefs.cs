using UnityEngine;

public static class Prefs
{
    public const string LanguageKey = "Language";
    public const string selectedMusicIndex = "selectedMusicIndex";
    public const string MusicVolumeKey = "MusicVolume";
    public const string SfxVolumeKey = "SFXVolume";
    public const string TouchSensitivityKey = "TouchSensitivity";
    public const float DefaultVolume = 1f;
    public const float DefaultTouchSensitivity = 1f;
    public const float MinimumVolume = 0f;
    public const float MaximumVolume = 1f;
    public const float MinimumTouchSensitivity = 0.5f;
    public const float MaximumTouchSensitivity = 2.5f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void LoadSettingsAtStartup()
    {
        GetTouchSensitivity();
        GetMusicVolume();
        GetSfxVolume();
    }

    public static float GetTouchSensitivity() => LoadFloat(TouchSensitivityKey, DefaultTouchSensitivity, MinimumTouchSensitivity, MaximumTouchSensitivity);
    public static float GetMusicVolume() => LoadFloat(MusicVolumeKey, DefaultVolume, MinimumVolume, MaximumVolume);
    public static float GetSfxVolume() => LoadFloat(SfxVolumeKey, DefaultVolume, MinimumVolume, MaximumVolume);
    public static string GetLanguage() => PlayerPrefs.GetString(LanguageKey, "en") == "tr" ? "tr" : "en";
    public static void SetLanguage(string language)
    {
        PlayerPrefs.SetString(LanguageKey, language == "tr" ? "tr" : "en");
        PlayerPrefs.Save();
    }

    public static float SetTouchSensitivity(float value) => StoreFloat(TouchSensitivityKey, value, MinimumTouchSensitivity, MaximumTouchSensitivity);
    public static float SetMusicVolume(float value) => StoreFloat(MusicVolumeKey, value, MinimumVolume, MaximumVolume);
    public static float SetSfxVolume(float value) => StoreFloat(SfxVolumeKey, value, MinimumVolume, MaximumVolume);

    private static float LoadFloat(string key, float defaultValue, float minimum, float maximum)
    {
        try
        {
            if (!PlayerPrefs.HasKey(key))
            {
                PlayerPrefs.SetFloat(key, defaultValue);
                PlayerPrefs.Save();
                return defaultValue;
            }

            float value = PlayerPrefs.GetFloat(key);
            float clamped = float.IsNaN(value) || float.IsInfinity(value) ? minimum : Mathf.Clamp(value, minimum, maximum);
            if (clamped != value)
            {
                StoreFloat(key, clamped, minimum, maximum);
                PlayerPrefs.Save();
            }
            return clamped;
        }
        catch (System.Exception exception)
        {
            Debug.LogError($"Failed to load preference '{key}': {exception.Message}");
            return defaultValue;
        }
    }

    private static float StoreFloat(string key, float value, float minimum, float maximum)
    {
        float safeValue = float.IsNaN(value) || float.IsInfinity(value) ? minimum : Mathf.Clamp(value, minimum, maximum);
        try
        {
            PlayerPrefs.SetFloat(key, safeValue);
        }
        catch (System.Exception exception)
        {
            Debug.LogError($"Failed to write preference '{key}': {exception.Message}");
        }
        return safeValue;
    }
}
