using UnityEngine;

public class HapticFeedback : MonoBehaviour
{
    public static HapticFeedback Instance { get; private set; }

    public bool HapticsEnabled
    {
        get => PlayerPrefs.GetInt("HapticsEnabled", 1) == 1;
        set => PlayerPrefs.SetInt("HapticsEnabled", value ? 1 : 0);
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public void TriggerLight()
    {
        if (!HapticsEnabled) return;

#if UNITY_ANDROID || UNITY_IOS
        Handheld.Vibrate();
#endif
    }

    public void TriggerMedium()
    {
        if (!HapticsEnabled) return;

#if UNITY_ANDROID || UNITY_IOS
        Handheld.Vibrate();
#endif
    }

    public void TriggerHeavy()
    {
        if (!HapticsEnabled) return;

#if UNITY_ANDROID || UNITY_IOS
        Handheld.Vibrate();
#endif
    }
}
