# Catch Rhythm - Audio Engineering & Analysis Deep Dive

This document details the audio processing pipeline, mathematical frequency decomposition, procedural beat detection, procedural sound effect synthesis, and asset optimization strategies used in Catch Rhythm.

---

## 1. Fast Fourier Transform (FFT) Pipeline

Catch Rhythm uses Unity's `AudioSource.GetSpectrumData()` to analyze audio in real time. The project migrated from Unity `2020.3.36f1` to `6000.3.28f1` in commit `eeeb38e`.

```mermaid
flowchart LR
    A[AudioSource.clip] -->|Play| B[AudioSource Buffer]
    B -->|GetSpectrumData| C[512 FFT Samples (Blackman Window)]
    C -->|Decomposition| D[8 Frequency Bands]
    D -->|Smoothing Physics| E[8 Audio Band Buffers]
    E -->|Normalized against Highest| F[Normalized Bands 0.0 - 1.0]
    F -->|Peak Evaluation| G[Highest Band Trigger]
```

### 1.1 Sample Configuration
- **Sample Window Size**: $N = 512$ samples.
- **FFT Window Function**: `FFTWindow.Blackman`. The Blackman window significantly reduces spectral leakage compared to Rectangular or Hann windows, isolating transient beats with high frequency resolution.
- **Sample Rate**: $F_s = 44,100\text{ Hz}$.
- **Frequency Resolution per Bin**:
  $$\Delta f = \frac{F_s}{N} = \frac{44100}{512} \approx 86.13\text{ Hz}$$
- **Nyquist Frequency**: $F_{\text{max}} = \frac{F_s}{2} = 22,050\text{ Hz}$.

---

## 2. 8-Band Frequency Decomposition

The 512 spectrum samples are grouped into 8 frequency bands (`freqBands[0]` through `freqBands[7]`):

| Band Index | Sample Count | Frequency Bin Range | Frequency Span (Approx.) | Musical Spectrum Range |
|---|---|---|---|---|
| **Band 0** | 2 bins | $0 - 1$ | $0\text{ Hz} - 172\text{ Hz}$ | Sub-bass & Bass kick drum |
| **Band 1** | 4 bins | $2 - 5$ | $172\text{ Hz} - 517\text{ Hz}$ | Bass guitar, low rhythm synths |
| **Band 2** | 8 bins | $6 - 13$ | $517\text{ Hz} - 1,206\text{ Hz}$ | Mid-range, snare body, vocal fund. |
| **Band 3** | 16 bins | $14 - 29$ | $1,206\text{ Hz} - 2,584\text{ Hz}$ | Upper mid-range, synth leads |
| **Band 4** | 32 bins | $30 - 61$ | $2,584\text{ Hz} - 5,340\text{ Hz}$ | Presence, percussion transients |
| **Band 5** | 64 bins | $62 - 125$ | $5,340\text{ Hz} - 10,852\text{ Hz}$ | High frequencies, hi-hats |
| **Band 6** | 128 bins | $126 - 253$ | $10,852\text{ Hz} - 21,877\text{ Hz}$ | Shimmer, cymbal sizzle |
| **Band 7** | 256 bins | $254 - 509$ | $21,877\text{ Hz} - 43,840\text{ Hz}$ | Ultra-high harmonics & air |

### Mathematical Formula for Band Energy
For band $b$ spanning sample indices from $s_{\text{start}}$ to $s_{\text{end}}$:
$$\text{freqBands}[b] = 10 \times \frac{\sum_{i=s_{\text{start}}}^{s_{\text{end}}} (\text{samples}[i] \times (i + 1))}{\text{count}}$$

Multiplying by $(i + 1)$ introduces high-frequency pre-emphasis, preventing high treble bands from being overshadowed by the naturally larger physical energy of low-frequency bass waves.

---

## 3. Buffer Decay Physics & Normalization

To prevent flickering in visualizers and spastic spawning, `AudioPeer.cs` implements an asymmetric buffer decay physics model:

```
Energy
  ▲
  │       ▲ Instant Rise
  │      ╱│
  │     ╱ │
  │    ╱  │
  │   ╱   │╲  Gradual Exponential Decay
  │  ╱    │ ╲  (bufferDecrease *= 1.2)
  │ ╱     │  ╲
  └─┴─────┴───┴────────────────────────► Time
```

### Decay Logic:
1. If current frequency band is greater than buffer:
   $$\text{bandBuffer}[b] = \text{freqBand}[b]$$
   $$\text{bufferDecrease}[b] = 0.002$$
2. If current frequency band is lower than buffer:
   $$\text{bandBuffer}[b] -= \text{bufferDecrease}[b]$$
   $$\text{bufferDecrease}[b] \times= 1.2$$

### Dynamic Peak Decay:
Historically, `freqBandHighest[b]` only expanded upward, causing the game to become insensitive to beats after a loud chorus. The updated architecture applies a continuous dynamic decay:
$$\text{freqBandHighest}[b] = \max(0.2, \text{freqBandHighest}[b] \times 0.998)$$

