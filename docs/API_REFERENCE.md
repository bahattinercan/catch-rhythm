# Catch Rhythm - API & Component Reference

This document provides a comprehensive technical reference for all major classes, components, ScriptableObjects, and enums in the Catch Rhythm codebase.

---

## 1. Core Singletons & Managers

### 1.1 `GameManager`
- **Namespace**: Global (`Assets/Scripts/Base Scripts/GameManager.cs`)
- **Inheritance**: `MonoBehaviour`
- **Pattern**: Singleton (`GameManager.instance`)

#### Key Fields & Properties:
| Field | Type | Description |
|---|---|---|
| `score` | `int` | Current run score accumulated by player. |
| `health` | `int` | Player hit points (starts at 2 HP). |
| `comboStreak` | `int` | Consecutive matching collections without damage. |
| `maxCombo` | `int` | Highest streak reached in the current session. |
| `scoreMultiplier` | `int` | Current multiplier applied to score additions ($1\text{x} - 4\text{x}$). |
| `gameState` | `EGameState` | Active state (`Playing`, `GameOver`, `Win`, `Paused`). |
| `gameplaySettings` | `GameplaySettingsSO` | Loaded dynamically via `Resources.Load("Normal_GameplaySettingsSO")`. |

#### Public Methods:
- `void AddScore(int value, bool triggerFx = true, bool playSound = true)`:
  Applies `scoreMultiplier`, increments `comboStreak`, evaluates streak tiers (10, 25, 50), updates UI, and triggers punch scale animations.
- `void TakeDamage(int damage = 1)`:
  Decrements health, resets combo streak and multiplier, invokes `CameraShake.Trauma += 0.5f`, flashes `DamageVignetteUI`, and triggers procedural damage audio.
- `void Win()`:
  Triggers victory sequence, tallies final score, updates stars and persistent crystals, sets `Time.timeScale = 0`.
- `void GameOver()`:
  Triggers defeat screen, presents `ScorePanel`, sets `Time.timeScale = 0`.
- `void PauseGame()` / `void ResumeGame()`:
  Manages pause panel visibility and clean `Time.timeScale` state transitions.

---

### 1.2 `AudioPeer`
- **Namespace**: Global (`Assets/Scripts/Audio/AudioPeer.cs`)
- **Inheritance**: `MonoBehaviour`
- **Pattern**: Singleton (`AudioPeer.instance`)

#### Key Static Fields:
| Field | Type | Description |
|---|---|---|
| `samples` | `float[512]` | Raw FFT output array. |
| `freqBand` | `float[8]` | Instantaneous decomposed energy across 8 frequency bands. |
| `bandBuffer` | `float[8]` | Smoothed band values incorporating decay physics. |
| `audioBand` | `float[8]` | Normalized instantaneous band values ($0.0 - 1.0$). |
| `audioBandBuffer` | `float[8]` | Normalized smoothed band values ($0.0 - 1.0$) used by visualizers. |
| `highestBand` | `int` | Current dominant frequency band index ($0 - 7$). |
| `highestBand2` | `int` | Peak frequency trigger evaluated by `SpawnerWithAudio`. |

#### Public Methods:
- `void SetAudioClip(AudioClip clip)`: Assigns and begins playback of target track on `AudioSource`.
- `void MakeFrequencyBands()`: Groups 512 FFT samples into 8 logarithmic bands with pre-emphasis.
- `void BandBuffer()`: Applies asymmetric decay physics to smoothed buffers.
- `void CreateAudioBands()`: Normalizes buffers with continuous peak decay.

---

### 1.3 `ObjectPooler`
- **Namespace**: Global (`Assets/Scripts/Base Scripts/ObjectPooler.cs`)
- **Inheritance**: `MonoBehaviour`
- **Pattern**: Singleton (`ObjectPooler.instance`)

#### Key Fields:
| Field | Type | Description |
|---|---|---|
| `pools` | `List<Pool>` | Inspector list defining pool tag, prefab, and pre-allocation count. |
| `poolDictionary`| `Dictionary<string, Queue<GameObject>>` | Active runtime storage queues. |

#### Public Methods:
- `GameObject SpawnFromPool(string tag, Vector3 position, Quaternion rotation)`:
  Retrieves an inactive object, sets transform, re-activates child items, calls `SetActive(true)`, and rotates to tail.
- `void ReturnToPool(GameObject obj)`:
  Sets `SetActive(false)` and returns object to its respective tag queue.

---

### 1.4 `SoundFeedback`
- **Namespace**: Global (`Assets/Scripts/Audio/SoundFeedback.cs`)
- **Inheritance**: `MonoBehaviour`
- **Pattern**: Singleton (`SoundFeedback.instance`)

