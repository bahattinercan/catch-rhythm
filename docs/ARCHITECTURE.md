# Catch Rhythm - Architecture & System Design

This document describes the software architecture, design patterns, lifecycle workflows, and subsystem interactions of Catch Rhythm.

---

## 1. High-Level Architectural Patterns

Catch Rhythm is built around five key structural design patterns:

1. **Singleton Service Pattern**: Central managers (`GameManager`, `AudioPeer`, `SoundFeedback`, `ObjectPooler`, `DataPersistenceManager`) expose a statically accessible `instance` property for decoupled cross-system coordination.
2. **Object Pooling Pattern**: High-frequency gameplay entities (obstacle rows, cubes) are pre-allocated and recycled via `ObjectPooler` rather than invoking Unity's expensive `Object.Instantiate()` and `Object.Destroy()`.
3. **Non-Invasive Runtime UI Injection**: UI enhancements (`DamageVignetteUI`, `ComboTextUI`, `SettingsModalUI`, `PurchaseConfirmationUI`, `SongSearchUI`) dynamically discover or create their canvas elements in memory. This eliminates modifications to binary Unity scene files (`Menu.unity`, `Gameplay.unity`), avoiding scene GUID corruption and merge conflicts.
4. **Data-Driven Configuration (ScriptableObjects)**: Game balance, materials, mesh registries, and music metadata reside in ScriptableObjects under `Resources/`, allowing hot-swapping parameters without recompiling scripts.
5. **Procedural Fallback Synthesis**: Audio feedback (`SoundFeedback`) dynamically synthesizes 16-bit uncompressed PCM `AudioClip` instances via procedural waveform algorithms, removing dependencies on external audio asset files.

---

## 2. Core Execution Lifecycle & State Machine

The game is structured across two primary scenes:
- **`Menu.unity` (Build Index 0)**: Track library, song unlock store, player statistics, audio settings, and song search.
- **`Gameplay.unity` (Build Index 1)**: Real-time FFT audio runner level with obstacle spawning, combo scoring, and results screen.

### Game State Machine (`EGameState`)

```mermaid
stateDiagram-v2
    [*] --> Init: Scene Loaded
    Init --> Playing: Audio Starts & Spawner Active
    Playing --> Paused: Pause Button / Escape Key / App Unfocused
    Paused --> Playing: Resume Clicked (TimeScale = 1)
    Paused --> Menu: Exit to Menu Clicked (TimeScale = 1)
    Playing --> GameOver: Health Depleted (HP <= 0)
    Playing --> Win: Song Finished (Audio Finished)
    GameOver --> Menu: Save HighScore & Return
    Win --> Menu: Save Stars & HighScore & Convert Crystals
```

### TimeScale Discipline
Whenever transitioning states:
- **Pause / Death / Win**: Sets `Time.timeScale = 0`.
- **Resume / Restart / Exit**: **MUST** explicitly reset `Time.timeScale = 1` before scene loading or resumption to prevent permanent game freezes.

---

## 3. Subsystem Breakdown

### 3.1 Audio-Visual Reactive Pipeline

```mermaid
sequenceDiagram
    autonumber
    participant AS as Unity AudioSource
    participant AP as AudioPeer
    participant LOA as LightOnAudio
    participant AC as AudioCube (Visualizers)
    participant SWA as SpawnerWithAudio
    participant OP as ObjectPooler

    AS->>AP: Raw Audio Waveform (Playing Clip)
    AP->>AP: GetSpectrumData(512, Blackman)
    AP->>AP: Calculate 8 Frequency Bands
    AP->>AP: Apply Buffer Falloff & Decay Physics
    AP->>AP: Detect Highest Band (0-7)
    
    par Update Visualizers
        AP->>LOA: audioBandBuffer[i]
        LOA->>LOA: Lerp Point Light Intensity & Range
        AP->>AC: audioBandBuffer[i]
        AC->>AC: Scale Geometry & Modulate Emission Color
    and Spawn Gameplay Beats
        AP->>SWA: highestBand2 Peak Detected
        SWA->>OP: SpawnFromPool("ObstacleRow", pos, rot)
        OP-->>SWA: Recycled Active Obstacle Line
    end
```

### 3.2 Object Pooling Architecture (`ObjectPooler.cs`)

To eliminate garbage collection (GC) spikes on mobile devices, `ObjectPooler` maintains pre-instantiated queues of GameObject prefabs:

