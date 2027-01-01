# Memoir of Red Queen — Game Design Document (GDD)

**Document Version:** 0.1.0 (Phase 0 Authoritative Design)  
**Target Engine:** Unity 6 LTS (Universal Render Pipeline)  
**Target Platforms:** Windows PC & Android (Single Unified Codebase)  
**Genre:** Psychological Horror · Survival Horror · Mystery · Science Fiction  
**Visual Direction:** Realistic 3D (Balanced Quality & Performance)

> **Honesty & Scope Note:** This document defines the authoritative design specification for *Memoir of Red Queen*. Per Phase 0 rules, gameplay systems and scenes have **not** been implemented yet.

---

## 1. High-Concept Vision

*Memoir of Red Queen* is a first-person realistic 3D psychological and survival horror game about grief, scientific obsession, and loss of control. Unlike traditional corridor horror built around repetitive key hunts and scripted jumpscares, the player must operate a multi-room private research laboratory—investigating records, synthesizing biological/neural stabilization formulas, refining the **Red Queen** AI model, and managing environmental conditions while **Sintya** exhibits increasingly autonomous, unpredictable, and dangerous behavior.

---

## 2. Story & Narrative Pillar

### 2.1 Characters
- **Jee Miko (Protagonist / Player):** An Indonesian scientist and university professor living in a quiet English town. Creator of the **Red Queen** artificial intelligence architecture. Driven from rational inquiry into destructive obsession after losing his wife.
- **Sintya (Deceased Wife / Autonomous Subject):** Jee's wife, killed in a truck collision while travelling to meet him. Brought to Jee's private laboratory where neural records, Red Queen computational models, and biological/chemical experimentation produce inexplicable post-mortem animation and anomalous hostility.
- **The Mysterious Caller (Antagonist Catalyst):** An unidentified man who telephoned Jee before the accident, threatening him to halt Red Queen development—linking corporate/external conspiracy to Sintya's fatal crash.

### 2.2 Narrative Progression
1. **Inciting Threat & Loss (Prologue):** Jee's life in the small English town, the warning phone call regarding Red Queen, his refusal to abandon research, and Sintya's fatal truck accident.
2. **Descent into Obsession:** Jee transfers Sintya's body to his private laboratory complex and connects biological maintenance equipment to Red Queen neural reconstruction models.
3. **Escalating Anomaly:** Sintya begins showing unexplained phenomena:
   - Subtle, unprompted physical movement.
   - Sudden laughter without external stimulus.
   - Unexplained relocation between containment/observation spaces when unobserved.
   - Brief moments of apparent awakening or human-like mimicry.
   - Escalating unpredictability, hostility, and lethal aggression.
4. **Investigation & Discovery:** Through laboratory logs, computer terminals, audio/CCTV records, and experimental outcomes, the player uncovers what Red Queen is actually reconstructing—and whether Sintya is returning, malfunctioning, or hosting something else entirely.

---

## 3. Core Gameplay Loop (Non-Linear & Consequential)

The game explicitly rejects "walk → press E → watch cutscene" design. Every core mechanic feeds into a closed, risk-driven loop:

1. **Explore & Investigate:** Navigate a multi-zone private laboratory and restricted basement areas, managing lighting, power routing, locked doors, and surveillance feeds.
2. **Gather & Analyze Evidence:** Collect physical research materials, chemical/biological reagents, access keycards/tools, read lab records, and query workstation terminals.
3. **Formulate & Experiment:**
   - Operate scientific apparatus and compounding instruments.
   - Run **Red Queen** model iterations and analyze neural telemetry.
   - Formulate stabilizing compounds for Sintya based on documented clues and real experiment parameters (incorrect mixtures or unstable power conditions cause negative side effects rather than auto-succeeding).
4. **Monitor & Survive Sintya:**
   - Observe Sintya's stability, posture, vocalizations, and location via direct sight or observation/CCTV systems.
   - Adjust player noise, light exposure, and lab environment to avoid triggering aggressive states while executing time-sensitive procedures.