#### Public Synthesis Methods:
- `void PlayDamageSound()`: Synthesizes and plays a 180 Hz to 45 Hz exponential down-chirp.
- `void PlayGateSound()`: Synthesizes a 300 Hz to 880 Hz rising sci-fi frequency warp.
- `void PlayWinSound()`: Synthesizes a 4-note ascending major arpeggio ($C_5 \to E_5 \to G_5 \to C_6$).
- `void PlayGameOverSound()`: Synthesizes a descending minor dissonance.
- `void PlayComboMilestoneSound()`: Synthesizes a dual-harmonic crystalline bell chime.
- `void PlayClickSound()`: Synthesizes a 15ms transient UI tick.

---

### 1.5 `DataPersistenceManager`
- **Namespace**: Global (`Assets/Scripts/DataPersistence/DataPersistenceManager.cs`)
- **Inheritance**: `MonoBehaviour`
- **Pattern**: Singleton (`DataPersistenceManager.instance`)

#### Public Methods:
- `void NewGame()`: Creates fresh `GameData` instance with default values.
- `void LoadGame()`: Reads and decrypts `data.game` via `FileDataHandler`.
- `void SaveGame()`: Encrypts and writes active `GameData` to disk.

---

## 2. Player & Camera Components

### 2.1 `PlayerMovement`
- **Path**: `Assets/Scripts/Player/PlayerMovement.cs`
- **Description**: Handles cross-platform horizontal track navigation.
- **Key Logic**:
  - Updates in `Update()` with `Screen.dpi` normalization for touch inputs.
  - Clamps player transform X position strictly within `[-2.99f, +2.99f]`.

### 2.2 `PlayerColor`
- **Path**: `Assets/Scripts/Player/PlayerColor.cs`
- **Description**: Tracks active player color (`EColor`), active shape (`EShape`), and opposing `antiColor`. Handles mesh swapping and particle color updates.

### 2.3 `CameraShake`
- **Path**: `Assets/Scripts/Player/CameraShake.cs`
- **Description**: Non-linear Perlin noise camera trauma system.
- **Properties**:
  - `float Trauma`: Clamped $[0.0, 1.0]$. Squared to calculate shake displacement ($\text{Trauma}^2$). Decays exponentially by $\text{Time.deltaTime} \times 1.5$.

---

## 3. UI Systems & Overlays

### 3.1 `ComboTextUI`
- **Path**: `Assets/Scripts/UI/ComboTextUI.cs`
- **Description**: Neon overlay displaying active streak and tier multipliers ($1\text{x}$ to $4\text{x}$). Triggers punch scale bounce tweens and combo break alerts.

### 3.2 `DamageVignetteUI`
- **Path**: `Assets/Scripts/UI/DamageVignetteUI.cs`
- **Description**: Fullscreen damage flash overlay. Renders smooth alpha fade on hits and a rhythmic pulsing heartbeat glow when health is at $1\text{ HP}$.

### 3.3 `SettingsModalUI`
- **Path**: `Assets/Scripts/UI/SettingsModalUI.cs`
- **Description**: Dynamic settings dialog providing interactive sliders for **Music Volume**, **SFX Volume**, and **Touch Sensitivity**.

### 3.4 `SongSearchUI`
- **Path**: `Assets/Scripts/UI/SongSearchUI.cs`
- **Description**: Live search bar in `Menu.unity` that filters the 89-song library in real time by track title and artist name.

### 3.5 `PurchaseConfirmationUI`
- **Path**: `Assets/Scripts/UI/PurchaseConfirmationUI.cs`
- **Description**: Modal confirmation prompt preventing accidental track unlocks with crystal currency.

---

## 4. ScriptableObjects & Enums

### 4.1 ScriptableObjects
- **`GameplaySettingsSO`**: Contains base obstacle score, difficulty decay rate, spawn distances, and divider ratios.
- **`MusicSO`**: Contains `AudioClip`, artist name, track title, album art sprite, and unique ID.
- **`MusicListSO`**: Registry containing references to all `MusicSO` assets.
- **`MaterialsSO`**: Array of 4 materials corresponding 1:1 to `EColor` indices.
- **`MeshListSO`**: Array of 4 3D meshes corresponding 1:1 to `EShape` indices.

### 4.2 Enumerations
- **`EColor`**: `blue = 0`, `purple = 1`, `red = 2`, `yellow = 3`.
- **`EShape`**: `cube = 0`, `triangle = 1`, `hexagon = 2`, `pentagon = 3`.
- **`EObstacle`**: `normal`, `multiplier`, `chance`, `plus`, `minus`, `divide`.
- **`EGameState`**: `Playing`, `GameOver`, `Win`, `Paused`.