Normalized bands are then clamped cleanly:
$$\text{audioBandBuffer}[b] = \text{Clamp01}\left(\frac{\text{bandBuffer}[b]}{\text{freqBandHighest}[b]}\right)$$

---

## 4. Spawner Timing & Dual-Stream Lookahead Pipeline

Obstacles are instantiated at a fixed forward offset $Z = 92.85\text{ units}$ and travel toward the player at a constant velocity of $V = -30.0\text{ units/sec}$.

### Travel Time Formula:
$$\Delta t_{\text{travel}} = \frac{Z_{\text{spawn}}}{V_{\text{speed}}} = \frac{92.85\text{ units}}{30.0\text{ units/sec}} \approx 3.095\text{ seconds}$$

### Dual-Stream Beat-to-Player Synchronization Architecture:
Catch Rhythm implements a high-precision dual-stream audio lookahead architecture in [`AudioPeer.cs`](file:///C:/Orca/catch-rhythm/Assets/Scripts/Audio/AudioPeer.cs) and [`MusicController.cs`](file:///C:/Orca/catch-rhythm/Assets/Scripts/Audio/MusicController.cs):

```mermaid
sequenceDiagram
    autonumber
    participant Scene as Scene Launch (t = 0.0s)
    participant Lead as Inaudible Lookahead Stream (AudioPeer.leadAudioSource)
    participant Spawner as SpawnerWithAudio
    participant Road as Obstacle Translation (Move.cs)
    participant Audible as Audible Music Stream (AudioPeer.audioSource)
    participant Player as Player Hit Zone (Z = 0)

    Scene->>Lead: Starts playback immediately at t = 0.0s (Inaudible, 3D rolloff)
    Lead->>Spawner: FFT Peak detected at song timestamp T
    Spawner->>Road: Spawns obstacle row at Z = 92.85 units
    Road->>Road: Translates toward player at -30 units/sec (takes 3.095s)
    Scene->>Audible: Starts playback at t = 3.095s (MusicController.startDelay)
    Audible->>Audible: Plays song timestamp T at physical time t = 3.095s + T
    Road->>Player: Obstacle arrives at Z = 0 at physical time t = 3.095s + T
    Note over Audible,Player: Timing is intended to align; runtime accuracy is not measured here.
```

1. **Lookahead Stream (`leadAudioSource`)**:
   - Initialized at scene launch ($t = 0$). Placed on a child object at $Y = 10,000$ with $100\%$ 3D spatial attenuation so it is completely silent to the `AudioListener`.
   - Reads spectrum data at full fidelity and triggers `SpawnerWithAudio` $3.095$ seconds ahead of audible playback.
2. **Audible Stream (`audioSource`)**:
   - Begins playback after `startDelay = 3.095s` via `MusicController.cs`.
   - Powers audio-reactive visualizers (`AudioCube.cs`, `LightOnAudio.cs`) and HUD punch scales so lights bounce to what the player is hearing right now.
3. **Synchronicity Outcome**:
   - The lead and audible streams use the configured lookahead delay; runtime beat-to-collision accuracy has not been measured here.

---

## 5. Sound Feedback (`SoundFeedback.cs`)

`SoundFeedback` provides optional clip overrides and generates procedural clips when those overrides are absent. Its public playback methods are `PlayCollect`, `PlayDamage`, `PlayGatePass`, `PlayUIClick`, `PlayGameOver`, and `PlayVictory`; generated sound details are implementation-specific.

### 5.1 Sample Rate & Buffer Setup
All clips are synthesized at $44,100\text{ Hz}$ mono using single-precision floating-point PCM buffers (`float[]` mapped to $[-1.0f, +1.0f]$).

### 5.2 Procedural Audio Generation

Procedural clips are generated by private helpers in `SoundFeedback.cs`. The class does not expose separate combo milestone playback methods.

---

## 6. Asset Compression & Memory Specifications

The bundled music collection in `Assets/Musics/` contains 50 `.wav` and 40 `.mp3` files. The 50 WAV importer metadata files use Vorbis streaming settings; MP3 settings and end-to-end playback/build behavior are not verified here.

### Active Production Import Configuration (`.meta` Parity)

The 50 WAV `.meta` files have Vorbis streaming specifications. `Assets/Editor/AudioOptimizer.cs` updates default sample settings, including `preloadAudioData` on `AudioImporterSampleSettings`:

| Property | Value | Rationale & Impact |
|---|---|---|
| **Audio Format** | **Vorbis** (`compressionFormat: 1`) | Reduces build asset size by $85\text{–}90\%$ |
| **Quality** | **$70\%$** (`quality: 0.7`) | High fidelity transparency on headphones and mobile speakers |
| **Load Type** | **Streaming** (`loadType: 2`) | Configured in importer metadata; runtime memory impact is not benchmarked |
| **Preload Audio Data** | **Disabled** (`preloadAudioData: 0`) | Configured in sample settings; runtime impact is not benchmarked |
| **Load In Background** | **Enabled** (`loadInBackground: 1`) | Prevents main thread blocking |
| **3D Spatialization** | **Disabled** (`3D: 0`) | Stereo 2D playback, eliminates spatial audio compute overhead |
