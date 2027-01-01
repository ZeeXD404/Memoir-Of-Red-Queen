# Memoir of Red Queen — Asset Registry

**Registry Status:** Phases 1–5 Asset Acquisition & Staging Active  
**Honesty Policy:** Every `Downloaded` entry below refers to a physical binary file present under `UnityProject/Assets/ThirdParty/`, verified by file header/format inspection. `Import Status` remains `Not Imported (Pending Unity 6 Editor)` until opened inside Unity 6 LTS.

---

## Downloaded & Verified Assets (Staged in `UnityProject/Assets/ThirdParty/`)

| Asset ID | Name / Slot | Category | Source | Verified URL | License | Format | Size (Bytes) | Verification | Download Status | Import Status |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| `TEX-001` | Concrete Floor 02 (Diff/Nor/Rough/AO) | PBR Texture | Poly Haven | https://polyhaven.com/a/concrete_floor_02 | CC0 1.0 Public Domain | 1K JPG (4 maps) | 1,664,381 | JPEG header verified (`ffd8ffe0`) | **Downloaded** | Pending Unity 6 |
| `TEX-002` | Brushed Concrete (Diff/Nor/Rough/AO) | PBR Texture | Poly Haven | https://polyhaven.com/a/brushed_concrete | CC0 1.0 Public Domain | 1K JPG (4 maps) | 3,110,898 | JPEG header verified (`ffd8ffe0`) | **Downloaded** | Pending Unity 6 |
| `TEX-003` | Anti-Skid Lab Tiles (Diff/Nor/Rough/AO) | PBR Texture | Poly Haven | https://polyhaven.com/a/anti_skid_tiles | CC0 1.0 Public Domain | 1K JPG (4 maps) | 2,544,799 | JPEG header verified (`ffd8ffe0`) | **Downloaded** | Pending Unity 6 |
| `TEX-004` | Blue Metal Plate (Diff/Nor/Rough/AO/Metal) | PBR Texture | Poly Haven | https://polyhaven.com/a/blue_metal_plate | CC0 1.0 Public Domain | 1K JPG (5 maps) | ~2,900,000 | JPEG header verified (`ffd8ffe0`) | **Downloaded** | Pending Unity 6 |
| `PRP-101` | Hanging Industrial Lamp + 1K PBR Maps | Lighting Prop | Poly Haven | https://polyhaven.com/a/hanging_industrial_lamp | CC0 1.0 Public Domain | FBX + PNG (4 maps) | 329,244 (FBX) | Kaydara FBX Binary verified | **Downloaded** | Pending Unity 6 |
| `PRP-102` | Articulated Desk Lamp Arm 01 + 1K PBR Maps | Desk Prop | Poly Haven | https://polyhaven.com/a/desk_lamp_arm_01 | CC0 1.0 Public Domain | FBX + PNG (4 maps) | 2,304,508 (FBX) | Kaydara FBX Binary verified | **Downloaded** | Pending Unity 6 |
| `PRP-103` | Laboratory Drawer Cabinet + 1K PBR Maps | Furniture Prop | Poly Haven | https://polyhaven.com/a/drawer_cabinet | CC0 1.0 Public Domain | FBX + PNG (4 maps) | 757,244 (FBX) | Kaydara FBX Binary verified | **Downloaded** | Pending Unity 6 |
| `PRP-104` | Reagent / Bleach Bottle + 1K PBR Maps | Reagent Prop | Poly Haven | https://polyhaven.com/a/bleach_bottle | CC0 1.0 Public Domain | FBX + PNG (3 maps) | 141,132 (FBX) | Kaydara FBX Binary verified | **Downloaded** | Pending Unity 6 |
| `PRP-105` | Lab Binder Notebook + 1K PBR Maps | Research Prop | Poly Haven | https://polyhaven.com/a/binder_notebook | CC0 1.0 Public Domain | FBX + PNG (4 maps) | 572,188 (FBX) | Kaydara FBX Binary verified | **Downloaded** | Pending Unity 6 |
| `CHR-001` | Jee Miko Base Humanoid (`readyplayer.me.glb`) | Character | Three.js Examples (GitHub) | https://github.com/mrdoob/three.js/blob/dev/examples/models/gltf/readyplayer.me.glb | Unlicensed / Sample Asset (Staged per user waiver) | GLB (`glTF 2.0`) | 1,838,884 | GLB v2 verified: 78 nodes, 10 meshes, 1 skin, 10 morph targets | **Downloaded** | Pending Unity 6 (`glTFast`) |
| `CHR-002` | Sintya Base Humanoid (`Michelle.glb`) | Character / AI | Three.js Examples (GitHub / Mixamo sample) | https://github.com/mrdoob/three.js/blob/dev/examples/models/gltf/Michelle.glb | Unlicensed / Sample Asset (Staged per user waiver) | GLB (`glTF 2.0`) | 3,276,888 | GLB v2 verified: 67 nodes, 1 skin, 2 embedded clips (`SambaDance`, `TPose`) | **Downloaded** | Pending Unity 6 (`glTFast`) |
| `CHR-003` | Rigged Locomotion Reference (`Soldier.glb`) | Character / Anim Ref | Three.js Examples (GitHub) | https://github.com/mrdoob/three.js/blob/dev/examples/models/gltf/Soldier.glb | Unlicensed / Sample Asset (Staged per user waiver) | GLB (`glTF 2.0`) | 2,160,468 | GLB v2 verified: 68 nodes, 2 skins, 4 clips (`Idle`, `Run`, `TPose`, `Walk`) | **Downloaded** | Pending Unity 6 (`glTFast`) |

---

## Remaining External Assets Requiring Workstation / Account Download (Phases 2–3 Polish)

| Asset ID | Slot | Source Portal | Reason Not Bundled Here | Status |
| --- | --- | --- | --- | --- |
| `ENV-001` | English Town Exterior Slice (Prologue) | https://www.fab.com/ | Requires Fab account authentication | Not Downloaded |
| `ANM-001` | Extended Horror / Twitch / Limp / Crouch Clips | https://www.mixamo.com/ | Requires Adobe account download; `Soldier.glb` provides base `Idle`/`Walk`/`Run` clips | Not Downloaded |
| `AUD-001` | Lab Ambience, Medical Heartbeat, Sintya Laughter, Footsteps | https://freesound.org/ | Requires Freesound selection/API auth; Audio routing & bank architecture implemented in C# | Not Downloaded |
