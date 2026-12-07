# Catch Rhythm - Complete Game & Technical Documentation

Catch Rhythm is an audio-reactive 3D rhythm runner game prototype built in Unity 6000.3.28f1 (C#), migrated from 2020.3.36f1 in commit `eeeb38e`. This document summarizes game design, technical architecture, procedural generation, audio processing, and data persistence.

> [!TIP]
> **Modular Documentation Suite**: For focused deep-dive documents, see:
> - [**Documentation Hub & Portal**](INDEX.md)
> - [**System Architecture & Subsystems**](ARCHITECTURE.md)
> - [**Audio Engineering & Synthesis Algorithms**](AUDIO_ENGINEERING.md)
> - [**Game Design Document & Mechanics**](GAME_DESIGN.md)
> - [**API & Component Code Reference**](API_REFERENCE.md)
> - [**Performance & Optimization Guide**](OPTIMIZATION_GUIDE.md)
> - [**Testing & QA Manual**](TESTING_AND_QA.md)
> - [**Completed Roadmap & Deficiencies Audit**](DEFICIENCIES_AND_ROADMAP.md)

---

## Table of Contents

1. [Executive Summary & Concept](#1-executive-summary--concept)
2. [Game Design Document (GDD)](#2-game-design-document-gdd)
   - [Core Game Loop](#core-game-loop)
   - [Player Movement & Controls](#player-movement--controls)
   - [Color & Shape Mechanics](#color--shape-mechanics)
   - [Obstacles & Collectables](#obstacles--collectables)
   - [Combo Streak & Multiplier System](#combo-streak--multiplier-system)
   - [Health, Scoring & Star System](#health-scoring--star-system)
   - [Meta-Economy & Track Store](#meta-economy--track-store)
3. [Technical Architecture](#3-technical-architecture)
   - [System Architecture Diagram](#system-architecture-diagram)
   - [Object Pooling & Zero-Allocation Pipeline](#object-pooling--zero-allocation-pipeline)
   - [Procedural Audio Synthesis](#procedural-audio-synthesis)
   - [Audio Spectrum Analysis Pipeline](#audio-spectrum-analysis-pipeline)
   - [Procedural Beat Spawner Algorithm](#procedural-beat-spawner-algorithm)
   - [Game State Management](#game-state-management)
   - [Data Persistence & Encryption](#data-persistence--encryption)
   - [ScriptableObject Data Architecture](#scriptableobject-data-architecture)
   - [Audio-Reactive Visualizers & Shaders](#audio-reactive-visualizers--shaders)
4. [User Interface & Scene Flow](#4-user-interface--scene-flow)
   - [Scene Hierarchy](#scene-hierarchy)
   - [Menu UI Systems & Song Search](#menu-ui-systems--song-search)
   - [Gameplay HUD, Combos & Settings Modals](#gameplay-hud-combos--settings-modals)
5. [Game Balance & Mathematical Formulas](#5-game-balance--mathematical-formulas)
6. [Asset Catalog & File Hierarchy](#6-asset-catalog--file-hierarchy)
7. [Developer & Build Guide](#7-developer--build-guide)

---

## 1. Executive Summary & Concept

- **Title**: Catch Rhythm
- **Genre**: Audio-Reactive 3D Rhythm Runner / Hypercasual
- **Platform Status**: Windows PC project; Android release profile is decided but unverified. iOS deployment floor is 15.0 in project settings; release/device validation is pending.
- **Engine**: Unity 6000.3.28f1 (C# / .NET)
- **Visual Style**: Minimalist Neon / Low-Poly Cyberpunk with emissive toon-shaded materials and real-time audio visualizer geometry.
- **High Concept**: A fast-paced runner where the music literally constructs the road. Rather than using pre-baked beatmaps, an onboard Fast Fourier Transform (FFT) analyzer reads any audio track in real time to generate obstacle gates, pulsating visualizers, and rhythmic color-shifting waves.

---

## 2. Game Design Document (GDD)

### Core Game Loop

```mermaid
flowchart TD
    A[Main Menu: Track Selection] --> B[Load Song & Initialize Level]
    B --> C[Real-Time FFT Audio Analysis]
    C --> D[Peak Detected in Frequency Bands]
    D --> E[Spawn Obstacle Formation Matching Rhythm]
    E --> F[Player Navigates Across 5 Lanes]
    F -->|Collect Match Color| G[Gain Score & Trigger FX]
    F -->|Hit Opposing Color| H[Lose HP & Trigger Screen Shake/FX]
    F -->|Pass Through Color Gate| I[Shift Mesh Shape & Color Theme]
    G --> J{Song Finished?}
    H --> K{HP <= 0?}
    K -->|Yes| L[Game Over: Results Screen]
    K -->|No| F
    I --> F
    J -->|No| C
    J -->|Yes| M[End Crystal Spawn & Finish Line]
    M --> N[Win: Tally Stars, High Score & Convert Crystals]
    L --> O[Save Data & Return to Menu]
    N --> O
```

### Player Movement & Controls

The player character remains stationary along the Z-axis, while the track elements and obstacles translate along the negative Z-axis toward the camera (`moveSpeed = -30 units/sec`).

- **Lane Layout**: 5 discrete visual lanes horizontally bounded between `X = -3.0` and `X = +3.0`.
- **Keyboard Input**:
  - `Left Arrow`: Moves left (`keyboardSpeed = 10 units/sec`).
  - `Right Arrow`: Moves right (`keyboardSpeed = 10 units/sec`).
- **Touch Input**:
  - Horizontal drag delta (`Input.GetTouch(0).deltaPosition.x * touchSpeed`).
- **Boundary Clamping**:
  - Clamps player X coordinate strictly to `[-2.99, +2.99]` to prevent clipping outside the visual track.

### Color & Shape Mechanics

The game uses paired visual states: an active **Player Color & Shape** and an opposing **Anti-Color**.

1. **Colors (`EColor`)**:
   - `blue`, `purple`, `red`, `yellow`.
2. **Shapes (`EShape`)**:
   - `cube`, `triangle`, `hexagon`, `pentagon`.
3. **Color-Changing Gates (`ChangeColorObs`)**:
   - Spawns at regular intervals (default: every 15 seconds).
   - Modifies player mesh, trail particles (`backParticle`), collection particles (`collectParticle`), and background visualizer meshes.
   - Assigns a new random color and shape different from the current ones, recalculating the opposing anti-color.

### Obstacles & Collectables

| Element | Type / Enum | Effect on Collision | Trigger / Visuals |
|---|---|---|---|
| **Matching Obstacle** | `Obstacle` (`normal`) | Awards base points ($\times \text{multiplier}$), extends combo | Matching player color, emissive material, collect particle burst |
| **Score Multiplier** | `Obstacle` (`multiplier`) | Multiplies current score by $2\text{x}$ or $3\text{x}$ | Pulsing $2\text{x}/3\text{x}$ icon, score popup |
| **Chance Roulette** | `Obstacle` (`chance`) | $50\%$ chance $+50$ bonus points; $50\%$ chance $-1\text{ HP}$ damage | Glowing question mark |
| **Score Plus** | `Obstacle` (`plus`) | Awards $+10$ or $+20$ flat score | Floating $+$ sign |
| **Score Minus** | `Obstacle` (`minus`) | Deducts $-10$ or $-20$ points (clamped to 0) | Floating $-$ sign |
| **Score Divide** | `Obstacle` (`divide`) | Halves current score ($\lfloor \text{Score} / 2 \rfloor$) | Floating $\div$ sign |
| **Anti-Color Obstacle** | `Obstacle` (`mismatched`) | Deducts 1 HP (`GameManager.TakeDamage()`), breaks combo | Contrasting anti-color material, error SFX, camera shake |
| **Color Gate** | `ChangeColorObs` | Shifts active color, shape, particle hues | Gate arch prefab spanning all lanes |
| **Crystal** | `Cristal` | Awards score & permanent crystal currency | Rotating diamond mesh spawned along track and post-song |
| **Finish Trigger** | `EndGame` | Triggers level victory (`GameManager.Win()`) | Invisible finish trigger placed after the song ends |

### Combo Streak & Multiplier System

Collecting matching obstacles without taking damage builds an escalating combo streak managed by `GameManager.cs` and displayed via `ComboTextUI.cs`:

- **Tier 1 (0–9 Streak)**: $1\text{x}$ Multiplier (`#FFFFFF` White).
- **Tier 2 (10–24 Streak)**: $2\text{x}$ Multiplier (`#00E5FF` Neon Cyan) with milestone chime.
- **Tier 3 (25–49 Streak)**: $3\text{x}$ Multiplier (`#D500F9` Electric Magenta) with milestone chime.
- **Tier 4 (50+ Streak)**: $4\text{x}$ Multiplier (`#FFD700` Radiant Gold) with milestone chime and heavy pulse.
- **Combo Loss**: Colliding with an opposing anti-color obstacle resets the combo; `ComboTextUI` displays `COMBO LOST` when the previous combo was at least five.
- **Max Combo**: Tracked throughout the song and presented on the victory / game over results screen (`ScorePanel.cs`).

### Health, Scoring & Star System

- **Player HP**: Default is `2 HP`. Colliding with mismatched obstacles decrements HP. Reaching 0 HP halts gameplay and triggers Game Over.
- **Dynamic Star Goals**:
  Score targets are calculated dynamically based on song duration ($T$ in seconds):
  $$\text{maxGoal} = \lfloor T \times 15 \rfloor$$
  $$\text{Goal}_{\text{1-Star}} = \lfloor \text{maxGoal} \times 0.40 \rfloor$$
  $$\text{Goal}_{\text{2-Star}} = \lfloor \text{maxGoal} \times 0.60 \rfloor$$
  $$\text{Goal}_{\text{3-Star}} = \text{maxGoal}$$
- **Star Rating (`GetScoreStar`)**:
  - Score $\ge \text{Goal}_{\text{3-Star}}$: 3 Stars
  - Score $\ge \text{Goal}_{\text{2-Star}}$: 2 Stars
  - Score $\ge \text{Goal}_{\text{1-Star}}$: 1 Star
  - Score $< \text{Goal}_{\text{1-Star}}$: 0 Stars

### Meta-Economy & Track Store

- **Currency (Crystals)**:
  - Base earnings at song completion:
    $$\text{Bonus Crystals} = \lfloor \text{Final Score} / \text{scoreToCristalDivider} \rfloor = \lfloor \text{Score} / 10 \rfloor$$
  - In addition, an end-of-track crystal pickup provides bonus crystal rewards:
    $$\text{Track Crystal Value} = \lfloor T \times 0.375 \rfloor$$
- **Track Pricing**:
  $$\text{Track Unlock Cost} = \lfloor T \times 4 \rfloor$$
- **Persistence**:
  - High score per song.
  - Earned stars per song (tracked globally and individually).
  - Track unlock status (`canPlay`).
  - Total crystal wallet balance.

---

## 3. Technical Architecture

### System Architecture Diagram

```mermaid
classDiagram
    class GameManager {
        +static GameManager instance
        +EGameState gameState
        +EColor spawnColorType
        +EColor antiColorType
        +EShape spawnShapeType
        +int score
        +int health
        +int comboStreak
        +int maxCombo
        +int scoreMultiplier
        +AddScore(int, bool, bool)
        +TakeDamage(int)
        +Win()
        +GameOver()
        +ChangePlayerTheme()
        +ChangeGameTheme()
    }

    class AudioPeer {
        +static AudioPeer instance
        -AudioSource audioSource
        -float[] samples
        -float[] freqBands
        -float[] bandBuffer
        +float[] audioBand
        +float[] audioBandBuffer
        +float highestBand
        +float highestBand2
        -MakeFrequencyBands()
        -BandBuffer()
        -CreateAudioBands()
    }

    class ObjectPooler {
        +static ObjectPooler Instance
        -Dictionary poolDictionary
        +SpawnFromPool(GameObject, Vector3, Quaternion, Transform) GameObject
        +ReturnToPool(GameObject)
    }

    class SoundFeedback {
        +static SoundFeedback Instance
        +PlayCollect(AudioClip)
        +PlayDamage()
        +PlayGatePass()
        +PlayUIClick()
        +PlayGameOver()
        +PlayVictory()
    }

    class SpawnerWithAudio {
        -AudioPeer audioPeer
        +GameObject obsPrefab
        +Material goodMat
        +Material badMat
        -int obsIndex
        +SpawnCube()
    }

    class PlayerMovement {
        +float keyboardSpeed
        +float touchSpeed
        -Update()
    }

    class CameraShake {
        +static CameraShake instance
        +float Trauma
    }

    class DataPersistenceManager {
        +static DataPersistenceManager instance
        -GameData gameData
        -FileDataHandler fileDataHandler
        +SaveGame()
        +LoadGame()
    }

    GameManager --> AudioPeer : listens / controls
    GameManager --> SpawnerWithAudio : controls spawning params
    GameManager --> SoundFeedback : invokes procedural SFX
    GameManager --> CameraShake : triggers trauma
    SpawnerWithAudio --> ObjectPooler : recycles obstacle rows
    SpawnerWithAudio --> AudioPeer : reads highest bands
    DataPersistenceManager --> FileDataHandler : disk IO
```

### Object Pooling & Zero-Allocation Pipeline

Implemented in [`ObjectPooler.cs`](file:///C:/Orca/catch-rhythm/Assets/Scripts/Base Scripts/ObjectPooler.cs) and [`DestroyYourselfWithTag.cs`](file:///C:/Orca/catch-rhythm/Assets/Scripts/Base Scripts/DestroyYourselfWithTag.cs):
- Reuses obstacle row instances after first-use creation; the pool does not pre-instantiate a fixed number at scene launch.
- Rather than invoking `Destroy()`, off-screen obstacles deactivate and re-enter the pool queue, achieving zero-allocation runtime performance during active gameplay.

### Procedural Audio Synthesis

Implemented in [`SoundFeedback.cs`](file:///C:/Orca/catch-rhythm/Assets/Scripts/Audio/SoundFeedback.cs):
- Solves missing external audio dependencies by procedurally generating 16-bit uncompressed PCM waveforms via `AudioClip.Create()`.
- Algorithmic synthesis produces damage down-chirps, gate morph sci-fi warps, ascending victory fanfares ($C_5 \to C_6$), minor game over dissonance, crystalline combo chimes, and transient UI clicks directly in C#.

### Audio Spectrum Analysis Pipeline

Audio analysis is implemented in [`AudioPeer.cs`](file:///C:/Orca/catch-rhythm/Assets/Scripts/Audio/AudioPeer.cs).

1. **Spectrum Sampling**:
   `audioSource.GetSpectrumData(samples, 0, FFTWindow.Blackman)` extracts 512 discrete frequency bands from the active audio channel.
2. **Frequency Sub-Banding (8 Bands)**:
   The 512 samples are mapped into 8 logarithmic perceptual frequency ranges based on a 44,100 Hz sampling rate ($\approx 43\text{ Hz}$ per bin):
   - **Band 0 (Sub-Bass)**: 2 samples ($0 - 86\text{ Hz}$)
   - **Band 1 (Bass)**: 4 samples ($87 - 258\text{ Hz}$)
   - **Band 2 (Low Mid)**: 8 samples ($259 - 602\text{ Hz}$)
   - **Band 3 (Mid)**: 16 samples ($603 - 1,290\text{ Hz}$)
   - **Band 4 (High Mid)**: 32 samples ($1,291 - 2,666\text{ Hz}$)
   - **Band 5 (Presence)**: 64 samples ($2,667 - 5,418\text{ Hz}$)
   - **Band 6 (Brilliance)**: 128 samples ($5,419 - 10,922\text{ Hz}$)
   - **Band 7 (Air)**: 258 samples ($10,923 - 21,930\text{ Hz}$)
3. **Buffering & Smoothing**:
   To prevent erratic jitter, each band maintains a decay buffer:
   $$\text{If } \text{Band}_i > \text{Buffer}_i \implies \text{Buffer}_i = \text{Band}_i, \quad \text{bufferDecrease}_i = 0.002$$
   $$\text{If } \text{Band}_i < \text{Buffer}_i \implies \text{Buffer}_i = \text{Buffer}_i - \text{bufferDecrease}_i, \quad \text{bufferDecrease}_i = \text{bufferDecrease}_i \times 1.2$$
4. **Dynamic Normalization**:
   `freqBandHighest[i]` tracks the historical maximum of each band to normalize values strictly to $[0.0, 1.0]$.
5. **Peak Extraction**:
   Computes the highest and second highest current normalized bands (`highestBand` and `highestBand2`) every frame.

### Procedural Beat Spawner Algorithm

Located in [`SpawnerWithAudio.cs`](file:///C:/Orca/catch-rhythm/Assets/Scripts/Audio/SpawnerWithAudio.cs):

```csharp
if (audioPeer.highestBand > 0.65f && audioPeer.highestBand2 > 0.45f && canSpawn)
{
    // 1. Instantiate obstacle row at Z = player.z + spawnDistance (92.85 units)
    // 2. Select matching 'good' lane index (80% probability to step +/- 1 lane from previous)
    // 3. Mark selected lane child as "good" (matching player color & material)
    // 4. Mark remaining lanes as "bad" (anti-color material)
    // 5. Trigger spawn cooldown (spawnDelay, dynamically decreases over time)
}
```

- **Dynamic Difficulty Ramping**:
  `GameManager.DecreaseTheSpawnDelay()` runs every 15–30 seconds, decreasing `spawnDelay` by `0.0125s` until reaching `theLowestSpawnDelay = 0.299s`.

### Game State Management

- Controlled by [`GameManager.cs`](file:///C:/Orca/catch-rhythm/Assets/Scripts/Base Scripts/GameManager.cs) using `EGameState`:
  - `play`: Normal runtime execution, time scale = 1.0.
  - `pause`: Time scale = 0, audio paused, pause panel active.
  - `gameover`: Triggered on HP depletion. Triggers save and score callback.
  - `win`: Triggered upon reaching the track finish line.
- Decoupled C# Actions and Event Handlers notify UI components:
  - `event EventHandler OnGamePaused`
  - `event EventHandler OnGameResumed`
  - `event Action<int> OnScoreChanged`
  - `event Action<int> OnHpChanged`
  - `event Action<int> OnGameFinished`

### Data Persistence & Encryption

Implemented via [`DataPersistenceManager.cs`](file:///C:/Orca/catch-rhythm/Assets/Scripts/DataPersistence/DataPersistenceManager.cs) and [`FileDataHandler.cs`](file:///C:/Orca/catch-rhythm/Assets/Scripts/DataPersistence/FileDataHandler.cs):

- **Data File**: JSON serialized format saved to `Application.persistentDataPath/data.game`.
- **Encryption**: Optional XOR symmetric cipher with key `"word"`.
- **Saved Data Model (`GameData`)**:
  - `int stars`: Total cumulative earned stars.
  - `int cristal`: Player crystal wallet balance (starts with 250 default).
  - `List<SerializableMusic> musics`:
    - `int id`: Track index.
    - `int score`: Highest recorded score.
    - `int star`: Best star rating achieved (0 to 3).
    - `bool canPlay`: Unlock flag.

### ScriptableObject Data Architecture

The project relies heavily on Unity ScriptableObjects stored in `Assets/ScriptableObjects/Resources/` for configuration:

- `MusicSO`: Represents an individual audio track (metadata, `AudioClip`, album cover sprite, score, star count, unlock price, `canPlay` flag).
- `MusicListSO`: Master registry holding all 89 `MusicSO` track objects.
- `GameplaySettingsSO`: Game tuning profile (`spawnDelay`, `obsValue`, `changeColorTime`, `cristalValue`, etc.).
- `MaterialsSO`: Color palette material lookup table indexed by `EColor`.
- `MeshListSO`: 3D player mesh lookup table indexed by `EShape`.
- `PrefabListSO`: Obstacle and visualizer prefab templates.

### Audio-Reactive Visualizers & Shaders

1. **Geometry Pulsing (`AudioCube.cs` & `AudioCubeScale.cs`)**:
   Reads `audioPeer.audioBandBuffer[band]`. Dynamically scales transform Y height:
   $$Y_{\text{scale}} = (\text{AudioBandBuffer} \times 15.0) + \text{startScale}$$
2. **Dynamic Emission**:
   Modulates material `_EmissionColor` on Toony Colors shaders based on audio intensity:
   $$\text{Emission RGB} = \text{AudioBandBuffer} / 1.5$$
3. **Background Theming (`BackgroundColorChanger.cs`)**:
   Synchronizes background visualizer cube meshes and colors to match the active player shape and color whenever a color gate is crossed.

---

## 4. User Interface & Scene Flow

### Scene Hierarchy

The project defines two scenes registered in `EditorBuildSettings.asset`:
1. `Assets/Scenes/Menu.unity` (Build Index 0)
2. `Assets/Scenes/Gameplay.unity` (Build Index 1)

### Menu UI Systems & Song Search

- **Track Selection ScrollView**:
  Dynamically instantiates `MusicButton_PrefabSO` entries for each song in `MusicListSO`.
  - Displays song title, artist, duration, high score, and earned stars.
  - Shows locked/unlocked state with purchase button showing crystal cost.
- **Song Search Filter (`SongSearchUI.cs`)**:
  Live search bar that filters the registered music list by title and artist in real time.
- **Purchase Confirmation Dialog (`PurchaseConfirmationUI.cs`)**:
  Modal prompt that prevents accidental crystal spending by confirming track purchases.
- **Settings Modal Dialog (`SettingsModalUI.cs`)**:
  Configures Music Volume, SFX Volume, and Touch Sensitivity with instant audio and input updates.
- **Random Play Button**:
  Picks a random unlocked song from the library and immediately launches into `Gameplay.unity`.
- **Currency Displays**:
  Header panel showing real-time crystal wallet balance and total collected stars.

### Gameplay HUD, Combos & Settings Modals

- **Combo Streak Overlay (`ComboTextUI.cs`)**:
  Dynamic neon indicator displaying hit streak and multiplier tiers ($1\text{x}$ to $4\text{x}$). Triggers milestone audio chimes and red combo break alerts.
- **Damage Vignette (`DamageVignetteUI.cs`)**:
  Fullscreen red overlay flashing upon damage and pulsing a rhythmic heartbeat when reduced to $1\text{ HP}$.
- **Score Text (`ScoreTextUI.cs`)**:
  Dynamic score counter featuring responsive punch scale bounce tweening upon point updates.
- **Progress Slider (`ProgressSlider.cs`)**:
  Fills continuously from 0 to 1 relative to `GameManager.GetMaxGoal()`. Features milestone markers at 40%, 60%, and 100% indicating star unlocks.
- **HP Panel (`HpPanel.cs`)**:
  Renders active player health hearts. Updates on `OnHpChanged`.
- **Pause Panel (`PausePanel.cs`)**:
  In-game overlay providing Resume, Restart, Settings, and Exit to Menu actions.
- **Result Panel (`ScorePanel.cs`)**:
  Presented on Win or Game Over, displaying final score, earned stars, crystals gathered, and `MAX COMBO` achieved.

---

## 5. Game Balance & Mathematical Formulas

| Parameter | Default Value | Script / Source | Purpose |
|---|---|---|---|
| Track Obstacle Translation Speed | `-30.0 units/sec` | `Move.cs` | Controls pace of oncoming obstacle waves |
| Player Lateral Movement Speed | `10.0 units/sec` | `PlayerMovement.cs` | Keyboard strafe responsiveness |
| Lane X Bounds | `[-3.0, +3.0]` | `PlayerMovement.cs` | Width of the runner track |
| Initial Spawn Delay | `0.399 sec` | `GameplaySettingsSO` | Cooldown between obstacle row instantiations |
| Lowest Spawn Delay Limit | `0.299 sec` | `GameplaySettingsSO` | Maximum obstacle density cap |
| Spawn Delay Decay Step | `-0.0125 sec` | `GameplaySettingsSO` | Difficulty escalation per interval |
| Spawn Delay Decay Interval | `30.0 sec` | `GameManager.cs` | Time between difficulty escalations |
| Color / Shape Change Interval | `15.0 sec` | `GameManager.cs` | Periodicity of color gate encounters |
| Spawn Ahead Distance | `92.85 units` | `GameManager.cs` | Forward Z offset where obstacles appear |
| Starting Player Health | `2 HP` | `GameManager.cs` | Mistakes allowed before game over |
| Base Obstacle Point Value | `4 pts` | `GameplaySettingsSO` | Score awarded per matching obstacle |
| Max Goal Target Formula | $\text{Song Duration} \times 15$ | `GameManager.cs` | 100% 3-star score threshold |
| Star 1 Threshold Formula | $40\%$ of Max Goal | `GameManager.cs` | 1-star threshold |
| Star 2 Threshold Formula | $60\%$ of Max Goal | `GameManager.cs` | 2-star threshold |
| End Track Crystal Formula | $\text{Song Duration} \times 0.375$ | `GameManager.cs` | Crystals awarded upon song completion |
| Score-to-Crystal Divider | $10$ | `GameplaySettingsSO` | 1 crystal awarded per 10 points scored |
| Song Unlock Cost Formula | $\text{Song Duration} \times 4$ | `Menu.cs` | Crystal cost to permanently unlock track |

---

## 6. Asset Catalog & File Hierarchy

```
catch-rhythm/
├── Assets/
│   ├── Animations/               # Animation clips & controllers (animeGirl.controller)
│   ├── Materials/                # Palette materials (blue, purple, red, yellow) & toon shaders
│   ├── Models/                   # 3D meshes for shapes (cube, triangle, hex, pentagon, crystals)
│   ├── Musics/                   # 50 WAV and 40 MP3 music files
│   ├── Packages/                 # Vendored third-party assets
│   │   ├── Shader/JMO Assets/    # Toony Colors Free v2.0 toon shader suite
│   │   ├── Text/TextMesh Pro/    # Font assets, glyphs, and shaders
│   │   └── VFX/SimpleFX/         # Particle effect prefabs & textures
│   ├── Prefabs/                  # Prefab definitions for obstacles, gates, visualizers, UI
│   ├── Resources/ & ScriptableObjects/Resources/
│   │   ├── MaterialsSO.asset     # Color mapping configuration
│   │   ├── MusicListSO.asset     # Song list registry
│   │   ├── Normal_GameplaySettingsSO.asset # Core gameplay tuning parameters
│   │   ├── Player_MeshListSO.asset         # Player shape meshes
│   │   └── Obstacle_PrefabListSO.asset     # Obstacle variants
│   ├── Scenes/
│   │   ├── Menu.unity            # Track selector, shop, and entry point
│   │   └── Gameplay.unity        # Main rhythm game scene
│   ├── Scripts/
│   │   ├── Audio/                # FFT analyzer, audio peer, audio spawner, visualizer scales
│   │   ├── Base Scripts/         # GameManager, Move, Destroy, Tags, SceneList
│   │   ├── Collectable/          # Obstacle, Cristal, CristalSpawner
│   │   ├── Color/                # BackgroundColorChanger, ChangeColorObs
│   │   ├── DataPersistence/      # JSON persistence manager & XOR file handler
│   │   ├── Enums/                # EColor, EShape, EObstacle, EGameState
│   │   ├── Player/               # Movement, color tracking, follower camera
│   │   ├── SO/                   # ScriptableObject class definitions
│   │   └── UI/                   # Menu, Hud, panels, sliders, buttons
│   ├── Sounds/                   # SFX (collectSound.wav, chosenOne.wav) & license.pdf
│   └── VFX/                      # Collection bursts, fireworks, trails
├── Packages/
│   └── manifest.json             # Unity packages; UGUI 2.0.0 provides UGUI and TextMeshPro
├── ProjectSettings/              # Project settings & build indices
└── README.md                     # High-level repository overview
```

---

## 7. Developer & Build Guide

### Environment Setup
1. **Unity Version**: Install **Unity 6000.3.28f1** via Unity Hub.
2. **Project Open**:
   - Add the project root in Unity Hub and select `6000.3.28f1`.
   - Initial import duration depends on the machine and Unity's import work; it has not been benchmarked here.
3. **Target Platforms**:
   - **PC Standalone**: Windows x86_64.
   - **Android release profile (decided, unverified)**: min API 25, target API 34, IL2CPP, ARM64 only. No Android build has been produced; install Android Build Support and validate the profile before claiming platform support. The project iOS deployment floor is 15.0; device/build validation is pending.

### Adding New Songs
To add a new audio track to the game:
1. Place the `.wav` audio file in `Assets/Musics/` using the naming pattern:
   `{id}-{SongName}-{ArtistName}.wav` (e.g., `90-CosmicDrift-VOiD1.wav`).
2. Create a new `MusicSO` asset in `Assets/ScriptableObjects/Musics/`.
3. Assign the audio clip, album art sprite, artist name, and ID.
4. Add the new `MusicSO` reference to `Assets/ScriptableObjects/Resources/MusicListSO.asset`.

### Known Limitations & Roadmap for Production
- **Object Pooling**: Obstacles and visualizer cubes are instantiated and destroyed at runtime via `Instantiate`/`Destroy`. Implementing an object pool (`ObjectPool<GameObject>`) would significantly improve mobile frame pacing and eliminate garbage collection pauses.
- **Audio Verification**: The 50 WAV importer metadata files are configured for Vorbis streaming. MP3 settings, build size, and runtime memory impact remain unverified; no compression benchmark is claimed.
- **Audio Timing Verification**: The project has a dual-stream lookahead implementation. Runtime beat alignment has not been measured, so this document makes no exact-synchronization claim.
