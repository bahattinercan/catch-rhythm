# Catch Rhythm - Deficiencies, Gap Analysis & Roadmap

This document serves as an exhaustive audit of all unfinished, commented-out, stubbed, or missing features in the Catch Rhythm codebase, along with a prioritized implementation roadmap for transforming the prototype into a production-grade rhythm game.

---

## 1. Inventory of Code Deficiencies & Unfinished Logic

### 1.1 Incomplete & Commented-out Code

| File & Location | Current State | Impact | Required Remediation |
|---|---|---|---|
| [`Assets/Scripts/Audio/LightOnAudio.cs`](file:///C:/Orca/catch-rhythm/Assets/Scripts/Audio/LightOnAudio.cs#L20) | Line 20: `//light.intensity = ...` is commented out. | Point lights in the scene do not pulse to music beats; visual atmosphere is static. | Restore and clamp audio band buffer intensity calculation with customizable minimum/maximum intensity ranges. |
| [`Assets/Scripts/Collectable/Obstacle.cs`](file:///C:/Orca/catch-rhythm/Assets/Scripts/Collectable/Obstacle.cs#L52-L60) | `switch (eObstacle)` in `OnTriggerEnter` only implements `EObstacle.normal`. | Enum values `chance`, `multiplier`, `divide`, `minus`, and `plus` do nothing when hit. | Implement score multiplier buffs, score penalties, and random crystal drops for corresponding obstacle variants. |
| [`Assets/Scripts/Audio/SpawnerWithAudio.cs`](file:///C:/Orca/catch-rhythm/Assets/Scripts/Audio/SpawnerWithAudio.cs#L76) | Line 76: `//CreateEmptySpacesInObs(spawnedGO.transform);` is commented out. | Obstacles are always generated across all lanes without random pass-through gaps. | Re-enable empty space generation based on difficulty parameters. |
| [`Assets/Scripts/UI/Menu.cs`](file:///C:/Orca/catch-rhythm/Assets/Scripts/UI/Menu.cs#L132) | `public void ReklamButton(int id) { }` has an empty method body. | Clicking the reward ad button does nothing; player cannot unlock tracks via rewarded ads. | Hook into Unity Ads / AdMob SDK or fallback to temporary crystal bonus reward. |
| [`Assets/Scripts/UI/KeyPanel.cs`](file:///C:/Orca/catch-rhythm/Assets/Scripts/UI/KeyPanel.cs) & [`GameManager.cs`](file:///C:/Orca/catch-rhythm/Assets/Scripts/Base Scripts/GameManager.cs#L20) | `key` variable and `OnKeyChanged` event exist in `GameManager`, but are never invoked or collected. | Dead code / orphaned UI component in the project. | Either remove orphaned components or integrate a 3-key mystery chest unlock mechanic at track milestones. |
| [`Assets/Scripts/Base Scripts/DestroyWithTag.cs`](file:///C:/Orca/catch-rhythm/Assets/Scripts/Base Scripts/DestroyWithTag.cs#L10-L17) | Duplicate `if (collision.gameObject.CompareTag(tagg))` block executed twice consecutively. | Redundant check. | Clean up duplicated logic. |

---

## 2. Audio & Visual Feedback Gaps (Juice & Polish)

### 2.1 Sound Effects (SFX) Deficiencies
The game currently has **only 1 functional sound effect**: `collectSound.wav`.
- **Missing Fail / Damage SFX**: When the player collides with an opposing anti-color obstacle, there is zero audio feedback.
- **Missing Game Over SFX**: Reaching 0 HP halts the scene in complete silence.
- **Missing Victory / Finish SFX**: Reaching the end of a track does not trigger a victory jingle or celebration sound.
- **Missing Gate Transition SFX**: Passing through `ChangeColorObs` gates lacks a whoosh / warp transformation sound.
- **Missing UI Click SFX**: Buttons in the menu and in-game pause screens produce no sound when clicked.
- **Missing 3-2-1 Countdown SFX**: Game levels begin abruptly without an audio cue.
- **Orphaned Audio Asset**: `chosenOne.wav` exists in `Assets/Sounds/` but is never referenced in code.
- **Missing AudioMixer**: Audio is played directly through raw AudioSources without independent Master, Music, and SFX volume channels.

### 2.2 Visual Feedback & Polish Gaps
- **Missing Camera Shake**: No screen trauma or camera impulse upon collision or damage.
- **Missing Damage Vignette / Flash**: No red screen vignette or pulse to warn the player when down to 1 HP.
- **Missing Beat Pulse on HUD**: Progress bars and score texts do not pulse with the rhythm.
- **Missing Hit Timing Indicators**: No floating "PERFECT!", "GREAT!", or "MISS!" text prompts to reward player timing.
- **Missing Physical Finish Line**: When a song ends, the player passes through an invisible collider (`EndGame.cs`). A visual arch, laser gate, or checkered finish banner is missing.

---

## 3. Core Gameplay & Rhythm Mechanic Gaps

1. **Rhythm Desynchronization (Lookahead Gap)**:
   - Real-time FFT peak detection spawns obstacles at $Z = 92.85$ units ahead. At a translation speed of $-30$ units/sec, obstacles take $\approx 3.1$ seconds to reach the player.
   - Beats occurring "now" in the music arrive at the player 3.1 seconds late.
   - *Fix*: Pre-compute beatmaps or implement a dual-stream lookahead audio buffer.
2. **Dynamic FFT Threshold Decay**:
   - `freqBandHighest[i]` in `AudioPeer.cs` never decays downward. A loud intro section permanently raises the threshold, preventing quieter subsequent sections from spawning obstacles.
   - *Fix*: Add an exponential decay rate ($\approx 0.995$ per frame) to `freqBandHighest`.
3. **Combo & Streak Multiplier System**:
   - Standard rhythm games rely on continuous collection streaks ($1\times \to 2\times \to 4\times \to 8\times$). Catch Rhythm currently uses a static $+4$ points per cube regardless of streak.
4. **Health Recovery / Shields**:
   - The player starts with 2 HP and has zero means of regaining lost health or shielding against mistakes.

---

## 4. UI / UX & Menu Gaps

1. **Settings Menu (Modal Dialog)**:
   - Missing volume sliders (Master, Music, SFX).
   - Missing touch sensitivity slider.
   - Missing graphics toggles (Post-processing Bloom, Particle density).
2. **Song Search & Categorization**:
   - 89 tracks are presented in a flat, unindexed vertical scroll view.
   - Missing search bar and genre filtering (Synthwave, 8-Bit, Rock, EDM).
3. **Purchase Confirmation Dialog**:
   - Tapping a crystal unlock button immediately deducts currency without a confirmation prompt.
4. **In-Game High Score Target**:
   - The HUD does not display the player's personal best or the next star threshold during gameplay.
5. **Interactive Tutorial**:
   - No onboarding for first-time players explaining lane navigation, matching colors, and avoiding anti-colors.

---

## 5. Mobile & Platform Optimization Gaps

1. **Haptic Feedback**: No tactile vibration on mobile devices during collisions or gate transitions.
2. **Touch Drag Delta Normalization**: `theTouch.deltaPosition.x` in `PlayerMovement.cs` is pixel-based and not normalized by device DPI.
3. **Asset Size Optimization**: 89 uncompressed `.wav` files total $\approx 1.4\text{ GB}$. Converting to Vorbis compression reduces build size by $>85\%$.
4. **Object Pooling**: Obstacle rows continuously invoke `Instantiate` and `Destroy`, causing garbage collection pauses on low-end mobile devices.

---

## Prioritized Roadmap

```mermaid
flowchart TD
    P1[Phase 1: Audio & Visual Feedback] --> P2[Phase 2: Bug Fixes & Code Completion]
    P2 --> P3[Phase 3: Combo System & Rhythm Mechanics]
    P3 --> P4[Phase 4: UI/UX, Settings & Search]
    P4 --> P5[Phase 5: Performance & Mobile Optimization]
```

- **Phase 1 (Immediate Focus)**: Audio & Visual Feedback (SFX integration, AudioMixer, camera shake, damage vignette, `LightOnAudio` fix).
- **Phase 2**: Unfinished code completion (`Obstacle.cs` multipliers, `SpawnerWithAudio` gaps, clean up dead code).
- **Phase 3**: Rhythm overhaul (Lookahead timing fix, combo multiplier, accuracy floating text).
- **Phase 4**: Menus & UX (Settings modal, purchase confirmation, track search).
- **Phase 5**: Production polish (Object pooling, Vorbis compression, haptics).
