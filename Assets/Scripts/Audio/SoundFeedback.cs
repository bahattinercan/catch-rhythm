using UnityEngine;

public class SoundFeedback : MonoBehaviour
{
    public static SoundFeedback Instance { get; private set; }

    private AudioSource sfxAudioSource;

    [Header("Audio Clips (Optional overrides)")]
    public AudioClip damageClip;
    public AudioClip gatePassClip;
    public AudioClip gameOverClip;
    public AudioClip victoryClip;
    public AudioClip uiClickClip;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        sfxAudioSource = GetComponent<AudioSource>();
        if (sfxAudioSource == null)
        {
            sfxAudioSource = gameObject.AddComponent<AudioSource>();
        }
        sfxAudioSource.playOnAwake = false;
        sfxAudioSource.spatialBlend = 0f; // 2D Sound
        ApplySfxVolume(Prefs.GetSfxVolume());

        GenerateProceduralClipsIfNeeded();
    }

    public void SetVolume(float vol)
    {
        ApplySfxVolume(vol);
    }

    internal void ApplySfxVolume(float volume)
    {
        if (sfxAudioSource != null)
            sfxAudioSource.volume = Mathf.Clamp(volume, Prefs.MinimumVolume, Prefs.MaximumVolume);
    }

    private void GenerateProceduralClipsIfNeeded()
    {
        if (damageClip == null)
            damageClip = CreateDamageClip();

        if (gatePassClip == null)
            gatePassClip = CreateGatePassClip();

        if (uiClickClip == null)
            uiClickClip = CreateUIClickClip();

        if (gameOverClip == null)
            gameOverClip = CreateGameOverClip();

        if (victoryClip == null)
            victoryClip = CreateVictoryClip();
    }

    public void PlayCollect(AudioClip clip)
    {
        if (clip == null || sfxAudioSource == null) return;
        sfxAudioSource.pitch = Random.Range(0.95f, 1.05f);
        sfxAudioSource.PlayOneShot(clip, 0.85f);
    }

    public void PlayDamage()
    {
        if (sfxAudioSource == null) return;
        sfxAudioSource.pitch = Random.Range(0.92f, 1.02f);
        sfxAudioSource.PlayOneShot(damageClip, 1.0f);
    }

    public void PlayGatePass()
    {
        if (sfxAudioSource == null) return;
        sfxAudioSource.pitch = 1.0f;
        sfxAudioSource.PlayOneShot(gatePassClip, 0.9f);
    }

    public void PlayUIClick()
    {
        if (sfxAudioSource == null) return;
        sfxAudioSource.pitch = Random.Range(0.98f, 1.02f);
        sfxAudioSource.PlayOneShot(uiClickClip, 0.7f);
    }

    public void PlayGameOver()
    {
        if (sfxAudioSource == null) return;
        sfxAudioSource.pitch = 1.0f;
        sfxAudioSource.PlayOneShot(gameOverClip, 1.0f);
    }

    public void PlayVictory()
    {
        if (sfxAudioSource == null) return;
        sfxAudioSource.pitch = 1.0f;
        sfxAudioSource.PlayOneShot(victoryClip, 1.0f);
    }

    #region Procedural Audio Clip Generators

    private AudioClip CreateDamageClip()
    {
        int sampleRate = 44100;
        float duration = 0.3f;
        int sampleCount = (int)(sampleRate * duration);
        float[] samples = new float[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float freq = Mathf.Lerp(160f, 40f, t / duration);
            float envelope = Mathf.Exp(-t * 12f);
            float noise = (Random.value * 2f - 1f) * 0.35f;
            float wave = Mathf.Sin(2f * Mathf.PI * freq * t);
            samples[i] = (wave * 0.65f + noise) * envelope;
        }

        AudioClip clip = AudioClip.Create("Procedural_Damage", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private AudioClip CreateGatePassClip()
    {
        int sampleRate = 44100;
        float duration = 0.4f;
        int sampleCount = (int)(sampleRate * duration);
        float[] samples = new float[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float freq = Mathf.Lerp(250f, 850f, t / duration);
            float envelope = Mathf.Sin(Mathf.PI * (t / duration));
            float wave = Mathf.Sin(2f * Mathf.PI * freq * t);
            samples[i] = wave * envelope * 0.75f;
        }

        AudioClip clip = AudioClip.Create("Procedural_GatePass", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private AudioClip CreateUIClickClip()
    {
        int sampleRate = 44100;
        float duration = 0.04f;
        int sampleCount = (int)(sampleRate * duration);
        float[] samples = new float[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float freq = 1200f;
            float envelope = Mathf.Exp(-t * 80f);
            samples[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * envelope * 0.5f;
        }

        AudioClip clip = AudioClip.Create("Procedural_UIClick", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private AudioClip CreateGameOverClip()
    {
        int sampleRate = 44100;
        float duration = 0.8f;
        int sampleCount = (int)(sampleRate * duration);
        float[] samples = new float[sampleCount];

        float[] notes = new float[] { 392.00f, 311.13f, 261.63f }; // G4, Eb4, C4 (Minor)
        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            int noteIndex = Mathf.Clamp((int)(t / (duration / 3f)), 0, notes.Length - 1);
            float freq = notes[noteIndex];
            float noteT = t % (duration / 3f);
            float envelope = Mathf.Exp(-noteT * 6f);
            samples[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * envelope * 0.7f;
        }

        AudioClip clip = AudioClip.Create("Procedural_GameOver", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private AudioClip CreateVictoryClip()
    {
        int sampleRate = 44100;
        float duration = 0.9f;
        int sampleCount = (int)(sampleRate * duration);
        float[] samples = new float[sampleCount];

        float[] notes = new float[] { 523.25f, 659.25f, 783.99f }; // C5, E5, G5 (Major)
        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            int noteIndex = Mathf.Clamp((int)(t / (duration / 3f)), 0, notes.Length - 1);
            float freq = notes[noteIndex];
            float noteT = t % (duration / 3f);
            float envelope = Mathf.Exp(-noteT * 4f);
            samples[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * envelope * 0.7f;
        }

        AudioClip clip = AudioClip.Create("Procedural_Victory", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    #endregion
}
