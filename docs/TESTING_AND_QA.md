# Catch Rhythm - Testing & QA Manual

This document provides quality assurance (QA) test matrices, edge case test suites, aspect ratio verification procedures, and automated integrity validation scripts for **Catch Rhythm**.

---

## 1. Automated Verification Gates

Before submitting any code changes or producing release builds, execute the following PowerShell validation checks:

### 1.1 Meta File Parity Check
Verifies that every asset in `Assets/` possesses a corresponding `.meta` file and flags any orphaned `.meta` files:

```powershell
# 1. Check for assets missing .meta files
Get-ChildItem -Path Assets -Recurse | Where-Object { 
    -not $_.Name.EndsWith(".meta") -and -not (Test-Path "$($_.FullName).meta") 
}

# 2. Check for orphaned .meta files (meta exists but asset is gone)
Get-ChildItem -Path Assets -Recurse -Filter "*.meta" | Where-Object { 
    -not (Test-Path ($_.FullName -replace '\.meta$','')) 
}
```
**Gate Requirement**: Both commands must output 0 results.

---

## 2. Aspect Ratio & Resolution Compatibility Matrix

The game UI and 5-lane runner track must be tested across diverse aspect ratios:

| Device Profile | Resolution | Aspect Ratio | Safe Area / Notch Considerations |
|---|---|---|---|
| **Standard Desktop** | $1920 \times 1080$ | $16:9$ | Baseline standard. Full track visible. |
| **Legacy Tablet (iPad)** | $2048 \times 1536$ | $4:3$ | Vertical FOV expands; verify side rails don't clip HUD. |
| **Modern Android** | $2400 \times 1080$ | $20:9$ | Ultra-wide vertical; ensure HUD elements remain anchored. |
| **Modern iPhone** | $2532 \times 1170$ | $19.5:9$ | Island / Notch top padding; verify `ComboTextUI` does not overlap camera notch. |
| **Foldable (Outer)** | $2316 \times 904$ | $23:9$ | Extreme tall ratio; test lateral touch drag responsiveness. |

---

## 3. Functional Test Matrix

| Test ID | Subsystem | Description | Expected Result | Pass/Fail |
|---|---|---|---|---|
| **TC-01** | Input | Tap and drag left/right on mobile or press arrow keys. | Player moves smoothly between lanes. X coordinate never exceeds $[-2.99, +2.99]$. | [ ] |
| **TC-02** | Color Matching | Steer into cube matching player's current color. | Adds score ($\times \text{multiplier}$), increments combo streak, triggers collection particle, plays sound. | [ ] |
| **TC-03** | Mismatch Hazard | Steer into cube with opposing anti-color. | Player loses $1\text{ HP}$, camera shakes, screen flashes red vignette, combo streak resets to 0. | [ ] |
| **TC-04** | Gate Morphing | Collide with `ChangeColorObs` gate. | Player shape morphs into new mesh, colors update, trail particles re-tint, sci-fi warp SFX plays. | [ ] |
| **TC-05** | Obstacle Multiplier | Collect an `EObstacle.multiplier` item. | Current score is doubled or tripled; floating multiplier indicator triggers. | [ ] |
| **TC-06** | Obstacle Chance | Collect an `EObstacle.chance` item. | Has $50\%$ chance of granting $+50\text{ pts}$ and $50\%$ chance of inflicting $1\text{ HP}$ damage. | [ ] |
| **TC-07** | Obstacle Divide | Collect an `EObstacle.divide` item. | Score is halved cleanly ($\lfloor \text{Score}/2 \rfloor$). Score never drops below 0. | [ ] |
| **TC-08** | Combo Milestones | Reach streaks of 10, 25, and 50. | UI transitions between Neon Cyan (2x), Electric Magenta (3x), Radiant Gold (4x); chime SFX plays. | [ ] |
| **TC-09** | Health Depletion | Take damage at $1\text{ HP}$ ($HP \le 0$). | Triggers Game Over sequence, presents `ScorePanel`, sets `Time.timeScale = 0`. | [ ] |
| **TC-10** | Track Completion | Survive until track audio ends. | Triggers Win sequence, shows final stars and crystals, sets `Time.timeScale = 0`. | [ ] |
| **TC-11** | Song Search | Type search query in `SongSearchUI` in Menu. | Track list dynamically filters in real time matching either title or artist name. | [ ] |
| **TC-12** | Song Purchase | Attempt to purchase locked song with sufficient/insufficient crystals. | Shows confirmation modal; updates crystal balance and permanently persists unlocked state on confirmation. | [ ] |
| **TC-13** | Settings Sliders | Adjust Music, SFX, and Touch Sensitivity sliders. | Values immediately update audio mix and player movement responsiveness; persist in PlayerPrefs. | [ ] |
| **TC-14** | Escape / Back Key | Press Escape or Android Back button. | Closes top modal; in gameplay, toggles pause menu cleanly with `Time.timeScale` reset. | [ ] |

---

## 4. Edge Case & Stress Testing Suite

### 4.1 Rapid Pause / Resume Toggle
- **Action**: Rapidly toggle pause/unpause 20 times in 5 seconds.
- **Verification**: `Time.timeScale` must return to exactly `1.0f`. Obstacle translation speed and audio playback must remain in sync without runaway acceleration or freeze.

### 4.2 Multi-Touch Spamming
- **Action**: Tap 5 fingers simultaneously across the screen during gameplay.
- **Verification**: `PlayerMovement.cs` reads only primary touch index (`fingerId == 0`) and ignores secondary touch noise, preventing jitter.

### 4.3 Save Data Tampering & Recovery
- **Action**: Intentionally corrupt `data.game` in `Application.persistentDataPath` with invalid binary characters or delete the file.
- **Verification**: `DataPersistenceManager` catches deserialization exceptions, falls back cleanly to `NewGame()`, and creates a fresh valid save file without crashing the application.

### 4.4 Zero Score Win / Negative Score Protection
- **Action**: Complete a track without collecting any items and collecting only minus/divide obstacles.
- **Verification**: Final score must clamp at $0$. Star count must calculate to $0$ stars. No division-by-zero exceptions in goal calculations.
