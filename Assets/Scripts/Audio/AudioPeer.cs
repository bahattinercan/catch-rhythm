using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class AudioPeer : MonoBehaviour
{
    public static AudioPeer instance;

    [Header("Lookahead System (Beat Synchronization)")]
    [Tooltip("Enables dual-stream audio lookahead. Analyzes audio ahead of time so obstacles reach player on exact beat.")]
    public bool useLookahead = true;
    [Tooltip("Time offset in seconds (spawnDistance 92.85 / trackSpeed 30.0 = 3.095s)")]
    public float lookaheadTime = 3.095f;

    // Audible Audio Source (heard by player, drives visualizers and lights)
    private AudioSource audioSource;
    private float[] samples = new float[512];
    private float[] freqBands = new float[8];
    private float[] bandBuffer = new float[8];
    private float[] bufferDecrease = new float[8];
    public float[] freqBandHighest = new float[8];
    public float[] audioBand = new float[8];
    public float[] audioBandBuffer = new float[8];

    // Lookahead Audio Source (silent analyzer, drives obstacle spawner)
    private AudioSource leadAudioSource;
    private float[] leadSamples = new float[512];
    private float[] leadFreqBands = new float[8];
    public float[] leadFreqBandHighest = new float[8];
    public float[] leadAudioBand = new float[8];

    public float audioProfileFloat = 5f;

    // Spawner Peak Variables (read by SpawnerWithAudio)
    public float highestBand = 0f, highestBand2 = 0f;

    private float sampleMultiplier = 1f;
    public bool playOnStart = false;
    public bool isStop = false;

    private void Awake()
    {
        instance = this;
    }

    private void Start()
    {
        if (GameManager.instance != null)
        {
            GameManager.instance.OnGamePaused += GamePaused;
            GameManager.instance.OnGameResumed += GameResumed;
        }

        AudioProfile(audioProfileFloat);
        audioSource = GetComponent<AudioSource>();
        ApplyMusicVolume(Prefs.GetMusicVolume());
        if (GameManager.instance != null && GameManager.instance.musicSO != null)
        {
            audioSource.clip = GameManager.instance.musicSO.clip;
        }


        // Synchronize MusicController delay with lookahead setting
        MusicController mc = GetComponent<MusicController>();
        if (mc != null)
        {
            mc.startDelay = useLookahead ? lookaheadTime : 0f;
        }

        if (useLookahead && audioSource.clip != null)
        {
            InitializeLeadAudioSource();
        }
        else if (playOnStart)
        {
            audioSource.Play();
        }
    }

    internal void ApplyMusicVolume(float volume)
    {
        float safeVolume = Mathf.Clamp(volume, Prefs.MinimumVolume, Prefs.MaximumVolume);
        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();
        if (audioSource != null)
            audioSource.volume = safeVolume;
        sampleMultiplier = safeVolume > 0.001f ? 1f / safeVolume : 1f;
    }

    private void InitializeLeadAudioSource()
    {
        // Create an inaudible lead audio source for ahead-of-time FFT analysis
        GameObject leadGO = new GameObject("LeadAudioSource");
        leadGO.transform.SetParent(transform);
        leadGO.transform.position = transform.position + Vector3.up * 10000f; // Far away for 3D rolloff silence

        leadAudioSource = leadGO.AddComponent<AudioSource>();
        leadAudioSource.clip = audioSource.clip;
        leadAudioSource.volume = 1.0f;
        leadAudioSource.spatialBlend = 1.0f; // 3D audio rolloff ensures inaudible at listener
        leadAudioSource.minDistance = 1.0f;
        leadAudioSource.maxDistance = 2.0f;
        leadAudioSource.loop = false;
        leadAudioSource.playOnAwake = false;

        for (int i = 0; i < 8; i++)
        {
            leadFreqBandHighest[i] = audioProfileFloat;
        }

        // Start silent lookahead stream immediately at t=0
        leadAudioSource.Play();
    }

    private void Update()
    {
        if (isStop)
        {
            if (audioSource != null && audioSource.isPlaying) audioSource.Stop();
            if (leadAudioSource != null && leadAudioSource.isPlaying) leadAudioSource.Stop();
            return;
        }

        // 1. Process Audible Stream (powers AudioCube, LightOnAudio, HUD punch)
        if (audioSource != null && audioSource.isPlaying)
        {
            GetSpectrumAudioSource();
            MakeFrequencyBands();
            BandBuffer();
            CreateAudioBands();
        }
        else
        {
            // Damp visualizer bands to zero while waiting for audible start
            for (int i = 0; i < 8; i++)
            {
                audioBand[i] = 0f;
                audioBandBuffer[i] = Mathf.Max(0f, audioBandBuffer[i] - Time.deltaTime * 2f);
            }
        }

        // 2. Process Lookahead Stream (powers SpawnerWithAudio obstacle row spawning)
        if (useLookahead && leadAudioSource != null && leadAudioSource.isPlaying)
        {
            GetLeadSpectrum();
            MakeLeadFrequencyBands();
            CreateLeadAudioBands();
            CheckForLeadHighestBand();
        }
        else
        {
            // Fallback: evaluate highestBand from audible stream
            CheckForHighestBand();
        }
    }

    private void GamePaused(object sender, System.EventArgs e)
    {
        if (audioSource != null && audioSource.isPlaying)
            audioSource.Pause();
        if (leadAudioSource != null && leadAudioSource.isPlaying)
            leadAudioSource.Pause();
    }

    public void GameResumed(object sender, System.EventArgs e)
    {
        if (audioSource != null)
            audioSource.UnPause();
        if (leadAudioSource != null)
            leadAudioSource.UnPause();
    }

    private void AudioProfile(float value)
    {
        for (int i = 0; i < 8; i++)
        {
            freqBandHighest[i] = value;
            leadFreqBandHighest[i] = value;
        }
    }

    #region Audible Stream Processing (Visualizers & Lights)

    private void GetSpectrumAudioSource()
    {
        audioSource.GetSpectrumData(samples, 0, FFTWindow.Blackman);
        for (int i = 0; i < samples.Length; i++)
        {
            samples[i] *= sampleMultiplier;
        }
    }

    private void MakeFrequencyBands()
    {
        int count = 0;
        for (int i = 0; i < 8; i++)
        {
            float average = 0;
            int sampleCount = (int)Mathf.Pow(2, i) * 2;
            if (i == 7) sampleCount += 2;

            for (int j = 0; j < sampleCount; j++)
            {
                average += samples[count] * (count + 1);
                count++;
            }
            average /= count;
            freqBands[i] = average * 10f;
        }
    }

    private void BandBuffer()
    {
        for (int g = 0; g < 8; g++)
        {
            if (freqBands[g] > bandBuffer[g])
            {
                bandBuffer[g] = freqBands[g];
                bufferDecrease[g] = .002f;
            }
            if (freqBands[g] < bandBuffer[g])
            {
                bandBuffer[g] -= bufferDecrease[g];
                bufferDecrease[g] *= 1.2f;
            }
        }
    }

    private void CreateAudioBands()
    {
        for (int i = 0; i < 8; i++)
        {
            if (freqBands[i] > freqBandHighest[i])
            {
                freqBandHighest[i] = freqBands[i];
            }
            else
            {
                // Dynamic decay: 0.2% per frame prevents loud sections from muting later quiet sections
                freqBandHighest[i] = Mathf.Max(0.2f, freqBandHighest[i] * 0.998f);
            }

            if (freqBandHighest[i] > 0.0001f)
            {
                float band = freqBands[i] / freqBandHighest[i];
                float buffer = bandBuffer[i] / freqBandHighest[i];
                audioBand[i] = float.IsNaN(band) ? 0f : Mathf.Clamp01(band);
                audioBandBuffer[i] = float.IsNaN(buffer) ? 0f : Mathf.Clamp01(buffer);
            }
            else
            {
                audioBand[i] = 0f;
                audioBandBuffer[i] = 0f;
            }
        }
    }

    private void CheckForHighestBand()
    {
        highestBand = 0f;
        highestBand2 = 0f;
        for (int i = 0; i < 8; i++)
        {
            float band = audioBand[i];
            if (float.IsNaN(band)) band = 0f;

            if (band > highestBand)
            {
                highestBand2 = highestBand;
                highestBand = band;
            }
            else if (band < highestBand && band > highestBand2)
            {
                highestBand2 = band;
            }
        }
    }

    #endregion Audible Stream Processing

    #region Lookahead Stream Processing (Spawner Ahead-of-Time)

    private void GetLeadSpectrum()
    {
        leadAudioSource.GetSpectrumData(leadSamples, 0, FFTWindow.Blackman);
    }

    private void MakeLeadFrequencyBands()
    {
        int count = 0;
        for (int i = 0; i < 8; i++)
        {
            float average = 0;
            int sampleCount = (int)Mathf.Pow(2, i) * 2;
            if (i == 7) sampleCount += 2;

            for (int j = 0; j < sampleCount; j++)
            {
                average += leadSamples[count] * (count + 1);
                count++;
            }
            average /= count;
            leadFreqBands[i] = average * 10f;
        }
    }

    private void CreateLeadAudioBands()
    {
        for (int i = 0; i < 8; i++)
        {
            if (leadFreqBands[i] > leadFreqBandHighest[i])
            {
                leadFreqBandHighest[i] = leadFreqBands[i];
            }
            else
            {
                leadFreqBandHighest[i] = Mathf.Max(0.2f, leadFreqBandHighest[i] * 0.998f);
            }

            if (leadFreqBandHighest[i] > 0.0001f)
            {
                float band = leadFreqBands[i] / leadFreqBandHighest[i];
                leadAudioBand[i] = float.IsNaN(band) ? 0f : Mathf.Clamp01(band);
            }
            else
            {
                leadAudioBand[i] = 0f;
            }
        }
    }

    private void CheckForLeadHighestBand()
    {
        highestBand = 0f;
        highestBand2 = 0f;
        for (int i = 0; i < 8; i++)
        {
            float band = leadAudioBand[i];
            if (float.IsNaN(band)) band = 0f;

            if (band > highestBand)
            {
                highestBand2 = highestBand;
                highestBand = band;
            }
            else if (band < highestBand && band > highestBand2)
            {
                highestBand2 = band;
            }
        }
    }

    #endregion Lookahead Stream Processing
}
