# Memoir of Red Queen — Release Validation Report

**Prinsip Validasi:** Memisahkan secara tegas antara validasi dokumen/konfigurasi/logika murni di workspace ini dan validasi build/perangkat Unity yang **belum dapat dijalankan**.

## Matriks Validasi 17 Poin (Bagian J)

| # | Item Pengujian | Tipe Validasi | Status | Bukti / Alasan |
| --- | --- | --- | --- | --- |
| 1 | Android build | Actual Unity Build | **Belum Tervalidasi** | Unity 6 LTS Editor & Android SDK tidak terinstal di workspace |
| 2 | APK integrity | Binary / Signature Check | **Belum Tervalidasi** | Tidak ada APK dihasilkan |
| 3 | APK installation | Device Install (`adb`) | **Belum Tervalidasi** | Tidak ada `adb` maupun perangkat fisik |
| 4 | Startup | Runtime Test | **Belum Tervalidasi** | Membutuhkan runtime Unity |
| 5 | Main menu | Runtime Test | **Belum Tervalidasi** | Membutuhkan scene Unity |
| 6 | Core gameplay | Runtime Test | **Belum Tervalidasi** | Phase 1 ditahan oleh Quality Gate Phase 0 |
| 7 | Local content loading | Addressables Runtime | **Belum Tervalidasi** | Bundle Unity belum dibangun |
| 8 | Remote content loading | Addressables Runtime + CDN | **Belum Tervalidasi** | CDN & bundle remote belum disiapkan |
| 9 | Offline behavior | Pure State Machine Test / Runtime | **Logika Tervalidasi / Runtime Pending** | Kontrak & unit test state machine memastikan boot lokal tidak memblokir saat jaringan offline |
| 10 | Download interruption | Pure State Machine Test / Runtime | **Logika Tervalidasi / Runtime Pending** | Unit test memverifikasi file `.tmp` aman & tidak merusak status `Installed` |
| 11 | Retry | Pure State Machine Test / Runtime | **Logika Tervalidasi / Runtime Pending** | Unit test memverifikasi transisi retry setelah kegagalan jaringan |
| 12 | Checksum verification | Pure State Machine Test / Runtime | **Logika Tervalidasi / Runtime Pending** | Unit test memverifikasi SHA-256 mismatch selalu ditolak & staging dihapus |
| 13 | Insufficient storage | Pure State Machine Test / Runtime | **Logika Tervalidasi / Runtime Pending** | Unit test memverifikasi guard `sizeBytes * 1.25 + 150 MB` |
| 14 | Save/load | Architecture Only | **Belum Tervalidasi** | Belum ada runtime JSON save Unity |
| 15 | Memory usage | Profiler Test | **Belum Tervalidasi** | Membutuhkan Unity Profiler di perangkat target |
| 16 | Performance | Profiler Test | **Belum Tervalidasi** | Membutuhkan build & perangkat fisik |
| 17 | Windows build | Actual Unity Build | **Belum Tervalidasi** | Runner CI / Unity Editor belum aktif |

## Validasi Tambahan yang Berhasil Dijalankan di Workspace Ini

- **Code / Config Validation:**
  - Pemeriksaan sintaks JSON (`content-manifest.template.json`, `release-config.json`, `addressables-groups.json`, `urp-platform-profiles.json`).
  - Pemeriksaan sintaks YAML (`.github/workflows/android-build.yml`, `windows-build.yml`, `content-build.yml`).
  - Pemeriksaan graf dependensi Addressables (bebas circular dependency).
  - Audit ketiadaan secret / hardcoded token / fake commit SHA.
  - Audit `.gitignore` (menjaga rule web app + menambahkan rule Unity 6 LTS lengkap).
- **CI Workflow Validation:** Struktur YAML & kontrol keamanan terverifikasi secara statis; **eksekusi nyata di GitHub Actions belum dijalankan** karena repo GitHub belum terhubung.
- **Perubahan Gameplay:** **Tidak ada** perubahan gameplay yang dibuat di luar cakupan Phase 0 & infrastruktur packaging.
