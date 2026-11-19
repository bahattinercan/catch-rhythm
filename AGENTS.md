# AGENTS.md - Catch Rhythm Developer & Agent Guidelines

## 1. Project Summary
Catch Rhythm is an audio-reactive 3D rhythm runner game prototype built in Unity 2020.3.36f1 (C#). The player steers a stationary runner horizontally across 5 lanes (-3 to +3) to collect rhythmic obstacles dynamically spawned by a real-time Fast Fourier Transform (FFT) audio spectrum analyzer, while dodging opposing anti-color obstacles, navigating color-shifting gates, and unlocking songs with collected crystals.

## 2. Technology Matrix
| Component | Technology / Version | Description |
|---|---|---|
| **Engine** | Unity `2020.3.36f1` | Primary game engine and build pipeline |
| **Language & Runtime** | C# (.NET Standard 2.0 / Mono) | Core game logic, state machine, procedural generation |
| **UI Framework** | TextMeshPro `3.0.6` & Unity UI `1.0.0` | In-game HUD, menu scroll views, button templates |
| **Audio Pipeline** | Unity AudioSource + FFT (`Blackman`, 512 samples) | 8-band frequency decomposition with buffer decay |
| **Persistence** | JSON (`JsonUtility`) + XOR Cipher | File-based local save (`data.game`) |
| **Testing** | Unity Test Framework `1.1.31` | Registered in package manifest |

## 3. Non-Negotiable Rules

1. **Meta File Parity**: Never add, move, rename, or delete files in `Assets/` without their corresponding `.meta` files. Missing or orphaned `.meta` files corrupt GUID references in Unity scenes and prefabs.
2. **Resource Naming Conventions**: Scripts load ScriptableObjects dynamically via `Resources.Load<T>()`. You MUST adhere strictly to the existing prefix patterns:
   - `Resources.Load<T>(typeof(T).Name)` (e.g., `MaterialsSO`, `MusicListSO`)
   - `Resources.Load<T>("{Descriptor}_" + typeof(T).Name)` (e.g., `Normal_GameplaySettingsSO`, `Collect_AudioClipSO`, `ColorChange_PrefabSO`, `MusicButton_PrefabSO`)
3. **Enum-to-Asset Index Alignment**:
   - `EColor` values (`blue=0`, `purple=1`, `red=2`, `yellow=3`) must map 1:1 to indices in `MaterialsSO.list`.
   - `EShape` values (`cube=0`, `triangle=1`, `hexagon=2`, `pentagon=3`) must map 1:1 to indices in `Player_MeshListSO.list` and `Obstacle_PrefabListSO.list`.
4. **Lane Boundary Clamping**: The player's X position must always be bounded strictly within `[-2.99f, +2.99f]` in `PlayerMovement.cs` to prevent clipping outside the visual track geometry.
5. **Floating-Point NaN Guards**: When reading audio spectrum bands and buffer falloffs in `AudioPeer.cs` or visualizers (`AudioCube.cs`), always verify and sanitize against `float.IsNaN()`.
6. **TimeScale State Discipline**: Any method pausing or completing the game (`GameManager.PauseGame()`, `GameOver()`, `Win()`) sets `Time.timeScale = 0`. Any transition resuming or leaving a level (`ResumeGame()`, `Restart()`, `ExitGame()`, `RandomStartGame()`) MUST explicitly restore `Time.timeScale = 1`.
7. **Language Separation**:
   - **Direct User Communication**: Direct chat messages, replies, and status updates directed to the user must be in Turkish.
   - **All Non-Conversational Content**: All code, comments, commit messages, documentation, plans, logs, test suites, architecture notes, and scratch files MUST be written in English.

## 4. Commands & Workflow

### Unity Editor & Compilation
- **Primary Scene Entry**: `Assets/Scenes/Menu.unity` (Build Index 0). Always start playmode from Menu to initialize player data and song registry properly.
- **Gameplay Scene**: `Assets/Scenes/Gameplay.unity` (Build Index 1). Requires `PlayerPrefs.GetInt("selectedMusicIndex")` to load a valid audio clip.
- **Unity Editor Batchmode Execution** (if Unity is installed locally):
  ```powershell
  & "C:\Program Files\Unity\Hub\Editor\2020.3.36f1\Editor\Unity.exe" -batchmode -quit -projectPath "C:\Orca\catch-rhythm" -executeMethod UnityEditor.EditorApplication.Exit
  ```

### Meta File Integrity Verification
Verify that every asset in `Assets/` has a valid `.meta` file and there are no orphaned `.meta` files:
```powershell
# Check for assets missing .meta files
Get-ChildItem -Path Assets -Recurse | Where-Object { -not $_.Name.EndsWith(".meta") -and -not (Test-Path "$($_.FullName).meta") }

# Check for orphaned .meta files
Get-ChildItem -Path Assets -Recurse -Filter "*.meta" | Where-Object { -not (Test-Path ($_.FullName -replace '\.meta$','')) }
```

## 5. Verification Gate (Definition of Done)

Before marking any agent task complete, verify:
- [ ] **No Missing Meta Files**: The meta integrity check command returns 0 missing or orphaned `.meta` files.
- [ ] **C# Syntax & Clean Compilation**: Modified C# files compile without syntax errors or broken references.
- [ ] **Resource Paths**: Any newly referenced assets in `Resources.Load` exist under an active `Resources/` directory matching the exact naming pattern.
- [ ] **TimeScale Reset**: All exit/restart code paths reset `Time.timeScale = 1`.
- [ ] **Save Data Integrity**: Any changes to `GameData.cs` preserve backwards compatibility or provide default initializers in its constructor.

## 6. Pitfalls & Known Traps

- **Massive WAV Library (~1.4 GB)**: `Assets/Musics/` contains 89 uncompressed `.wav` files. Do NOT touch or re-import this directory unless strictly necessary; modifying these assets causes lengthy re-import cycles in Unity.
- **Object Pooling Absence**: `SpawnerWithAudio.cs` uses `Instantiate` and `Destroy` on every obstacle row. When adding visual effects or new obstacles, avoid adding heavy initialization logic to `Awake`/`Start` of obstacle prefabs to prevent frame drops on mobile.
- **Case Sensitivity on Device Builds**: Resource asset paths (e.g., `"Player_" + typeof(MeshListSO).Name`) are case-sensitive on Android and iOS runtimes even if Windows ignores case.
- **Touch Input Delta**: Mobile touch drag delta (`theTouch.deltaPosition.x`) varies significantly with device DPI and frame rate; ensure changes test both keyboard arrows and touch inputs.

## 7. Documentation Map

| Topic | Document Path | When to Read |
|---|---|---|
| **Full Technical & Game Design Specification** | [docs/DOCUMENTATION.md](file:///C:/Orca/catch-rhythm/docs/DOCUMENTATION.md) | Read before modifying core game loops, procedural audio spawner, scoring formulas, or persistence models. |
| **High-Level Overview & Prerequisites** | [README.md](file:///C:/Orca/catch-rhythm/README.md) | Read for setup, package dependencies, and third-party license information. |
