# Catch Rhythm

Catch Rhythm is an audio-reactive 3D rhythm runner game prototype built with Unity. Players guide a runner across horizontal lanes using keyboard arrow keys or touch drag controls to collect rhythmic obstacles moving down a track. Obstacle spawning is driven in real time by an audio spectrum analyzer that decomposes playing music into frequency bands via Fast Fourier Transform (FFT). Players must steer into obstacles matching their current color while dodging conflicting anti-color obstacles, collecting crystals, and adapting when color-changing gates alter their shape and target color. The project includes track unlocking via in-game crystals, tiered 3-star score goals, and persistent JSON save data. This repository is a personal prototype and demo project, not a maintained product, with the last substantial work committed in 2022.

> **Comprehensive Documentation Suite**:
> - [**Documentation Hub & Portal**](docs/INDEX.md)
> - [**System Architecture & Subsystems**](docs/ARCHITECTURE.md)
> - [**Audio Engineering & Synthesis Pipeline**](docs/AUDIO_ENGINEERING.md)
> - [**Game Design Document (GDD)**](docs/GAME_DESIGN.md)
> - [**API & Component Reference**](docs/API_REFERENCE.md)
> - [**Performance & Optimization Guide**](docs/OPTIMIZATION_GUIDE.md)
> - [**Testing & QA Manual**](docs/TESTING_AND_QA.md)
> - [**Complete Specification (Legacy Hub)**](docs/DOCUMENTATION.md)
> - [**Roadmap & Deficiencies Audit**](docs/DEFICIENCIES_AND_ROADMAP.md)

## Gameplay

- **Real-Time FFT Audio Analysis**: Samples 512 audio spectrum frequencies into 8 frequency bands with smoothing buffers and peak detection (`Assets/Scripts/Audio/AudioPeer.cs`).
- **Beat-Synchronized Obstacle Spawning**: Evaluates audio spectrum band peaks against thresholds to instantiate obstacle lines across 5 horizontal lanes (`Assets/Scripts/Audio/SpawnerWithAudio.cs`).
- **Lane Navigation & Touch Controls**: Translates the player horizontally between bounded lane positions (-3 to 3 on the X axis) via left/right arrow keys or mobile touch dragging (`Assets/Scripts/Player/PlayerMovement.cs`).
- **Color & Shape Matching**: Awards points when colliding with obstacles of matching color and deducts health when colliding with mismatched obstacles (`Assets/Scripts/Collectable/Obstacle.cs`, `Assets/Scripts/Player/PlayerColor.cs`).
- **Dynamic Theme & Shape Shifting**: Spawns theme gates that dynamically change the player's color, mesh shape, visualizer cubes, and background shaders (`Assets/Scripts/Color/ChangeColorObs.cs`, `Assets/Scripts/Color/BackgroundColorChanger.cs`, `Assets/Scripts/Base Scripts/GameManager.cs`).
- **Crystal Pickups**: Spawns collectable crystals along the track that provide bonus score points and crystal currency (`Assets/Scripts/Collectable/Cristal.cs`, `Assets/Scripts/Collectable/CristalSpawner.cs`).
- **Audio-Reactive Visualizers**: Scales background geometry and modulates emission colors in response to audio frequency band buffer values (`Assets/Scripts/Audio/AudioCube.cs`, `Assets/Scripts/Audio/AudioCubeScale.cs`, `Assets/Scripts/Audio/LightOnAudio.cs`).
- **World Translation**: Moves spawned obstacle formations and crystal holders along the negative Z-axis toward the stationary player (`Assets/Scripts/Base Scripts/Move.cs`).
- **Health & Failure States**: Tracks player health (starting with 2 HP) and triggers a game over state when depleted (`Assets/Scripts/Base Scripts/GameManager.cs`, `Assets/Scripts/UI/HpPanel.cs`).
- **Goal Calculation & Star Ratings**: Calculates tiered score targets (40% for 1 star, 60% for 2 stars, 100% for 3 stars) displayed via UI progress sliders (`Assets/Scripts/Base Scripts/GameManager.cs`, `Assets/Scripts/UI/ProgressSlider.cs`, `Assets/Scripts/UI/ScorePanel.cs`).
- **Song Selection & Store**: Displays music tracks with duration, artist info, lock state, and purchase options using crystals or random play (`Assets/Scripts/UI/Menu.cs`, `Assets/Scripts/UI/MusicCristalButtonUI.cs`, `Assets/Scripts/UI/MenuMusicButtonUI.cs`).
- **JSON Data Persistence**: Saves and loads track unlock states, high scores, earned stars, and crystal balances to local disk with optional XOR encryption (`Assets/Scripts/DataPersistence/DataPersistenceManager.cs`, `Assets/Scripts/DataPersistence/FileDataHandler.cs`, `Assets/Scripts/DataPersistence/Data/GameData.cs`).

## Tech Stack

- **Engine**: Unity `6000.3.28f1` (declared in `ProjectSettings/ProjectVersion.txt`)
- **Language / Runtime**: C# (runtime and API compatibility profile pending verification)
- **Primary Packages & Dependencies** (declared in `Packages/manifest.json`):
  - `com.unity.ugui` (`2.0.0`): UGUI and TextMeshPro support
  - `com.unity.timeline` (`1.8.13`): Director and timeline playback
  - `com.unity.test-framework` (`1.6.0`): Unity testing package; EditMode test setup is being introduced
  - The manifest has no explicit `com.unity.modules.*` entries. Unity resolves editor-provided modules and IDE integrations; `Packages/packages-lock.json` is editor-generated.

## Project Structure

