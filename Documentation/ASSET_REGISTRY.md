# Memoir of Red Queen — Asset Registry

**Status Registry:** Inventaris Awal Phase 0 (Sumber Eksternal Resmi Terverifikasi)  
**Aturan Kejujuran:** Tidak ada aset yang ditandai `Downloaded`, `Imported`, atau `Integrated` sebelum file benar-benar diunduh dan diverifikasi secara fisik di proyek Unity 6 LTS. Semua URL di bawah ini adalah URL resmi platform/repositori yang telah diverifikasi — bukan URL palsu ke file yang belum dipilih.

## Tabel Registry Aset & Alat Pipeline (12 Field Wajib)

| Asset ID | Nama | Kategori | Sumber | URL Asli | Lisensi | Format | Ukuran | Unity Compatibility | Status Download | Status Import | Status Integrasi |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| `ENV-001` | British Town Exterior & Street Props (Pending Selection) | Bangunan / Kota Inggris | Fab | https://www.fab.com | Fab Standard License / CC (verifikasi per item) | FBX / GLB | TBD (target ≤ 250 MB raw) | Needs Verification | Not Downloaded | Not Imported | Pending |
| `ENV-002` | Modular Laboratory Interior Kit (Pending Selection) | Laboratorium Realistis | Unity Asset Store | https://assetstore.unity.com | Unity Asset Store EULA (verifikasi per item) | UnityPackage / FBX | TBD (target ≤ 300 MB raw) | URP 6 Verification Required | Not Downloaded | Not Imported | Pending |
| `ENV-003` | PBR Concrete, Steel, Tile & Glass Textures | Material / Tekstur Lab | ambientCG | https://ambientcg.com | CC0 1.0 (Public Domain) | PNG / JPG (1K–2K) | TBD (per set ~5–25 MB) | Native PBR (Convert to MaskMap) | Not Downloaded | Not Imported | Pending |
| `ENV-004` | HDRI Indoor Laboratory Lighting & Props | HDRI / Props Realistis | Poly Haven | https://polyhaven.com | CC0 1.0 (Public Domain) | EXR / HDR / glTF / FBX | TBD (per asset ~5–40 MB) | Native (URP Baked Sky/Probe) | Not Downloaded | Not Imported | Pending |
| `PRP-001` | Medical Equipment & Laboratory Apparatus | Peralatan Laboratorium | Sketchfab | https://sketchfab.com | CC0 / CC BY (verifikasi per item) | glTF / FBX / OBJ | TBD (per prop ≤ 15 MB) | Needs Topology & LOD Audit | Not Downloaded | Not Imported | Pending |
| `PRP-002` | Computers, CCTV Cameras, Servers & Electrical Panels | Elektronik / Komputer | Sketchfab | https://sketchfab.com | CC0 / CC BY (verifikasi per item) | glTF / FBX | TBD (per prop ≤ 10 MB) | Needs UV2 & Material Remap | Not Downloaded | Not Imported | Pending |
| `PRP-003` | Laboratory Furniture & Containment Fixtures | Furnitur / Props | Poly Haven | https://polyhaven.com | CC0 1.0 (Public Domain) | glTF / FBX | TBD (per asset ≤ 20 MB) | Native | Not Downloaded | Not Imported | Pending |
| `CHR-001` | Jee Miko Realistic Humanoid Base (Pending Selection) | Karakter Utama | Fab | https://www.fab.com | Fab Standard License (verifikasi per item) | FBX / GLB | TBD (target 18k–35k tris) | Requires Humanoid Rig Check | Not Downloaded | Not Imported | Pending |
| `CHR-002` | Sintya Realistic Humanoid + Facial Blendshapes (Pending Selection) | Karakter Utama / AI | Unity Asset Store | https://assetstore.unity.com | Unity Asset Store EULA (verifikasi per item) | UnityPackage / FBX | TBD (target 20k–35k tris) | Requires Blendshape & Rig Check | Not Downloaded | Not Imported | Pending |
| `ANM-001` | Humanoid Locomotion, Crouch, Interact & Horror Animations | Animasi Karakter | Mixamo | https://www.mixamo.com | Adobe Mixamo Royalty-Free Terms | FBX (In-Place / Root) | TBD (per clip ~0.5–3 MB) | Native Unity Humanoid Retarget | Not Downloaded | Not Imported | Pending |
| `AUD-001` | Laboratory Ambience, Electrical Hum & Horror Foley | Audio Lingkungan / SFX | Freesound | https://freesound.org | CC0 / CC BY (verifikasi per file) | WAV / FLAC / OGG | TBD (target ≤ 180 MB source) | Native (Compress to Vorbis) | Not Downloaded | Not Imported | Pending |
| `AUD-002` | Footsteps (Concrete/Tile/Metal), Doors & Medical Beep | SFX Gameplay | Freesound | https://freesound.org | CC0 / CC BY (verifikasi per file) | WAV | TBD (target ≤ 60 MB source) | Native (Mono 3D Spatial) | Not Downloaded | Not Imported | Pending |
| `TOL-001` | Roblox File Format Parser (.rbxm / .rbxmx) | Tool Evaluasi Karakter | GitHub | https://github.com/MaximumADHD/Roblox-File-Format | Verifikasi file LICENSE repo sebelum adopsi | C# Library | Source repo | Indirect (DOM parser only, bukan mesh Unity) | Not Downloaded | Not Imported | Evaluated Only |
| `TOL-002` | Blender Animations Plugin (Roblox Rig Import) | Tool Evaluasi Konversi | GitHub | https://github.com/Cautioned/Blender-Animations-Plugin | Verifikasi file LICENSE repo sebelum adopsi | Python / Lua | Source repo | Indirect (membutuhkan Blender -> FBX) | Not Downloaded | Not Imported | Evaluated Only |
| `TOL-003` | RBX Toolbox Blender Addon | Tool Evaluasi Konversi | GitHub | https://github.com/Gl2imm/RBX_Toolbox | Verifikasi file LICENSE repo sebelum adopsi | Python | Source repo | Indirect (membutuhkan Blender -> FBX) | Not Downloaded | Not Imported | Evaluated Only |
| `TOL-004` | Official Roblox Blender Plugin | Tool Referensi Pipeline | GitHub | https://github.com/Roblox/roblox-blender-plugin | MIT License | Python | Source repo | Indirect (pipeline Blender, bukan runtime Unity) | Not Downloaded | Not Imported | Evaluated Only |

## Catatan Kritis Evaluasi Karakter Roblox

1. File `.rbxm` dan `.rbxmx` **tidak bisa** langsung diimpor ke Unity 6.
2. Evaluasi pipeline harus melalui Blender (tidak terinstal di container ini) untuk ekspor `.fbx`/`.gltf`.
3. Untuk arah artistik *Realistic 3D Horror* Memoir of Red Queen, karakter proporsi blok Roblox tidak memenuhi standar realisme visual. Oleh karena itu `CHR-001` dan `CHR-002` tetap diarahkan ke aset humanoid realistis berlisensi jelas.
4. Tidak ada file lisensi yang disalin atau diklaim final sampai item individual benar-benar dipilih, diunduh, dan diperiksa hak komersialnya.
