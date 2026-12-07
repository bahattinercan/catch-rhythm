# Catch Rhythm - API & Component Reference

This document provides a comprehensive technical reference for all major classes, components, ScriptableObjects, and enums in the Catch Rhythm codebase.

---

## 1. Core Singletons & Managers

### 1.1 `GameManager`
- **Namespace**: Global (`Assets/Scripts/Base Scripts/GameManager.cs`)
- **Inheritance**: `MonoBehaviour`
- **Pattern**: Singleton (`GameManager.instance`)

#### Selected Public Fields & Properties:
| Field | Type | Description |
|---|---|---|
| `eGameState` | `EGameState` | State field (`play`, `pause`, `gameover`, `win`). |
| `musicSO` | `MusicSO` | Selected music data. |
| `spawnDistance` | `float` | Obstacle spawn distance. |
| `obsValue` / `cristalValue` | `int` | Obstacle score input and crystal score value. |

#### Public Methods:
- `void AddScore(int value, bool playParticle = true, bool playSound = false)`: Applies the active combo multiplier and optionally triggers particle and sound effects.
- `void Fail()`: Applies the game's damage/failure path. `GameOver()` is triggered when the private `heath` field drops below zero (initial value 2).
- `void Win()`, `void GameOver()`, `void PauseGame()`, `void ResumeGame()`: Handle the named game states and transitions.

---

### 1.2 `AudioPeer`
- **Namespace**: Global (`Assets/Scripts/Audio/AudioPeer.cs`)
- **Inheritance**: `MonoBehaviour`
- **Pattern**: Singleton (`AudioPeer.instance`)

#### Selected Public Instance Fields:
| Field | Type | Description |
|---|---|---|
| `freqBandHighest` | `float[8]` | Public peak values for the eight frequency bands. |
| `audioBand` | `float[8]` | Public audio band values. |
| `audioBandBuffer` | `float[8]` | Public buffered audio band values used by visualizers. |
| `highestBand` / `highestBand2` | `float` | Public spawner peak values. |
| `leadFreqBandHighest` / `leadAudioBand` | `float[8]` | Public values for the lookahead analysis stream. |

#### Public Methods:
- `void GameResumed(object sender, EventArgs e)`: Resumes the audio peer's pause handling. FFT arrays and processing helpers are private; there is no public `SetAudioClip` method.

---

### 1.3 `ObjectPooler`
- **Namespace**: Global (`Assets/Scripts/Base Scripts/ObjectPooler.cs`)
- **Inheritance**: `MonoBehaviour`
- **Pattern**: Singleton (`ObjectPooler.Instance`)

#### Key Fields:
| Field | Type | Description |
|---|---|---|
| `poolDictionary`| `Dictionary<string, Queue<GameObject>>` | Private runtime storage queues. |

#### Public Methods:
- `GameObject SpawnFromPool(GameObject prefab, Vector3 position, Quaternion rotation, Transform parent = null)`: Creates or reuses an instance keyed by `prefab.name`.
- `bool IsPooled(GameObject obj)`: Reports whether the object was created by this pooler.
- `void ReturnToPool(GameObject obj)`:
  Sets `SetActive(false)` and returns object to its prefab-name queue.

---

### 1.4 `SoundFeedback`
- **Namespace**: Global (`Assets/Scripts/Audio/SoundFeedback.cs`)
- **Inheritance**: `MonoBehaviour`
- **Pattern**: Singleton (`SoundFeedback.Instance`)

#### Public Methods:
- `void SetVolume(float vol)`
- `void PlayCollect(AudioClip clip)`
- `void PlayDamage()`, `void PlayGatePass()`, `void PlayUIClick()`, `void PlayGameOver()`, `void PlayVictory()`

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
  - Updates in `Update()` with screen-width scaling and the `TouchSensitivity` preference for touch input.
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
- **`EGameState`**: `play`, `pause`, `gameover`, `win`.
