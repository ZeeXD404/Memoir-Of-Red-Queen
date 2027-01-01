# Memoir of Red Queen — Technical Specification

**Target Engine:** Unity 6 LTS (`6000.0.x LTS` — exact patch version will be locked in `ProjectSettings/ProjectVersion.txt` once initialized in Unity Hub)  
**Render Pipeline:** Universal Render Pipeline (URP)  
**Scripting Runtime:** C# (.NET Standard 2.1)  
**Target Platforms:** Windows PC (`StandaloneWindows64`) & Android (`ARM64`, `IL2CPP`)

---

## 1. Current Environment & Tooling Audit

Inspection performed directly on `/app/applet` at Phase 0 start:

| Component | Actual Observation | Technical Implication |
| --- | --- | --- |
| **Workspace Contents** | React/Vite/Node.js starter template (`package.json`, `vite.config.ts`, `tsconfig.json`, `index.html`, `metadata.json`, `src/App.tsx`, `src/main.tsx`, `src/index.css`, `bun.lock`, `dist/`) | **No Unity project exists.** `Assets/`, `Packages/`, and `ProjectSettings/` are absent. |
| **Unity Editor / Unity Hub** | Not installed (`unity`, `unity-hub`, `Unity` not found in `PATH`, `/opt`, or `/root`) | Cannot initialize `.unity` scenes, `.asset` files, `.meta` GUIDs, or verify Unity compilation locally. |
| **.NET / Mono / MSBuild** | Not installed (`dotnet`, `mono`, `mcs`, `msbuild` not found) | Cannot run standalone C# compiler checks in this container. |
| **Android Build Toolchain** | Not installed (`java`, `javac`, `gradle`, `adb` not found) | Cannot build, sign, install, or profile Android APKs here. |
| **Blender** | Not installed | Cannot convert or inspect 3D meshes / `.rbxm` files locally. |
| **Git & Git LFS** | `git` installed (`/usr/bin/git`), no `.git` repository initialized; `git-lfs` not installed | Version history and large binary asset tracking are not yet initialized. |
| **Host Specs** | Linux x86_64 container, 4.0 GiB RAM (3.4 GiB available), 252 GiB disk free | 4.0 GiB RAM is below Unity 6 Editor + Android IL2CPP recommended workstation memory (≥ 16 GiB RAM). |
| **Network** | Outbound HTTPS reachable (`https://assetstore.unity.com` returned `HTTP/2 200`) | External documentation and official asset portals can be verified, though no 3D assets have been downloaded. |

---

## 2. Planned Unity Package Dependencies (`Packages/manifest.json`)

*(To be resolved by Unity Package Manager upon Unity 6 LTS initialization; exact patch versions must be verified inside Unity Editor.)*

| Package ID | Purpose | Justification |
| --- | --- | --- |
| `com.unity.render-pipelines.universal` | URP rendering for PC & Android | Mandatory pipeline supporting balanced realistic visuals across desktop and mobile. |
| `com.unity.inputsystem` | Cross-platform input actions | Unified `Player` and `UI` action maps for Keyboard/Mouse and Android Touch. |
| `com.unity.ai.navigation` | NavMesh surface & runtime pathing | Required for Sintya AI navigation across laboratory zones. |
| `com.unity.ugui` (includes TMP in Unity 6) | Responsive HUD, Menus, Terminal UI | Mature DPI/safe-area scaling across 16:9 PC and wide Android aspect ratios. |
| `com.unity.test-framework` | EditMode & PlayMode automated tests | Required for Phase 1–9 quality gates and CI validation. |
| `com.unity.cinemachine` *(Evaluate in Phase 1/3)* | Camera blending / Prologue framing | Include only if justified for multi-camera transitions; core FPS look remains lightweight custom C#. |
| `com.unity.addressables` *(Evaluate in Phase 2/9)* | Modular content & memory streaming | Recommended if laboratory/chapter asset footprint requires splitting local vs downloadable packs for Android. |

---

## 3. URP Configuration Strategy (Windows PC vs Android)

Both platforms share one project and scene hierarchy, swapping URP Pipeline Assets via Unity Quality Levels:

| Setting | `URP_Windows_Balanced` | `URP_Android_Balanced` | `URP_Android_Performance` (Fallback) |
| --- | --- | --- | --- |
| **Render Scale** | `1.0` | `0.85` (adaptive `0.75–1.0`) | `0.70` |
| **HDR** | Enabled | Enabled (R11G11B10 fallback safe) | Disabled |
| **Anti-Aliasing** | SMAA / MSAA 2x | MSAA 2x (optional toggle) | Disabled / FXAA |
| **Main Light Shadow Res** | `2048` | `1024` | `512` |
| **Shadow Distance** | `35 m` | `18 m` | `12 m` |
| **Shadow Cascades** | `2` | `1` | `1` |
| **Additional Lights** | Per-pixel (max 4/object) | Per-pixel (max 2/object) | Per-vertex (max 1) |
| **SSAO** | Enabled (Low/Med) | Disabled (rely on Baked AO) | Disabled |
| **Post-Processing** | ACES Tonemapping, Bloom, Vignette, Color Grading, subtle Film Grain | ACES Tonemapping, Low-res Bloom, Vignette, Color Grading | Neutral Tonemapping, Color Grading |
| **Lighting Strategy** | Mixed + Baked GI | Primarily Baked GI + 1 realtime flashlight/emergency shadow caster | Baked GI only |
| **Texture Compression** | BC7 / DXT5 | ASTC 6x6 (ETC2 fallback) | ASTC 8x8 / ETC2 |
| **Graphics API** | Direct3D 11 / Vulkan | Vulkan (primary), OpenGLES 3.2 (fallback) | OpenGLES 3.2 / Vulkan |
| **Target Frame Rate** | 60 FPS (VSync / configurable) | 30–60 FPS thermal-aware | 30 FPS stable |

---

## 4. Platform-Specific Technical Requirements

### 4.1 Windows PC
- Input: Keyboard + Mouse (`CursorLockMode.Locked` during gameplay, `None` in menus).
- Settings: Screen resolution selector, Fullscreen/Windowed/Borderless mode, graphics quality tier, mouse sensitivity, Audio Mixer channel volumes.

### 4.2 Android
- Architecture: `ARM64` with `IL2CPP` scripting backend (64-bit mandatory, better C# performance).
- Minimum / Target API: Target Android 8.0+ (API 26+) minimum, latest installed SDK (API 34/35) target.
- Input & Safe Area: Separate mobile HUD overlay respecting device cutouts (`Screen.safeArea`), virtual left-stick movement, right-side swipe camera look, discrete Sprint/Crouch/Interact/Pause buttons.
- Lifecycle & Memory: Handle `OnApplicationPause` / `OnApplicationFocus` cleanly (auto-pause gameplay without losing state), compress audio/textures aggressively, avoid per-frame GC allocations in `Update()` and raycast loops.

---

## 5. Audio Architecture

Unity `AudioMixer` bus structure:
- `Master`
  - `Ambience` (Vorbis streaming; laboratory HVAC, rain, distant hum)
  - `Music` (Vorbis streaming; psychological tension layers)
  - `SFX_World` (3D spatial; doors, switches, alarms, machinery)
  - `SFX_Player` (footsteps modulated by physical surface tag, interaction clicks)
  - `SFX_Sintya` (3D spatial logarithmic rolloff; breathing, laughter, footsteps, vocal cues)
  - `Voice` (phone dialogue, Jee Miko monologues)
  - `UI` (2D non-spatial menu/terminal feedback)

---

## 6. Save & Persistence Specification

- **Format:** Structured UTF-8 JSON wrapped with schema version (`saveVersion`), UTC timestamp, and SHA-256 payload checksum.
- **Separation of Concerns:** Pure DTO models (`GameSaveData`) with zero Unity `GameObject`/`Transform` references.
- **Atomic Persistence:** Write to `<slot>.tmp` → verify → rotate existing slot to `<slot>.bak` → rename `.tmp` to `<slot>.json`. Corrupted primary files automatically fall back to `.bak` with explicit error reporting.
- **Extensibility:** Built from Phase 1 onward to hold player transform, active scene, story/objective flags, inventory items, research records, Red Queen parameters, Sintya stability/memory snapshot, and world interactable states.

---

## 7. Performance & Quality Guardrails

- **No Premature Claims:** No FPS, memory footprint, or APK size targets are claimed as achieved prior to real device profiling.
- **Zero-Allocation Hot Paths:** Use throttled raycasts (e.g., 20 Hz for interaction detection), cached component references, and `List` reuse in AI perception queries.
- **Lightmap & Culling Discipline:** Bake static laboratory lighting, author LOD groups (`LOD0`/`LOD1`/`LOD2`) for complex props/characters, and configure Occlusion Culling across enclosed laboratory rooms.
