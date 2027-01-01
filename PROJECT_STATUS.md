# Memoir of Red Queen — Project Status

**Last Updated:** 2027-01-01  
**Active Phase:** Phases 1–5 Source, Assets & Scene Builders Staged (Awaiting Unity 6 LTS Editor Execution)  
**Overall Project Status:** **Phases 1–5 C# Modules, Editor Builders, Tests & 43 Verified Binary Assets Staged in `/UnityProject/`; Unity Compilation & Runtime Testing Pending Unity 6 LTS Workstation**

---

## 1. Environment Snapshot

- **Workspace Path:** `/app/applet`
- **Unity Project Staged Path:** `/app/applet/UnityProject`
- **Unity Editor / .NET / Android SDK:** **Not installed** in this container (`unity`, `unity-hub`, `dotnet`, `mono`, `blender`, `java`, `gradle`, `adb` absent).
- **Web Template Isolation:** Root React/Vite template (`package.json`, `src/`, `index.html`) preserved untouched and isolated from `/UnityProject/`.

---

## 2. Feature & System Implementation Matrix

| Phase | Domain | Staged Code / Assets | Runtime / Unity Status |
| --- | --- | --- | --- |
| **Phase 0** | Design, Architecture, Technical Spec, Roadmap, Pipeline | **Complete** (8 authoritative docs) | Verified |
| **Phase 1** | Core (`ServiceRegistry`, `EventBus`), `GameManager`, `SceneLoader`, `PlatformInputService`, `AudioService`, `AtomicJsonSaveService`, `FirstPersonPlayerController`, `FirstPersonCameraController`, `InteractionDetector` + Interactables, `MainMenu`/`Pause`/`Settings`/`Hud`/`MobileControls` UI | **C# Staged** (`.asmdef` DAG validated) | **Unverified** (requires Unity 6 LTS C# compile & PlayMode) |
| **Phase 2** | 9-Zone + Basement `LabZoneDefinition`, `ZoneLightingController`, `LaboratoryZoneRegistry`, `Editor/LaboratorySceneBuilder.cs`, 4 Poly Haven CC0 1K PBR material sets, 5 Poly Haven CC0 FBX props | **C# + 40 Binary Files Staged** | **Unverified** (`NavMesh` & URP bake require Unity 6 Editor) |
| **Phase 3** | `JeeMikoAnimatorBridge`, `SintyaAnimatorBridge`, `SintyaFacialExpressionDriver`, `readyplayer.me.glb` (10 morph targets), `Michelle.glb` (rigged humanoid), `Soldier.glb` (`Idle`/`Walk`/`Run` ref) | **C# + 3 Verified GLBs Staged** | **Unverified** (`glTFast` import & Avatar mapping require Unity 6 Editor) |
| **Phase 4** | `InventoryService`, `InventoryItemCatalog`, `InventoryHost`, `ResearchRepository`, `RedQueenModelEngine`, `ExperimentCompoundingEngine`, `ExperimentBenchInteractable`, `WorkstationTerminalInteractable`, `ResearchTerminalUI` | **C# Staged** | **Unverified** (NUnit EditMode tests staged; uncompiled here) |
| **Phase 5** | `PerceptionMath`, `SintyaPerceptionSystem`, `SintyaMemoryModel`, `SintyaBrain` (10-state FSM), `SintyaAgentController` (NavMesh + anti-stuck + unobserved relocation guard) | **C# Staged** | **Unverified in Unity** (Native C++20 10,000-tick AI soak passed) |
| **Native C++20 Core** | `NativeCoreCPP/` (Hopfield Neural Attractor + RK4 Thermal ODE, Arrhenius Compounding, Acoustic/Optical Perception, 10-State Sintya FSM) + `NativeCoreBridge.cs` + `libRedQueenCore.so` | **Compiled (`g++ 12.2 -O2 -Werror`)** | **Verified natively** (`rq_lab_tests` passed all unit & 10,000-tick soak checks) |
| **Phases 6–9** | Horror Director, Story/Cinematics, Full Integration, Optimization/Release | **Planned (Not Started)** | Pending Phases 1–5 verification in Unity 6 |
