# Memoir of Red Queen — Android Optimization Report

**Status Laporan:** Target Anggaran & Strategi Teknis Phase 0 (Pengukuran profil GPU/CPU/RAM aktual **belum dapat dijalankan** karena belum ada aset final maupun perangkat Android terhubung).

## 1. Strategi Tekstur & Resolusi

| Kategori | Ukuran Sumber Maks | Override Android Balanced | Format Kompresi | Catatan |
| --- | --- | --- | --- | --- |
| Karakter Utama (Jee / Sintya) | 2048 px | `2048` (wajah/torso), `1024` (pakaian sekunder) | ASTC 6x6 (fallback ETC2) | Jaga detail wajah & mata Sintya untuk horror jarak dekat |
| Environment Utama | 2048 px | `1024–2048` | ASTC 6x6 | Mipmaps aktif; anisotropic filtering max 4 |
| Props Sedang | 1024 px | `512–1024` | ASTC 6x6 / 8x8 | Gunakan trim sheets & atlas bila memungkinkan |
| Objek Kecil / Decal | 512 px | `256–512` | ASTC 8x8 | Nonaktifkan read/write flag |
| UI Atlas | 2048 px | `1024–2048` | ASTC 4x4 (tanpa mipmaps) | Mencegah blur pada teks/ikon |

## 2. Mesh, LOD, & Rendering

- **LOD Group wajib** untuk seluruh karakter, furnitur, dan hero props (`LOD0 100%` -> `LOD1 50%` -> `LOD2 20%` -> `Culled`).
- **Occlusion Culling** wajib dibake pada seluruh koridor laboratorium agar ruangan tertutup tidak dirender.
- **SRP Batcher & GPU Resident Drawer** (fitur Unity 6 URP) digunakan untuk mengurangi CPU draw-call overhead.
- **Lighting:** Gunakan **Baked GI** untuk lampu ruangan statis; batasi lampu realtime berbayangan hanya ke senter pemain / lampu darurat penting.
- **Shader Variants:** Aktifkan stripping keyword URP yang tidak digunakan untuk mempercepat startup Android & menekan ukuran shader bundle.
- **Audio:** Vorbis Streaming untuk ambience/musik panjang; Compressed In Memory (Vorbis) untuk SFX sedang; Decompress On Load hanya untuk SFX sangat pendek (langkah kaki, klik UI).

## 3. Pengukuran Aktual (Pending Device Testing)

- APK actual size: **BELUM DIUKUR** (proyek Unity belum dikompilasi)
- Peak RAM / PSS on 4 GB / 6 GB / 8 GB Android: **BELUM DIUKUR**
- Sustained FPS (30-min thermal run): **BELUM DIUKUR**
- Cold boot time to Main Menu: **BELUM DIUKUR**
