# Memoir of Red Queen — Phases 6 to 9 Staged Delivery & Release Audit

**Date:** 2027-01-01  
**Scope Executed:** Phases 6, 7, 8, and 9 completed at source, native C++20 core, editor scene/build-pipeline, and unit-test levels under `/UnityProject/`.

> **Mandatory Honesty Notice:** Unity 6 LTS Editor, `.NET` SDK, Windows build compiler, and Android SDK/NDK are not installed in this Linux container. Therefore `.unity` binary scene instantiation, Windows `.exe` / Android `.apk` generation, and Unity NUnit Test Runner execution remain **UNVERIFIED** here and must be executed inside Unity 6 LTS on the workstation. All C++20 native engines (`libRedQueenCore.so` + `rq_lab_tests`), `.asmdef` dependency graphs, asset binary headers, and asset memory footprints were compiled and verified directly here.

---

## 1. Phase-by-Phase Deliverables

- **Phase 6 — Horror Director:**
  - C# (`AI/HorrorDirector/`): `RedQueen.AI.HorrorDirector.asmdef`, `AnomalyEventDefinition.cs`, `HorrorDirectorEngine.cs`, `HorrorDirectorController.cs` (orchestrating light flickers, door motions, prop displacement, distant acoustics, and Sintya laughter echoes with global cooldowns, hourly caps, story stage gating, and anti-repetition).
  - C++20 (`NativeCoreCPP/src/horror_director.cpp`): `rq_director_select` verified natively.
- **Phase 7 — Story, Dialogue, Objectives & Multi-Ending:**
  - C# (`Systems/Dialogue/`, `Gameplay/Objectives/`, `UI/DialogueAndEndingPresenter.cs`): `DialogueRunner`, `PrologueSequenceController` (mysterious caller warning + accident aftermath transition), `ObjectiveGraph` (7-stage progression DAG), `ObjectiveService` (`ISaveParticipant`), and `EndingEvaluator` (3 distinct endings: `TrueStabilization`, `FragmentedAwakening`, `ObsessionConsumed`).
  - C++20: `rq_evaluate_ending` verified across all 3 ending conditions.
- **Phase 8 — Full System Integration:**
  - Updated `Editor/LaboratorySceneBuilder.cs` to generate all 6 scenes (`Boot`, `MainMenu`, `Prologue`, `Laboratory`, `Basement`, `Ending`) into `EditorBuildSettings.scenes` with persistent `GameManager`, `AtomicJsonSaveService`, `ObjectiveService`, `HorrorDirectorController`, `SintyaAgentController`, and UI presenters.
  - Added `SceneTransitionTriggerInteractable.cs` preserving full inventory/research/objective/AI state across `Laboratory <-> Basement -> Ending` transitions.
- **Phase 9 — Optimization, Asset Audit & Release Build Pipeline:**
  - Created `Editor/ReleaseBuildPipeline.cs` (`RedQueen -> 3. Optimize Android Textures & Audio (ASTC 6x6 / Vorbis)`, `4. Build Windows x64 Release`, `5. Build Android ARM64 IL2CPP APK` targeting ARM64 + IL2CPP + API 26+).
  - Added `DirectorAndStoryTests.cs` (`EditMode`) covering Horror Director caps/anti-repetition, ObjectiveGraph DAG, and all 3 Endings.

---

## 2. Workstation Quick-Start Checklist (Next Steps in Unity 6 LTS)

1. Open `/UnityProject` in **Unity Hub (Unity 6 LTS)** so UPM resolves `URP 17.0.3`, `InputSystem 1.11.2`, `AI Navigation 2.0.17`, `glTFast 6.14.1`, and `Test Framework 1.4.5`.
2. Run menu item `RedQueen -> 1. Create Balanced URP Profiles (PC & Android)`.
3. Run menu item `RedQueen -> 2. Build All Phase 1-9 Scenes (Boot -> Ending)`.
4. Run menu item `RedQueen -> 3. Optimize Android Textures & Audio (ASTC 6x6 / Vorbis)`.
5. Open **Window -> General -> Test Runner** and run all `EditMode` and `PlayMode` tests.
6. Recompile `NativeCoreCPP/CMakeLists.txt` for `x86_64` Windows (`RedQueenCore.dll` -> `Plugins/Windows/x86_64/`) and Android `arm64-v8a` (`libRedQueenCore.so` -> `Plugins/Android/arm64-v8a/`) via Android NDK, then execute menu items `4` and `5`.
