# Memoir of Red Queen — Development Roadmap

Development strictly follows Phases 0 through 9 in sequential order. No phase may be marked **COMPLETE** without verifiable evidence, passing tests, and an honest completion report.

---

## Roadmap Overview

| Phase | Title | Current Status | Primary Gate to Proceed |
| --- | --- | --- | --- |
| **Phase 0** | Foundation and Architecture | **In Progress (Blocked on Unity Bootstrap)** | Workspace audit & Phase 0 docs completed; Unity 6 LTS project initialization required on workstation. |
| **Phase 1** | Unity Project Initialization & Core Gameplay Foundation | Not Started | Phase 0 completion + Unity 6 LTS Editor availability. |
| **Phase 2** | Environment and World Development | Not Started | Phase 1 validated (movement, camera, interaction, save/load working). |
| **Phase 3** | Characters and Animation | Not Started | Phase 2 laboratory spatial layout & NavMesh baseline ready. |
| **Phase 4** | Research and Experiment Gameplay | Not Started | Phase 1–2 interaction, inventory, and lab stations ready. |
| **Phase 5** | Sintya AI | Not Started | Phase 2–4 (NavMesh, animations, stability parameter inputs). |
| **Phase 6** | Horror Director | Not Started | Phase 2 & 5 (world interactables + Sintya AI context). |
| **Phase 7** | Story and Cinematics | Not Started | Phase 3–6 (dialogue, objectives, research & ending conditions). |
| **Phase 8** | Full System Integration | Not Started | All Phase 1–7 modules implemented and individually tested. |
| **Phase 9** | Optimization, Testing, and Release Preparation | Not Started | Phase 8 end-to-end playthrough validated on PC & Android. |

---

## Detailed Phase Definitions

### Phase 0 — Foundation and Architecture
- **Scope:** Inspect workspace, audit available tools, define game design, modular C# architecture, URP Windows/Android specification, asset pipeline, asset registry, and roadmap. No game implementation.
- **Dependencies:** None.
- **Deliverables:** `GAME_DESIGN_DOCUMENT.md`, `PROJECT_ARCHITECTURE.md`, `TECHNICAL_SPECIFICATION.md`, `DEVELOPMENT_ROADMAP.md`, `ASSET_PIPELINE.md`, `ASSET_REGISTRY.md`, `PROJECT_STATUS.md`, `PHASE_0_REPORT.md`.
- **Acceptance Criteria:** Authoritative docs complete, zero fabricated files/results, risks & missing prerequisites documented transparently.
- **Known Limitations:** Unity 6 LTS Editor, `.NET`, Blender, and Android SDK are not installed in this container.

### Phase 1 — Unity Project Initialization & Core Gameplay Foundation
- **Scope:** Initialize Unity 6 LTS URP project, configure Assembly Definitions, Unity Input System (`Player`/`UI` maps + Android touch bridge), `CharacterController` FPS movement, FPS camera, modular `IInteractable` raycast system + temporary test fixtures, `GameState` lifecycle, Boot/MainMenu/Prologue/Laboratory greybox scenes, Pause/Settings UI, Audio foundation, and atomic JSON Save foundation.
- **Dependencies:** Phase 0 + Unity 6 LTS Editor & Android/Windows build support.
- **Tests:** EditMode tests (state transitions, save validation/serialization, interaction rules) + PlayMode tests (bootstrap, movement, camera clamp, pause/resume, save/load).
- **Acceptance Criteria:** Zero compile errors, passing EditMode/PlayMode tests, PC & Android input parity verified.

### Phase 2 — Environment and World Development
- **Scope:** Acquire, verify, and integrate licensed 3D laboratory & English town exterior assets; build the 9 functional laboratory zones + Basement; bake URP lighting, reflection probes, LODs, and Occlusion Culling; build NavMesh.
- **Dependencies:** Phase 1 + verified external environment assets in `ASSET_REGISTRY.md`.
- **Acceptance Criteria:** All zones navigable with zero missing materials/pink shaders, NavMesh baked cleanly, frame-time baseline profiled on PC and Android.

### Phase 3 — Characters and Animation
- **Scope:** Acquire, rig-verify, and integrate realistic 3D character models for Jee Miko and Sintya; build Animator Controllers, movement blending, interaction animations, and facial blendshape support where assets permit.
- **Dependencies:** Phase 2 + verified character & animation assets.
- **Acceptance Criteria:** Valid Humanoid Avatars without rig distortion, smooth animation transitions, zero primitive placeholder characters.

### Phase 4 — Research and Experiment Gameplay
- **Scope:** Implement Inventory system, interactive documents/records, workstation computers, Red Queen model tuning interface, reagent/ingredient gathering, compounding & stabilization testing with realistic failure consequences.
- **Dependencies:** Phase 1–2.
- **Acceptance Criteria:** Experiments depend deterministically on inputs and lab state, failures affect Sintya stability, inventory & research states persist across Save/Load.

### Phase 5 — Sintya AI
- **Scope:** Implement Sintya's 10-state FSM, visual/acoustic/lighting perception, behavioral memory, cooldowns, stability coupling, NavMesh recovery, and attack/recovery logic.
- **Dependencies:** Phase 2–4.
- **Acceptance Criteria:** Zero unintended teleportation, zero stuck navigation states, stability shifts visibly alter behavior/audio/threat level; PlayMode AI state tests pass.

### Phase 6 — Horror Director
- **Scope:** Implement context-aware Horror Director governing anomalies, lighting faults, CCTV interference, sounds, displaced objects, and Sintya appearances with priority, cooldown, distance, mission, and anti-repetition constraints.
- **Dependencies:** Phase 2 & Phase 5.
- **Acceptance Criteria:** Events never fire without contextual eligibility, anti-repetition verified over extended soak tests.

### Phase 7 — Story and Cinematics
- **Scope:** Implement Prologue narrative (threat call, accident framing), Jee Miko logs/monologues, environmental storytelling beats, objective progression graph, and branching endings.
- **Dependencies:** Phase 3–6.
- **Acceptance Criteria:** Complete narrative arc playable from Prologue through Ending without dead-end quest states.

### Phase 8 — Full System Integration
- **Scope:** End-to-end integration of all systems across `Boot → MainMenu → Prologue → Laboratory → Basement → Ending`, full Save/Load round-trip across every state, cross-platform UI/input soak testing.
- **Dependencies:** Phase 1–7.
- **Acceptance Criteria:** Zero blocker bugs, save/load preserves world/inventory/research/Sintya state across scene transitions.

### Phase 9 — Optimization, Testing, and Release Preparation
- **Scope:** Texture/mesh/audio compression audits, shader variant stripping, Addressables packaging (if required for Android size budget), multi-tier Android hardware thermal/RAM/FPS testing, Windows x64 build & QA sign-off.
- **Dependencies:** Phase 8 + physical Windows & Android test devices.
- **Acceptance Criteria:** Verified standalone Windows x64 build and signed ARM64 Android APK tested on actual hardware with documented performance metrics.
