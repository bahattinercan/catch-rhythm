# Catch Rhythm - Documentation Hub

Welcome to the documentation suite for **Catch Rhythm**, an audio-reactive 3D rhythm runner game built in Unity 6000.3.28f1 (C#), migrated from 2020.3.36f1 in commit `eeeb38e`.

---

## Documentation Navigation

This documentation suite is organized modularly to serve programmers, game designers, audio engineers, and QA testers:

| Document | Description | Target Audience |
|---|---|---|
| [**Architecture & System Design**](ARCHITECTURE.md) | High-level system architecture, component lifecycle, zero-allocation object pooling, dynamic UI injection, and data persistence. | Core Programmers, Technical Architects |
| [**Audio Engineering & Analysis**](AUDIO_ENGINEERING.md) | FFT 512-sample frequency analysis, buffer decay dynamics, procedural PCM sound synthesis algorithms, and audio compression specs. | Audio Engineers, Gameplay Programmers |
| [**Game Design Document (GDD)**](GAME_DESIGN.md) | Core game loop, 5-lane movement, color-shape duality, obstacle math, combo streak tiers, and in-game economy. | Game Designers, Product Leads |
| [**API & Component Reference**](API_REFERENCE.md) | Complete C# class reference covering all namespaces, public methods, inspector properties, events, and singletons. | Developers, Modders |
| [**Performance & Optimization Guide**](OPTIMIZATION_GUIDE.md) | Mobile profiling, GC allocation elimination, audio asset compression recipes, rendering batching, and haptics. | Mobile Engineers, Technical Artists |
| [**Testing & QA Manual**](TESTING_AND_QA.md) | Quality assurance test matrices, aspect ratio verification, edge case suites, and automated validation gates. | QA Engineers, Release Managers |
| [**Android Signing**](SIGNING.md) | Local development builds and secure Android release signing without committing credentials. | Release Managers, Android Developers |
| [**Complete Specification (Legacy Hub)**](DOCUMENTATION.md) | The unified single-document specification combining all high-level technical notes and design summaries. | General Reference |
| [**Deficiencies & Roadmap**](DEFICIENCIES_AND_ROADMAP.md) | Historical audit of project deficiencies, Phase 1–5 feature implementations, and remaining backlog. | Project Management |

---

## Quick Architecture Overview

```mermaid
flowchart TD
    subgraph AudioEngine["Audio Pipeline (AudioPeer.cs)"]
        AudioSource["Unity AudioSource"] --> FFT["GetSpectrumData (512, Blackman)"]
        FFT --> Bands["8 Frequency Bands"]
        Bands --> BufferDecay["Buffer Decay Physics"]
        BufferDecay --> PeakDetect["Highest Band Peak Detect"]
    end

    subgraph GameplayLoop["Core Loop (GameManager.cs)"]
        PeakDetect --> Spawner["SpawnerWithAudio.cs"]
        Spawner --> Pool["ObjectPooler.cs"]
        Pool --> Road["Active Obstacles (Move.cs)"]
        Road --> Player["Player Collision (PlayerColor.cs)"]
        Player -->|Match| Score["Combo & Score (1x-4x)"]
        Player -->|Mismatch| Damage["Damage & CameraShake"]
        Player -->|Gate| Morph["Color & Shape Warp"]
    end

    subgraph UI_Systems["UI & Overlays (Dynamic Injection)"]
        Score --> ComboUI["ComboTextUI.cs"]
        Score --> ScoreUI["ScoreTextUI.cs"]
        Damage --> Vignette["DamageVignetteUI.cs"]
        Settings["SettingsModalUI.cs"]
        Store["SongSearchUI.cs & PurchaseConfirmationUI.cs"]
    end

    subgraph Persistence["Save System (DataPersistenceManager.cs)"]
        Score --> GameData["GameData.cs"]
        GameData --> XOR["FileDataHandler.cs (XOR Cipher)"]
        XOR --> Disk["data.game (Local Disk)"]
    end
```

---

## Directory Conventions

- **`docs/`**: All markdown documentation, engineering guides, and architectural diagrams.
- **`Assets/Scripts/`**: All gameplay, audio, persistence, and UI source code written in C#.
- **`Assets/Resources/` & `Assets/ScriptableObjects/Resources/`**: Runtime assets loaded dynamically via `Resources.Load<T>()`.
- **`Assets/Musics/`**: Bundled music assets used for procedural level generation (50 WAV and 40 MP3 files).
