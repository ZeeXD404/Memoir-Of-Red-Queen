# Memoir of Red Queen — Technical Specification

**Dokumen:** Spesifikasi Teknis Phase 0  
**Target Engine:** Unity 6 LTS (`6000.0.x LTS`, direkomendasikan patch LTS terbaru yang tersedia di Unity Hub saat bootstrap)  
**Target Platform:** Windows 10/11 (x64) & Android (API 26–35, ARM64)  
**Bahasa Utama:** C# (.NET Standard 2.1)

## 1. Hasil Inspeksi Lingkungan Aktual

Pemeriksaan aktual dilakukan pada workspace saat sesi Phase 0:

| Komponen | Hasil Aktual | Dampak |
| --- | --- | --- |
| Root Workspace | `/app/applet` (Node/React/Vite/Tailwind template) | Tidak ada proyek Unity (`Assets/`, `Packages/`, `ProjectSettings/` belum tersedia). |
| Unity Editor / Unity Hub | Tidak terinstal | Kompilasi C#, impor aset, baking lighting, dan build APK/EXE tidak dapat dijalankan di container ini. |
| Blender | Tidak terinstal | Konversi `.rbxm/.rbxmx` atau audit topology mesh tidak dapat dijalankan secara lokal. |
| .NET / Mono SDK | Tidak terinstal | Kompilasi `dotnet build` atau `mcs` untuk skrip C# tidak tersedia. |
| Java / Gradle / Android SDK / ADB | Tidak terinstal | Verifikasi APK, signing, dan pengujian perangkat Android tidak tersedia. |
| Git & Git LFS | `git` terinstal; `git-lfs` tidak terinstal; workspace bukan repositori `.git` aktif | Riwayat commit & LFS tracking belum terinisialisasi. |
| Node.js / npm / Python 3 | Terinstal (`node`, `npm`, `python3`) | Dapat digunakan untuk validasi JSON/YAML, unit test logika murni (`node:test` + `tsx`), dan web engineering portal. |
| RAM / Disk | 4.0 GiB RAM / 252 GiB disk tersedia | Tidak mencukupi untuk menjalankan Unity 6 Editor Android IL2CPP build lokal secara nyaman (Unity IL2CPP merekomendasikan ≥ 16 GiB RAM). |
| Akses Jaringan | `https://github.com` merespons `HTTP/2 200` | Verifikasi URL eksternal resmi dimungkinkan; aset 3D belum diunduh. |

## 2. Daftar Package Unity 6 LTS yang Direncanakan (`Packages/manifest.json`)

| Package | Tujuan | Catatan Kompatibilitas |
| --- | --- | --- |
| `com.unity.render-pipelines.universal` | Universal Render Pipeline (URP) untuk Windows & Android | Gunakan Render Graph mode (default Unity 6); uji shader custom untuk kompatibilitas GLES3/Vulkan. |
| `com.unity.inputsystem` | Input lintas platform (Keyboard/Mouse & Touch/Virtual Controls) | Aktifkan `Input System Package (New)` di Player Settings. |
| `com.unity.addressables` | Pemisahan Core Local vs Remote Content Packs & Catalog | Aktifkan Build Remote Catalog hanya untuk grup remote. |
| `com.unity.ai.navigation` | NavMesh baking & runtime obstacle untuk AI Sintya | Hindari NavMesh carving berat per frame di Android. |
| `com.unity.cinemachine` | Kamera transisi, prologue, dan interaksi terminal | Versi 3.x sesuai Unity 6. |
| `com.unity.timeline` | Sequence sinematik terbatas & skippable | Tidak menggantikan gameplay interaktif. |
| `com.unity.textmeshpro` (terintegrasi di `com.unity.ugui` Unity 6) | UI tajam di semua DPI Android/PC | Subset atlas font untuk menghemat memori. |
| `com.unity.test-framework` | Unit test EditMode & integrasi PlayMode | Terintegrasi dengan `game-ci/unity-test-runner@v4`. |
| `com.unity.localization` | Dukungan teks ID/EN terstruktur | Opsional pada Phase 1–2; arsitektur string key disiapkan sejak Phase 0. |

## 3. Spesifikasi URP (Balanced Quality Profile)

Konfigurasi lengkap disimpan di `ContentDelivery/ReleaseConfig/urp-platform-profiles.json`.