| Path | Description | Classification |
| --- | --- | --- |
| `Assets/Scripts/` | C# scripts for game flow, audio analysis, movement, data persistence, and UI | Own code |
| `Assets/Scenes/` | Scene files: `Menu.unity` (entry menu) and `Gameplay.unity` (rhythm track level) | Own data / Scenes |
| `Assets/ScriptableObjects/` | ScriptableObject definitions and assets for music tracks, obstacles, gameplay settings, and color palettes | Own code & data |
| `Assets/Prefabs/` | Prefabs for obstacles, crystals, audio visualizers, background cubes, player models, and UI | Own data / Prefabs |
| `Assets/Models/` | 3D models and meshes for player shapes, background elements, crystals, and flags | Own / Mixed 3D models |
| `Assets/Materials/` | Shaders and materials for color themes, obstacle rendering, and visualizer elements | Own data |
| `Assets/Animations/` | Animation controllers and clips (`animeGirl.controller`) | Own / Mixed data |
| `Assets/Musics/` | 50 `.wav` and 40 `.mp3` audio files used for rhythm levels | Third-party / Bundled audio |
| `Assets/Sounds/` | Sound effects (`chosenOne.wav`, `collectSound.wav`) and license document (`license.pdf`) | Mixed data / Sound assets |
| `Assets/VFX/` | Particle systems for collection bursts and fireworks | Own data |
| `Assets/İcons/` | 2D UI sprites, button textures, stars, and lock indicators | Own / Mixed 2D art |
| `Assets/Packages/Shader/JMO Assets/Toony Colors/` | Toony Colors Free v2.0 toon shader package by Jean Moreno (shaders, editor tools, textures) | Third-party vendored asset |
| `Assets/Packages/VFX/SimpleFX/` | SimpleFX particle effects, materials, and prefabs | Third-party vendored asset |
| `Assets/Packages/Text/TextMesh Pro/` | TextMesh Pro essential resources, shaders, and fonts | Third-party / Package asset |
| `Assets/Packages/MusicPackages/` | Directory with orphaned `.meta` references for music packs | Metadata |
| `Packages/` | Unity package manifest (`manifest.json`) and dependencies configuration | Project configuration |
| `ProjectSettings/` | Unity editor configuration files including `ProjectVersion.txt` and `EditorBuildSettings.asset` | Project configuration |

## Running / Building

1. **Prerequisites**:
   - Install [Unity Hub](https://unity.com/download).
   - Install Unity Editor version `6000.3.28f1`. Install the Android Build Support module before attempting Android validation.
2. **Opening the Project**:
   - Open Unity Hub, click **Add**, and select the `catch-rhythm` repository root directory.
   - Ensure Unity version `6000.3.28f1` is selected.
   - Open the project. Unity may import or reserialize assets on first launch; duration depends on the machine and has not been measured here.
3. **Entry Scene**:
   - The primary entry scene is `Assets/Scenes/Menu.unity` (configured as scene index 0 in `ProjectSettings/EditorBuildSettings.asset`).
   - Open `Assets/Scenes/Menu.unity` in the Unity Editor and press **Play** in the toolbar.
   - In the menu, select an available song or press the random play button to transition to `Assets/Scenes/Gameplay.unity` (scene index 1).
4. **Controls**:
   - Keyboard: Left Arrow and Right Arrow to move across lanes.
   - Touch: Click and drag horizontally in the Game view or use a connected touch device.

### Local build and tests

See [Android signing](docs/SIGNING.md) for development and release signing steps.

Run the editor in batch mode from the repository root:

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.3.28f1\Editor\Unity.exe" -batchmode -quit -projectPath (Get-Location).Path -executeMethod UnityEditor.EditorApplication.Exit
```

The Unity 6 migration was completed in commit `eeeb38e`. The Android release profile is decided as min API 25, target API 34, IL2CPP, and ARM64 only, but remains unverified because no Android build has been produced and the Android module is not installed.

Run the local EditMode suite with `powershell -ExecutionPolicy Bypass -File .\unity-tests.ps1` when the Unity editor and test setup are available. Static checks run in CI through `scripts/static-checks.sh`.

## Repository Notes

- **Tests**: Unity Test Framework `1.6.0` is declared. EditMode test setup is being introduced; do not treat it as existing test coverage until tests are present and run.
- **License**: MIT, Copyright (c) 2025-2026 bahattinercan.
- **Engine migration**: Migrated from Unity `2020.3.36f1` to `6000.3.28f1` in commit `eeeb38e`.
- **Project Status**: Catch Rhythm is an experimental prototype exploring procedural audio-reactive obstacle spawning and hypercasual mobile mechanics. It was not developed into a published or maintained commercial product.

## Third-Party Assets

- `Assets/Packages/Shader/JMO Assets/Toony Colors/`: Toony Colors Free v2.0 by Jean Moreno (JMO Assets). Provides mobile-optimized toon shaders and ramp textures. Contains package documentation in `!ToonyColors Readme.txt` (no separate license file).
- `Assets/Packages/VFX/SimpleFX/`: SimpleFX asset pack providing particle effects, prefabs, and demo scenes. No license file is present in the repository.
- `Assets/Packages/Text/TextMesh Pro/`: TextMesh Pro default asset package. Provided under standard Unity package licensing terms.
- `Assets/Musics/`: Royalty-free and Patreon music tracks by artists including VOiD1 Gaming, GWriterStudio, neocrey, and ISAo. No standalone license text files are bundled in the directory.
- `Assets/Sounds/`: Sound effects. Contains `license.pdf` documenting licensing for included audio assets.
