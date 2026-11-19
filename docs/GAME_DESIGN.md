# Catch Rhythm - Game Design Document (GDD)

This document outlines the game mechanics, design philosophy, scoring formulas, economy balance, and player progression systems for **Catch Rhythm**.

---

## 1. Executive Summary & Core Pillars

Catch Rhythm is an audio-reactive 3D rhythm runner where the physical track, obstacle patterns, and color themes are procedurally generated in real time from music frequency analysis.

### Core Design Pillars
1. **Visual-Auditory Synchronicity**: Every element on screen—from the width of the track lights to the pulsing of background monoliths—dances in lockstep with the frequency bands of the playing song.
2. **Dynamic Reflex Duality**: Rather than static note highways, players must track their own changing color and shape, steering into matching items while dodging opposing anti-colors.
3. **Escalating Rhythm Momentum**: Sustained precision builds combo streaks up to 4x, accompanied by escalating visual hype, neon tier transitions, and harmonic chimes.
4. **Accessible Hypercasual Controls**: One-finger touch drag with DPI normalization makes the game instantly playable on mobile, while keyboard arrows provide precision for desktop players.

---

## 2. Player Mechanics & Movement

The player character remains locked at coordinate $Z = 0$, while track geometry and obstacle waves move toward the player at a constant translation speed:
$$\vec{v}_{\text{track}} = (0, 0, -30.0)\text{ units/sec}$$

### 2.1 The 5-Lane Track
The playable track consists of 5 visual lanes bounded horizontally between $X = -3.0$ and $X = +3.0$:
- **Lane -2 (Far Left)**: $X \approx -2.4$
- **Lane -1 (Mid Left)**: $X \approx -1.2$
- **Lane 0 (Center)**: $X \approx 0.0$
- **Lane +1 (Mid Right)**: $X \approx +1.2$
- **Lane +2 (Far Right)**: $X \approx +2.4$

### 2.2 Boundary Clamping
To prevent clipping through track side rails, player X translation is clamped strictly:
$$X_{\text{clamped}} = \text{Clamp}(X_{\text{current}}, -2.99f, +2.99f)$$

### 2.3 Input Schemes
- **Touch Input (Mobile)**:
  $$X_{\text{new}} = X_{\text{current}} + \left(\Delta x_{\text{touch}} \times \text{touchSpeed} \times \frac{\text{Screen.dpi}}{160} \times \Delta t\right)$$
- **Keyboard Input (PC / Editor)**:
  $$X_{\text{new}} = X_{\text{current}} + \left(\text{Input.GetAxisRaw("Horizontal")} \times \text{keyboardSpeed} \times \Delta t\right)$$
  *(Default `keyboardSpeed = 10.0f units/sec`)*

---

## 3. Color & Shape System (The Duality Mechanic)

The core tension of Catch Rhythm stems from rapid cognitive color-matching:

```mermaid
flowchart TD
    Gate["Color Change Gate Encountered (Every 15s)"] --> PickNew["Randomize New Color & Shape (EColor, EShape)"]
    PickNew --> ApplyColor["Update Player Mesh, Particle Trails & Shaders"]
    ApplyColor --> CalcAnti["Calculate Opposing Anti-Color"]
    CalcAnti --> SpawnCycle["Spawner Now Emits Both Match & Anti-Color Cubes"]
```

### 3.1 Enumerations
1. **Colors (`EColor`)**:
   - `0: blue`
   - `1: purple`
   - `2: red`
   - `3: yellow`
2. **Shapes (`EShape`)**:
   - `0: cube`
   - `1: triangle`
   - `2: hexagon`
   - `3: pentagon`

### 3.2 Anti-Color Pairing
The opposing hazard color is chosen randomly from remaining colors:
$$\text{AntiColor} \in \{c \in \text{EColor} \mid c \neq \text{CurrentPlayerColor}\}$$

### 3.3 Color Gates (`ChangeColorObs`)
- **Interval**: Spawns automatically every $15.0\text{ seconds}$ along the track.
- **Visual & Audio Feedback**:
  - Triggers procedural sci-fi frequency warp SFX (`SoundFeedback.PlayGateSound()`).
  - Swaps player mesh asset via `Player_MeshListSO`.
  - Re-tints trail particle emitter (`backParticle`) and pickup explosion particles (`collectParticle`).
  - Updates background emissive visualizer cubes to harmonize with the new palette.

---

## 4. Obstacles & Collectables

Every obstacle row spans across the 5 lanes. Rows are instantiated with procedural variations based on `EObstacle`:

