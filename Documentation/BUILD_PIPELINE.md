# Memoir of Red Queen — Build Pipeline Specification

**Automasi Editor:** `BuildScripts/Editor/BuildAndroid.cs`, `BuildScripts/Editor/BuildWindows.cs`, `BuildScripts/Editor/BuildValidation.cs`  
**Workflow CI/CD:** `.github/workflows/android-build.yml`, `.github/workflows/windows-build.yml`, `.github/workflows/content-build.yml`

## 1. Peran Tiap Skrip Editor

- **`BuildValidation.cs`:** Gate pra-build. Memvalidasi daftar scene wajib, ketiadaan missing reference di build settings, konfigurasi Android ARM64/IL2CPP/APK, keberadaan `AddressableAssetSettings`, serta menulis laporan validasi JSON.
- **`BuildAndroid.cs`:** Membangun Addressables local/core (opsional flag `-buildAddressables`), menerapkan Player Settings target Android APK (bukan AAB), mengeksekusi `BuildPipeline.BuildPlayer`, memverifikasi tepat 1 APK valid dihasilkan, dan mencetak ukuran serta path ke stdout.
- **`BuildWindows.cs`:** Membangun target `StandaloneWindows64` (Mono atau IL2CPP sesuai konfigurasi runner), memverifikasi file `.exe` dan folder `*_Data/`, serta menghasilkan ringkasan output build.

## 2. Catatan Penting GameCI & Runner Compatibility

- **GameCI bukan produk resmi Unity.** Ini adalah proyek open-source komunitas (`game-ci/unity-builder@v6`, `game-ci/unity-test-runner@v4`).
- Versi Unity dibaca otomatis dari `ProjectSettings/ProjectVersion.txt` saat repositori Unity aktif.
- **Hardening Wajib Sebelum Production Release:** Ganti seluruh tag aksi GitHub (`@v4`, `@v6`, dll.) dengan **40-karakter commit SHA terverifikasi** milik masing-masing repo resmi. Kami sengaja **tidak** menuliskan commit SHA palsu di file YAML draft ini.
- **GitHub Secrets yang Dibutuhkan:**
  - `UNITY_LICENSE` (isi file `.ulf` — atau kombinasi `UNITY_EMAIL`, `UNITY_PASSWORD`, `UNITY_SERIAL` sesuai tipe lisensi Unity Anda)
  - `ANDROID_KEYSTORE_BASE64`, `ANDROID_KEYSTORE_PASS`, `ANDROID_KEYALIAS_NAME`, `ANDROID_KEYALIAS_PASS` (untuk release APK tertandatangani)
  - `CDN_UPLOAD_ENDPOINT` / kredensial object storage (hanya jika `content-build.yml` diaktifkan untuk unggah produksi)

## 3. Verifikasi Output APK (Anti Random-First-File)

Workflow `android-build.yml` sengaja memeriksa jumlah APK dengan perintah ketat:
- Pastikan `COUNT == 1` di direktori `build/Android/`.
- Jika `COUNT == 0` atau `COUNT > 1`, workflow **gagal secara eksplisit** agar tidak mengunggah APK yang salah atau file lama yang tertinggal.
- Hitung `sha256sum` langsung dari APK terverifikasi tersebut dan simpan sebagai `<apk-name>.sha256`.
