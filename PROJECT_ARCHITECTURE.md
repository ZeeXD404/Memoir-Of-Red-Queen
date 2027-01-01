# Memoir of Red Queen — Project Architecture

**Document Status:** Phase 0 Authoritative Architecture Blueprint  
**Target Engine:** Unity 6 LTS (URP)  
**Target Platforms:** Windows PC & Android (Single Codebase)  
**Current Implementation Status:** Blueprint only — no Unity project or C# scripts created in this Phase 0 assessment.

---

## 1. Architectural Principles

1. **Strict Modularity & Assembly Separation:** Systems will be partitioned into clean Unity Assembly Definitions (`.asmdef`) so dependency direction is enforced by the compiler.
2. **No God Objects & Minimal Static State:** No monolithic `GameManager` holding physics, AI, inventory, dialogue, and UI logic. Bootstrapped services communicate through explicit interfaces and typed C# events.
3. **Platform-Agnostic Gameplay:** Gameplay modules (`Player`, `Camera`, `Interaction`, `Inventory`, `Research`) never read `Keyboard.current` or `Touchscreen.current` directly; they consume an abstract `IInputStateSource`.
4. **Data-Driven Configuration:** Speeds, stability curves, experiment recipes, horror event weights, and platform URP profiles reside in `ScriptableObject` assets and structured data files—never scattered magic numbers.
5. **Independent Testability:** Pure state machines, save serialization/validation, experiment math, and horror director scoring are decoupled from `MonoBehaviour` lifecycles so they can be verified in Unity EditMode tests.

---

## 2. Planned Unity Project Folder Structure

```text
Assets/
  _Project/
    Art/
      Characters/
      Environments/
      Props/
      Materials/
      Textures/
      VFX/
    Audio/
      Ambience/
      Music/
      SFX/
      Voice/
    Characters/
      JeeMiko/
      Sintya/
    Gameplay/
      Player/
      Interaction/
      Inventory/
      Research/
      Experiments/
      Objectives/
    AI/
      SintyaAI/
      Perception/
      HorrorDirector/
    Systems/
      Core/
      Input/
      Camera/
      Save/
      Audio/
      Dialogue/
      Events/
      GameManager/
      ContentDelivery/
    UI/
      MainMenu/
      HUD/
      PauseMenu/
      Inventory/
      Research/
      Settings/
      MobileControls/
    Settings/
      PC/
      Android/
  Scenes/
    Boot/
    MainMenu/
    Prologue/
    Laboratory/
    Basement/
    Ending/
  ThirdParty/
  Tests/
    EditMode/
    PlayMode/
Packages/
ProjectSettings/
```

*(Note: Existing web starter files in the current workspace such as `src/`, `package.json`, `vite.config.ts` are artifacts of the AI Studio container template and are NOT part of the target Unity game architecture.)*

---

## 3. Core Subsystems & Responsibilities

| Subsystem | Planned Module | Core Responsibilities | Key Interfaces / Contracts |
| --- | --- | --- | --- |
| **Core Game & Bootstrap** | `Systems/Core`, `Systems/GameManager` | Service initialization, validated `GameState` lifecycle (`Initializing`, `MainMenu`, `Loading`, `Playing`, `Paused`, `GameOver`, `Transitioning`), safe `Time.timeScale` recovery, async scene routing. | `IGameStateService`, `ISceneLoader`, `ServiceRegistry` |
| **Platform Input** | `Systems/Input` | Unity Input System (`Player` & `UI` action maps), PC keyboard/mouse bindings, Android virtual joystick/swipe bridge, modal input locking. | `IInputStateSource`, `IMobileInputSink` |
| **Player & Camera** | `Gameplay/Player`, `Systems/Camera` | `CharacterController` locomotion (walk, sprint, crouch, gravity, ground check, smoothing), pitch-clamped mouse/touch look, subtle optional head-bob, interaction/cinematic locks. | `IPlayerLockController` |
| **Interaction & Environment** | `Gameplay/Interaction` | Camera raycast detector (throttled), context payload, doors, light switches, power panels, CCTV, terminals, inspectables. | `IInteractable`, `InteractionContext` |
| **Inventory & Research** | `Gameplay/Inventory`, `Gameplay/Research` | Configurable slot/weight limits, reagents, tools, documents, key items, terminal log reader, Red Queen model tuning, hypothesis testing. | `IInventoryService`, `IResearchRepository` |
| **Experiments & Stabilization** | `Gameplay/Experiments` | Compounding logic driven by actual input proportions and lab conditions (power/temperature), probabilistic + deterministic failure modes affecting Sintya. | `IExperimentEvaluator`, `IStabilitySink` |
| **Sintya AI** | `AI/SintyaAI`, `AI/Perception` | 10-state FSM, visual/acoustic/light perception, behavioral memory, cooldowns, NavMesh navigation safeguards (anti-stuck/anti-teleport). | `ISintyaStateProvider`, `IPerceptionSensor` |
| **Horror Director** | `AI/HorrorDirector` | Contextual anomaly scheduler with priority scoring, cooldowns, frequency caps, distance bounds, story compatibility, anti-repetition. | `IAnomalyEvent`, `IHorrorContextProvider` |
| **Story & Dialogue** | `Systems/Dialogue`, `Gameplay/Objectives` | Phone call sequences, Jee monologue triggers, objective state graph, multi-ending evaluation. | `IObjectiveService`, `IDialogueRunner` |
| **Audio System** | `Systems/Audio` | Unity Audio Mixer routing, bus volume persistence, 3D spatial attenuation, surface-aware footsteps, streaming ambience. | `IAudioService` |
| **Save & Load** | `Systems/Save` | Versioned JSON DTOs (no `GameObject` references), SHA-256 payload integrity check, atomic `.tmp` → `.bak` write, corruption fallback. | `ISaveService`, `SaveData` |
| **UI & Cinematics** | `UI/*` | Adaptive PC/Android canvas scaling, Main Menu, Pause Menu, Settings, HUD prompts, research terminals, optional Timeline cinematics. | Event-driven view presenters |

---

## 4. Dependency Graph & Anti-Cycle Rules

```text
                [ UI Layer (MainMenu / HUD / Pause / Research / MobileControls) ]
                                        │  reads events / calls service interfaces
                                        ▼
                       [ Systems/Core · Systems/Events (Zero gameplay deps) ]
                         ▲              ▲               ▲               ▲
                         │              │               │               │
        [ Player & Interaction ]   [ Inventory &   [ Sintya AI &   [ Save, Audio,
          & Environment            Research &       Horror          Input, Scene,
                                   Experiments ]    Director ]      Dialogue ]
```

**Mandatory Rules:**
1. `Systems/Core` and `Systems/Events` have **zero** dependencies on Gameplay, AI, or UI assemblies.
2. `AI/SintyaAI` never references `UI` or `Inventory` directly; it reacts to domain events (`NoiseEmitted`, `ExperimentCompleted`, `PowerChanged`) and exposes read-only telemetry.
3. `Gameplay/Experiments` never manipulates `SintyaAI` internal states directly; it submits stability/stimulus deltas through `IStabilitySink` or domain events.
4. `Systems/Save` serializes pure C# DTOs only and pulls snapshots through registered state providers rather than holding scene object references.