- **Pool Initialization**: In `Awake()`, `ObjectPooler` reads its `Pool` configuration list and populates a dictionary of queues (`Dictionary<string, Queue<GameObject>>`).
- **Spawning (`SpawnFromPool`)**:
  1. Dequeues an inactive GameObject.
  2. Sets position and rotation.
  3. Re-enables all child GameObjects (reactivating cubes that may have been hidden during empty-lane generation).
  4. Activates the GameObject (`SetActive(true)`).
  5. Enqueues the object back to the tail of the queue.
- **Recycling (`ReturnToPool`)**:
  - Attached to `DestroyYourselfWithTag.cs`. When an obstacle row passes behind the player camera ($Z < -15.0$), it invokes `ObjectPooler.instance.ReturnToPool(gameObject)` rather than `Destroy(gameObject)`.

```
                    ┌───────────────────────────┐
                    │     Queue<GameObject>     │
                    │   [Obj 1] [Obj 2] [Obj 3] │
                    └─────────────┬─────────────┘
                                  │ Dequeue & Reset
                                  ▼
┌─────────────────┐       ┌───────────────┐       ┌─────────────────┐
│ SpawnerWithAudio├──────►│ Active In     ├──────►│ DestroyYourself │
│ (SpawnFromPool) │       │ Scene Track   │       │ WithTag (Return)│
└─────────────────┘       └───────────────┘       └────────┬────────┘
                                                           │
                                  ◄────────────────────────┘
                                    SetActive(false) & Enqueue
```

### 3.3 Dynamic Runtime UI Injection

Rather than altering Unity `.unity` scene files, several advanced UI systems use dynamic runtime creation:

| Component | Target Scene | Injection Technique | Functionality |
|---|---|---|---|
| `DamageVignetteUI` | `Gameplay` | Checks for existing `DamageVignette` canvas image; if absent, creates full-screen overlay with `RaycastTarget = false`. | Flashes red on damage; pulses heartbeat at 1 HP. |
| `ComboTextUI` | `Gameplay` | Instantiates dynamic TextMeshPro canvas overlay above the HUD. | Displays combo streaks (1x to 4x), color-coded tiers, and bounce tweens. |
| `SettingsModalUI` | `Menu` & `Gameplay` | Spawns modal dialog with interactive UI sliders and close buttons. | Adjusts Music Volume, SFX Volume, and Touch Sensitivity. |
| `PurchaseConfirmationUI` | `Menu` | Injects modal dialogue when a locked song is clicked. | Shows track cost, balance confirmation, and Cancel/Buy buttons. |
| `SongSearchUI` | `Menu` | Injects search input field above the track list scroll view. | Real-time substring filter on 89 tracks by title and artist. |

---

## 4. Data Flow & Persistence

### 4.1 Persistence Pipeline

Catch Rhythm serializes game progress via JSON into an encrypted local file (`data.game`).

```mermaid
flowchart LR
    A[GameManager / Menu] -->|Populates| B[GameData Class]
    B -->|Serialized to JSON| C[JsonUtility.ToJson]
    C -->|Byte-level XOR with Key 'C'| D[FileDataHandler]
    D -->|Writes File| E[Application.persistentDataPath / data.game]
```

### 4.2 Security & Backwards Compatibility
- **XOR Encryption**: Prevents casual hex-editor tampering with crystal balances and high scores.
- **Schema Safety**: If `data.game` is missing or corrupted, `DataPersistenceManager` automatically constructs a fresh `GameData` instance with default values (0 crystals, empty unlock list).
- **Scene Transition Handoff**: `PlayerPrefs.SetInt("selectedMusicIndex", index)` is used to communicate the chosen track index between `Menu.unity` and `Gameplay.unity`.

---

## 5. Input System Architecture

The game supports cross-platform input handled inside `PlayerMovement.cs`:

- **Touch Dragging (Mobile)**:
  - Reads `Input.GetTouch(0).deltaPosition.x`.
  - Normalized against device DPI (`Screen.dpi / 160f`) to ensure identical physical finger travel translates to the exact same movement across low-density and high-density screens.
- **Keyboard (PC / Editor)**:
  - Reads `Input.GetAxisRaw("Horizontal")` (`LeftArrow` / `RightArrow` or `A` / `D`).
- **Boundary Clamping**:
  - The player's X position is strictly clamped to `[-2.99f, +2.99f]` to prevent clipping through visual border barriers.
- **Escape / Back Navigation**:
  - `Input.GetKeyDown(KeyCode.Escape)` closes active modals in `Menu.unity` or toggles pause in `Gameplay.unity`.