5. **Consequence & Progression:** Experimental outcomes alter Sintya's stability, unlock restricted areas, update Red Queen's capabilities, and shape story outcomes.

---

## 4. Planned Laboratory Environment & Scene Structure

| Scene | Role | Key Gameplay Purpose |
| --- | --- | --- |
| **Boot** | Entry / Service Init | Initializes core services, settings, save validation, and platform input mode. |
| **MainMenu** | Front End | New Game, Continue (validates saved slots), Settings (PC & Android), Exit. |
| **Prologue** | Narrative Setup | English town residence/exterior slice, phone threat sequence, transition to obsession. |
| **Laboratory** | Primary Gameplay Hub | Interconnected research hall, experiment bay, material storage, medical bay, control room, server/computer room, observation room, and Sintya's suite. |
| **Basement** | Restricted / High-Tension Zone | Backup power systems, deep storage, secondary neural hardware, escalating anomaly risk. |
| **Ending** | Resolution | Branching narrative conclusions determined by Sintya's stabilization outcome, Red Queen model state, and player discoveries. |

---

## 5. Sintya AI Behavior Design

Sintya is designed as a context-aware, state-driven entity rather than a constant pursuit bot.

### Planned Behavioral States
1. `Dormant` — Physically inactive; reacts subtly to proximity or system surges.
2. `Resting` — Low-activity baseline; exhibits minor involuntary twitches or breathing-like motion.
3. `Awakening` — Transitional awareness; heightened sensitivity to sound and light.
4. `Wandering` — Non-hostile, unsettling relocation across accessible zones.
5. `Investigating` — Moves toward noise sources, disturbed doors, or light changes.
6. `Following` — Shadowing behavior at range; psychological pressure without immediate attack.
7. `Aggressive` — Warning vocalizations/postures triggered by instability or intrusion.
8. `Pursuing` — Active search and chase when target is confirmed.
9. `Attacking` — Close-range lethal/damaging engagement with telegraphing and recovery windows.
10. `Stabilized` — Calmed state achieved temporarily or permanently via valid treatment/formula.

### Decision Inputs
- Player distance & movement speed/stance (crouch vs sprint noise).
- Acoustic events (footsteps, dropped objects, machinery activation).
- Visual line of sight & ambient light intensity.
- Sintya's current stability parameter & recent experiment outcomes.
- Power/environmental disruptions & historical player interactions.

---

## 6. Horror Director Design

An independent **Horror Director** orchestrates atmospheric pacing without relying on cheap, repetitive jumpscares:
- **Managed Events:** Distant unexplained noises, shadow movements, localized lighting flicker/failure, CCTV static/glitches, subtle prop displacement, door state changes, and timed Sintya appearances/disappearances.
- **Anti-Spam Controls:** Every anomaly event defines contextual trigger conditions, priority score, per-event and global cooldowns, hourly frequency caps, minimum/maximum distance thresholds, story/mission compatibility, and anti-repetition tracking.

---

## 7. Platform Parity & Controls

One Unity 6 LTS codebase powers both **Windows PC** and **Android**:
- **Windows PC:** Keyboard (`WASD`, `Shift` sprint, `Ctrl` crouch, `E` interact, `Esc` pause) + Mouse look, adjustable resolution, fullscreen/windowed toggle, graphics presets.
- **Android:** Adaptive virtual joystick, touch-swipe camera look, dedicated Sprint/Crouch/Interact/Pause HUD controls positioned cleanly outside the central viewport, thermal/battery-conscious URP quality scaling.

---

## 8. Visual & Audio Direction

- **Visual:** Grounded realism—wet English night exteriors, clinical brushed steel, concrete, glass observation partitions, subtle volumetric-like fog (URP-safe), controlled darkness, and realistic PBR roughness/normal detail.
- **Audio:** Directional spatial 3D audio routed through Unity Audio Mixer buses (`Master`, `Ambience`, `Music`, `SFX_Player`, `SFX_World`, `SFX_Sintya`, `Voice`, `UI`). Silence and subtle mechanical hums carry as much tension as active cues.
