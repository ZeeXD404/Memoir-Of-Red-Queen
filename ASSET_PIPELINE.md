# Memoir of Red Queen — Asset Pipeline

**Policy:** *Memoir of Red Queen* requires genuine, properly licensed 3D models, PBR materials, animations, and audio. Temporary primitive geometry is permitted **only** for Phase 1–2 greyboxing and mechanics testing—never as final production assets.

---

## 1. Approved External Asset Sources

Verified official portals (specific item URLs must be added to `ASSET_REGISTRY.md` only when an individual asset is selected and inspected):

- **Unity Asset Store:** `https://assetstore.unity.com/` (Unity Asset Store EULA)
- **Fab:** `https://www.fab.com/` (Fab Standard License or creator-specified Creative Commons)
- **Sketchfab:** `https://sketchfab.com/` (Downloadable models only; verify CC0 or CC BY license per item)
- **Poly Haven:** `https://polyhaven.com/` (CC0 1.0 Public Domain models, PBR textures, HDRIs)
- **ambientCG:** `https://ambientcg.com/` (CC0 1.0 Public Domain PBR materials)
- **Mixamo:** `https://www.mixamo.com/` (Humanoid rigging & animations; verify Adobe Mixamo terms)
- **Freesound:** `https://freesound.org/` (Verify CC0 vs CC BY attribution requirement per audio file)
- **GitHub:** Open-source tools and MIT/CC0-licensed repositories (verify `LICENSE` file in repository before adoption)

---

## 2. Asset Intake & Verification Workflow

1. **Discovery & License Audit:** Verify commercial/game distribution rights, attribution obligations (`CC BY`), and absence of non-commercial (`NC`) or share-alike (`SA`) conflicts before downloading.
2. **Pre-Import Registration:** Record the item in `ASSET_REGISTRY.md` (`Asset ID`, `Name`, `Category`, `Source`, `Verified URL`, `License`, `Format`, `Size`, `Unity Compatibility`, and actual status).
3. **Staging & Inspection (`Assets/ThirdParty/`):**
   - Inspect scale (`1 Unity unit = 1 meter`, Y-up forward `+Z`).
   - Verify clean topology, non-overlapping lightmap UV (`UV2`) on static architecture, and reasonable polygon counts.
   - Generate or assign LOD levels (`LOD0`, `LOD1`, `LOD2`) for hero props and characters.
4. **URP Material Conversion:**
   - Convert legacy Standard/Specular materials to `Universal Render Pipeline/Lit`.
   - Pack Metallic/AO/Smoothness into URP Mask Maps where appropriate.
   - Configure Android platform texture overrides (`ASTC 6x6` / `ETC2`, max resolution `512–2048` by asset tier) so desktop 4K sources never bloat Android RAM/APK size.
5. **Audio Preparation:**
   - Trim leading/trailing silence; normalize peaks safely (`-1 dBFS`).
   - Set **Streaming** (Vorbis) for long ambience/music tracks; **Compressed In Memory** or **Decompress On Load** for short SFX/footsteps.
6. **Integration into `Assets/_Project/`:** Only move prefabs and processed assets into `_Project/Art/` or `_Project/Characters/` after passing collider, scale, material, and LOD checks.

---

## 3. Character & Rigging Standards (Jee Miko & Sintya)

- Both characters must use valid **Unity Humanoid Rigs** with verified bone mapping in the Avatar configurator.
- Target triangle budget: `18k–35k tris` (`LOD0`) for realistic proportions without overwhelming mobile vertex throughput.
- Facial blendshapes (jaw, eyelids, brows) should be preserved where supported by the source asset for Sintya's unsettling reactions.
- Note on external community formats (e.g., `.rbxm`/`.rbxmx`): non-Unity proprietary formats are not directly importable into Unity, require explicit license clearance and Blender conversion to `FBX`/`glTF`, and stylized/blocky proportions are unsuitable for *Memoir of Red Queen*'s realistic 3D visual target.

---

## 4. Target Texture & Polygon Budgets (Planning Baseline)

| Asset Tier | Max Texture Size (PC) | Max Texture Size (Android) | Polygon Budget (`LOD0`) |
| --- | --- | --- | --- |
| Main Characters (Jee Miko, Sintya) | 2048 px | 1024–2048 px | 18,000–35,000 tris |
| Primary Laboratory Architecture | 2048 px | 1024–2048 px | 200–2,500 tris / module |
| Hero Props (Terminals, Medical Bays, Apparatus) | 1024–2048 px | 512–1024 px | 2,000–10,000 tris |
| Small Props & Clutter | 512 px | 256–512 px | 150–1,200 tris |
