# Memoir of Red Queen — Asset Pipeline

**Dokumen:** Standar Alur Kerja Aset 3D, Tekstur, Rigging, & Audio  
**Kebijakan Utama:** Aset final penting (bangunan, lab, peralatan, karakter Jee Miko & Sintya, audio) **tidak boleh** menggunakan primitive geometry atau placeholder permanen. Placeholder hanya diperbolehkan untuk *greyboxing* dan pengujian mekanika sementara.

## 1. Sumber Aset Legal Terverifikasi

Sumber yang telah diverifikasi URL resminya pada sesi inspeksi Phase 0:

- **Unity Asset Store:** `https://assetstore.unity.com` (Unity Asset Store EULA)
- **Fab (Epic Games):** `https://www.fab.com` (Fab Standard License / CC tergantung item)
- **Sketchfab:** `https://sketchfab.com` (filter khusus downloadable & CC0 / CC BY)
- **Poly Haven:** `https://polyhaven.com` (100% CC0 — model 3D, material PBR, HDRI)
- **ambientCG:** `https://ambientcg.com` (100% CC0 — tekstur PBR & material)
- **Mixamo:** `https://www.mixamo.com` (animasi humanoid & auto-rigging)
- **Freesound:** `https://freesound.org` (efek suara & ambience Creative Commons — verifikasi lisensi per file: CC0 atau CC BY)

> Seluruh aset spesifik yang akan diunduh wajib dicatat di `Documentation/ASSET_REGISTRY.md` beserta URL halaman item langsung, pembuat, ukuran file, dan lisensi asli sebelum diimpor ke `Assets/ThirdParty/`.

## 2. Evaluasi Aset Karakter Open-Source Roblox (`.rbxm` / `.rbxmx`)

Format `.rbxm` (binary) dan `.rbxmx` (XML) **TIDAK kompatibel langsung dengan Unity 6 LTS**. Jika aset karakter open-source Roblox dari GitHub akan dievaluasi:

1. **Verifikasi Legalitas Wajib:** Pastikan aset bukan hasil ekstraksi konten berhak cipta / UGC pengguna Roblox tanpa izin lintas platform. Hanya aset orisinal atau berlisensi permisif (mis. MIT / CC0) yang boleh diproses.
2. **Alat Inspeksi / Konversi Open-Source yang Terverifikasi:**
   - `https://github.com/MaximumADHD/Roblox-File-Format` (parser DOM `.rbxm/.rbxmx` berbasis C#)
   - `https://github.com/Cautioned/Blender-Animations-Plugin` (addon Blender untuk rig & animasi Roblox)
   - `https://github.com/Gl2imm/RBX_Toolbox` (addon Blender untuk import rig & aksesori)
   - `https://github.com/Roblox/roblox-blender-plugin` (MIT License — referensi pipeline Blender ↔ Roblox)
3. **Evaluasi Kualitas untuk Horror Realistis:**
   - Mayoritas karakter bergaya Roblox memiliki proporsi *blocky/stylized* yang **tidak cocok** secara estetis dengan target visual *Realistic 3D Psychological Horror* Memoir of Red Queen.
   - Rekomendasi teknis: Gunakan aset humanoid realistis dari **Unity Asset Store / Fab / Sketchfab (CC0/CC BY)** dengan proporsi anatomi natural, facial blendshapes (minimal jaw/eyelid/brow untuk ekspresi Sintya), dan skeleton humanoid standar. Karakter Roblox `.rbxm` hanya layak sebagai uji rig darurat, **bukan** aset final Jee Miko atau Sintya.
4. **Tahap Konversi Wajib (bila tetap diuji):**
   - `.rbxm/.rbxmx` -> Import ke Blender -> Normalisasi skala (1 unit = 1 m, Y-up saat ekspor) -> Retopologi / audit normal -> Bake tekstur PBR (Albedo, Normal, Metallic/Smoothness/AO) -> Retargeting Humanoid Skeleton -> Export **FBX** (embedded media off) atau **glTF 2.0** -> Validasi di Unity Animator Avatar Configurator.

## 3. Standar Format & Konvensi Impor Unity

| Kategori Aset | Format Sumber | Format Unity Target | Polygon Budget (LOD0) | Skala & Orientasi |
| --- | --- | --- | --- | --- |
| Karakter Utama (Jee / Sintya) | FBX / glTF 2.0 | Humanoid Rig + Avatar | `18k–35k tris` (LOD0), `10k` (LOD1), `5k` (LOD2) | `1 unit = 1 m`, menghadap `+Z` |
| Environment Modular (Dinding/Lantai) | FBX / glTF 2.0 | Static Mesh + Lightmap UV2 | `200–2.5k tris` per modul | Snap grid `0.5 m` / `1.0 m` |
| Hero Props (Scanner, Server Rack, Console) | FBX / glTF 2.0 | Mesh + LOD Group | `2k–10k tris` (LOD0) | Pivot di dasar kontak |
| Small Props (Botol, Dokumen, Kunci) | FBX / glTF 2.0 | Mesh + Instancing Material | `150–1.2k tris` | Pivot di dasar/center |
| Tekstur PBR | PNG / TGA / TIFF (source) | ASTC 6x6 / ETC2 (Android), BC7 (PC) | Mipmaps aktif (kecuali UI) | Power-of-Two (256..2048) |
| Audio Panjang (Ambience/Music) | WAV 48kHz 24-bit (source) | Vorbis Streaming (Q70) | Mono/Stereo sesuai spasial | Peak `-1 dBFS` |
| Audio Pendek (SFX/Footstep/UI) | WAV 48kHz 24-bit (source) | Decompress On Load / Compressed In Memory | Mono untuk 3D spatial | Trim silence awal/akhir |

## 4. Konvensi Penamaan (Naming Convention)

- Mesh: `SM_<Kategori>_<Nama>_<Varian>.fbx` (contoh: `SM_Lab_ServerRack_01.fbx`)
- Karakter: `SK_<Nama>.fbx`, Animasi: `ANIM_<Nama>_<State>.fbx`
- Material: `MAT_<Kategori>_<Nama>.mat`
- Tekstur: `T_<Nama>_Albedo`, `T_<Nama>_Normal`, `T_<Nama>_MaskMap` (R=Metallic, G=AO, B=DetailMask, A=Smoothness)
- Prefab: `PF_<Kategori>_<Nama>.prefab`
- Audio: `SFX_<Sub>_<Nama>`, `AMB_<Zona>_<Nama>`, `MUS_<Cue>`, `VO_<Karakter>_<Id>`

## 5. Quality Gate Sebelum Integrasi ke `_Project/Art/`

1. Tidak ada lisensi tanpa bukti URL sumber & jenis lisensi.
2. Catatan atribusi CC BY sudah ditambahkan ke `Documentation/Licenses/` bila wajib.
3. Tidak ada tekstur 4K/8K mentah masuk ke build Android (override per-platform wajib aktif di `.meta`).
4. Lightmap UV (`UV2`) bebas overlap untuk aset static environment.
5. Prefab dilengkapi Collider yang efisien (Box/Capsule/Compound — hindari MeshCollider non-convex pada objek bergerak).
6. Tercatat lengkap di `ASSET_REGISTRY.md` dengan status aktual (`Evaluated` -> `Downloaded` -> `Imported` -> `Integrated`).