| Parameter | Windows PC (`URP_Windows_Balanced`) | Android (`URP_Android_Balanced`) | Android Low Fallback (`URP_Android_Performance`) |
| --- | --- | --- | --- |
| Render Scale | `1.0` | `0.85` (adaptif `0.75–1.0`) | `0.70` |
| Anti-Aliasing | SMAA High / MSAA 2x | MSAA 2x (off saat fallback) | Disabled / FXAA |
| HDR | Enabled (FP16) | Enabled (R11G11B10 fallback-safe) | Disabled |
| Shadow Resolution (Main) | `2048` | `1024` | `512` |
| Shadow Distance | `35 m` | `18 m` | `12 m` |
| Shadow Cascades | `2` | `1` | `1` |
| Additional Lights | Per-pixel (max 4 per obj) | Per-pixel (max 2 per obj) | Per-vertex / max 1 |
| Soft Shadows | Enabled | Low-cost PCF | Disabled |
| SSAO | Enabled (Low/Med) | Disabled (gunakan Baked AO) | Disabled |
| Depth / Opaque Texture | Enabled (jika dibutuhkan kaca/CCTV) | Opaque off; Depth terbatas | Disabled |
| Post-Processing | Tonemapping ACES, Bloom ringan, Vignette, Color Grading, Film Grain halus | Tonemapping ACES, Bloom low-res, Vignette, Color Grading | Tonemapping Neutral, Color Grading saja |
| Reflection Probes | Mixed + Box Projection (256–512 px) | Baked cubemap (128–256 px) | Baked cubemap (64–128 px) |
| Texture Compression | BC7 / DXT5 | ASTC 6x6 (fallback ETC2) | ASTC 8x8 / ETC2 |
| Target Frame Rate | `60 FPS` (opsi uncapped/VSync) | `30–60 FPS` adaptif termal | `30 FPS` stabil |
| Graphics API | Direct3D 11 / Vulkan | Vulkan (primary), OpenGLES 3.2 (fallback) | OpenGLES 3.2 / Vulkan |

## 4. Spesifikasi Teknis Player & Audio

- **First-Person Controller:** Berbasis `CharacterController` (capsule height 1.75 m berdiri, 1.05 m jongkok), step offset 0.35 m, slope limit 45°.
- **Audio Mixer Bus Hierarchy:**
  - `Master`
    - `Ambience` (bed atmosferik, streaming Vorbis)
    - `Music` (skor psikologis, streaming Vorbis)
    - `SFX_Player` (langkah kaki berbasis surface tag, interaksi, stamina)
    - `SFX_World` (mesin lab, pintu, panel listrik, horror events)
    - `SFX_Sintya` (napas, tawa, langkah, vokal spasial 3D logarithmic rolloff)
    - `Voice` (telepon misterius, monolog Jee Miko)
    - `UI` (feedback terminal/komputer, non-spatial 2D)

## 5. Spesifikasi Ruang Laboratorium (9 Zona Fungsional)

1. **Main Research Hall:** Pusat eksperimen Red Queen, terminal utama, papan hipotesis.
2. **Experimentation Chamber:** Reaktor/perangkat sintesis formula, pengujian sampel biologis/neural.
3. **Material Storage:** Lemari terkunci berisi reagen kimia, komponen perangkat keras, dan kunci cadangan.
4. **Medical Bay:** Peralatan diagnostik, monitor vital, lemari obat stabilisasi.
5. **Control Room:** Panel daya utama, pemutus sirkuit (breaker), sakelar lampu sektor.
6. **Server / Computer Room:** Rack Red Queen, log riset terdahulu, sistem CCTV pengawas.
7. **Observation Room:** Kaca satu arah mengarah ke area Sintya, konsol pemantauan respons suara/gerak.
8. **Basement:** Area pemeliharaan bawah tanah, generator darurat, jalur isolasi.
9. **Sintya Containment Suite:** Area khusus tempat Sintya ditempatkan, sistem penguncian & sensor stabilitas.

## 6. Batasan Non-Fungsional & Budget

- **Initial APK Target (perencanaan):** 200–300 MB (Core APK tanpa environment berat).
- **Total Game Content (perencanaan):** 1.0–2.0 GB+ (tergantung resolusi tekstur final & audio).
- **Memori RAM Android Minimum Target:** 4 GB RAM perangkat (budget aplikasi < 1.6 GB RSS; texture streaming & unload unused assets antar scene).
- **Termal & Baterai Android:** Adaptive render scale bila frame-time melebihi target 33.3 ms (30 FPS) secara berturut-turut; tidak ada realtime dynamic shadow untuk banyak lampu titik.
- **Offline First:** Game wajib bisa booting, masuk Main Menu, membaca save lokal, dan menjalankan Prologue tanpa koneksi internet.
