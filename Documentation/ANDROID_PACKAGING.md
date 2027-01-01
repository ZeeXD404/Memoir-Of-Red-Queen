# Memoir of Red Queen — Android Packaging Specification

**Target Distribusi:** APK langsung melalui GitHub Releases (bukan AAB pada fase awal)  
**Strategi:** Hybrid Packaging (Core APK lokal + Remote Addressables Content Packs)  
**Target Awal Ukuran Core APK:** 200–300 MB *(angka perencanaan; bukan jaminan ukuran akhir sebelum aset final dikompilasi)*  
**Perkiraan Total Konten Penuh:** 1.0–2.0 GB+ (tergantung kualitas tekstur, audio, dan sinematik final)

## 1. Isi Core APK vs Remote Content

### Core APK (Wajib Lokal — Berjalan Tanpa Internet)
- Unity 6 Runtime (`libunity.so`, `libil2cpp.so`, ARM64 only).
- `Boot`, `MainMenu`, dan `Prologue` scenes.
- Player Controller, Camera, Interaction, Inventory, Save System, Audio Core.
- UI PC/Android, Settings, dan **Content Download Manager**.
- Core character assets & shader dasar yang diperlukan di awal permainan.

### Remote Content Packs (Diunduh Terpisah via Addressables)
- `env_laboratory_core` — Lingkungan laboratorium utama (9 zona fungsional) + baked lightmaps.
- `env_basement_core` — Zona bawah tanah, generator, dan isolasi lanjutan.
- `props_and_equipment` — Prop lab resolusi tinggi, perangkat komputer, CCTV, dan peralatan medis.
- `audio_extended_pack` — Ambience berlapis, musik psikologis tambahan, dan variasi foley panjang.
- `chapters_ending_and_cinematics` — Urutan sinematik tambahan dan scene akhir bercabang.
- `textures_high_res_optional` — Opsional pack tekstur 2K bagi perangkat dengan RAM ≥ 6 GB.

## 2. Audit Target Android Player Settings

> Karena `ProjectSettings/ProjectSettings.asset` belum ada di workspace ini, kolom **Nilai Sebelumnya** dicatat sebagai `N/A (Proyek Unity belum diinisialisasi)` dan kolom **Target Ditetapkan** wajib diterapkan & diaudit ulang saat `ProjectSettings.asset` terbentuk.

| Setting | Nilai Sebelumnya | Target Ditetapkan | Alasan Teknis |
| --- | --- | --- | --- |
| Application Identifier | N/A | `com.redqueenstudio.memoirofredqueen` *(ganti sesuai domain resmi tim)* | Identitas unik paket Android |
| Bundle Version | N/A | `0.1.0` | Sinkron dengan tag GitHub Release `v0.1.0` |
| Bundle Version Code | N/A | Auto-increment dari CI / `1` baseline | Mencegah konflik update APK |
| Minimum API Level | N/A | API 26 (Android 8.0) | Dukungan Vulkan & stabilitas IL2CPP modern |
| Target API Level | N/A | API 35 (Android 15) / tertinggi terpasang | Kompatibilitas perangkat modern & keamanan |
| Scripting Backend | N/A | `IL2CPP` | Performa CPU & kepatuhan 64-bit |
| Target Architectures | N/A | `ARM64` only | Menghemat ukuran APK (~30–40 MB vs ARMv7+ARM64) |
| Managed Stripping Level | N/A | `Medium` (uji runtime refleksi JSON) | Mengurangi ukuran runtime tanpa merusak deserialisasi |
| Graphics API | N/A | `Vulkan` (utama), `OpenGLES3` (fallback) | Keseimbangan kualitas URP & kompatibilitas |
| Texture Compression | N/A | `ASTC` (default build), override `ETC2` hanya bila diuji wajib | Kualitas/ukuran terbaik di GPU Android modern |
| Internet Access | N/A | `Require` (`INTERNET` permission) | Diperlukan hanya untuk unduhan konten remote opsional |
| Default Orientation | N/A | `Landscape Left` (Auto Rotation Landscape) | Standar gameplay first-person horror |
| Build App Bundle (AAB) | N/A | `false` (**output APK**) | Permintaan distribusi via GitHub Releases |
| Split Application Binary (OBB) | N/A | `false` | Digantikan oleh Addressables Remote Packs |