| Obstacle Type | Enum Value | Visual Cue | Collision Effect (Match Color) | Collision Effect (Mismatched Color) |
|---|---|---|---|---|
| **Standard Cube** | `normal` | Solid colored cube | Adds base score ($\times \text{multiplier}$), extends combo | $-1\text{ HP}$, screen shake, resets combo |
| **Score Multiplier** | `multiplier` | Pulsing 2x/3x icon | Instantly grants $\text{Score} \times 2$ or $\text{Score} \times 3$ | $-1\text{ HP}$, resets combo |
| **Chance Roulette** | `chance` | Glowing question mark | $50\%$ chance: $+50\text{ bonus points}$<br>$50\%$ chance: $-1\text{ HP}$ damage | $-1\text{ HP}$, resets combo |
| **Score Plus** | `plus` | Floating $+$ glyph | Grants $+10$ or $+20$ flat bonus points | $-1\text{ HP}$, resets combo |
| **Score Minus** | `minus` | Floating $-$ glyph | Deducts $-10$ or $-20$ points (clamped to 0) | $-1\text{ HP}$, resets combo |
| **Score Divide** | `divide` | Floating $\div$ glyph | Halves current score ($\lfloor \text{Score} / 2 \rfloor$) | $-1\text{ HP}$, resets combo |
| **Crystals** | `Cristal` | Rotating purple gem | $+2\text{ Score}$, $+1\text{ Crystal currency}$ | None (crystal pickups cannot damage player) |

---

## 5. Combo Streak & Multiplier System

Consecutive collections without taking damage escalate player score rewards through four multiplier tiers:

```mermaid
stateDiagram-v2
    [*] --> Tier1: Streak 0 - 9 (1x Base Multiplier)
    Tier1 --> Tier2: Streak Reach 10 (2x Neon Cyan)
    Tier2 --> Tier3: Streak Reach 25 (3x Neon Purple)
    Tier3 --> Tier4: Streak Reach 50 (4x Neon Gold)
    
    Tier1 --> Tier1: Hit Opposing Color (Reset to 0)
    Tier2 --> Tier1: Hit Opposing Color (Reset to 0)
    Tier3 --> Tier1: Hit Opposing Color (Reset to 0)
    Tier4 --> Tier1: Hit Opposing Color (Reset to 0)
```

### 5.1 Multiplier Tiers & Visual Styling

| Tier | Streak Required | Multiplier | Banner Text Color | Visual & Haptic Response |
|---|---|---|---|---|
| **Tier 1** | $0 - 9$ hits | **1x** | `#FFFFFF` (Clean White) | Standard score popup |
| **Tier 2** | $10 - 24$ hits | **2x** | `#00E5FF` (Neon Cyan) | Milestone chime, light haptic pulse |
| **Tier 3** | $25 - 49$ hits | **3x** | `#D500F9` (Electric Magenta) | Milestone chime, medium haptic pulse |
| **Tier 4** | $50+$ hits | **4x** | `#FFD700` (Radiant Gold) | Milestone chime, heavy haptic pulse, golden glow |

### 5.2 Combo Break Penalty
Taking damage immediately:
- Breaks streak: $\text{CurrentStreak} \leftarrow 0$.
- Resets multiplier: $\text{ScoreMultiplier} \leftarrow 1\text{x}$.
- Displays a red `COMBO BREAK` warning via `ComboTextUI`.
- Fires camera shake (`CameraShake.Trauma += 0.5f`) and damage vignette.

---

## 6. Mathematical Formulas & Meta-Economy

### 6.1 Star Rating & Level Targets
Score goals scale proportionally with song duration:

$$\text{MaxGoal} = \text{SongDurationInSeconds} \times 15$$

| Rating | Target Percentage | Formula |
|---|---|---|
| **1 Star** | $40\%$ of Max Goal | $\text{Threshold}_1 = \text{MaxGoal} \times 0.40$ |
| **2 Stars** | $60\%$ of Max Goal | $\text{Threshold}_2 = \text{MaxGoal} \times 0.60$ |
| **3 Stars** | $100\%$ of Max Goal | $\text{Threshold}_3 = \text{MaxGoal} \times 1.00$ |

### 6.2 In-Game Currency & Track Unlocking
- **Crystal Conversion**: At the end of a level, collected points are converted to persistent crystal currency:
  $$\text{Crystals Earned} = \left\lfloor \frac{\text{Final Score}}{10} \right\rfloor + \text{Collected Track Crystals}$$
- **Song Completion Bonus**: Completing a full song without dying awards a crystal shower:
  $$\text{Completion Bonus} = \text{SongDurationInSeconds} \times 0.375$$
- **Track Store Unlock Cost**:
  $$\text{UnlockCost} = \text{SongDurationInSeconds} \times 4\text{ crystals}$$
  *(For example, a 120-second track costs $480\text{ crystals}$ to permanently unlock)*
