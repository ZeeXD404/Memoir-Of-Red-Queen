# Memoir of Red Queen — Content Delivery Architecture

**Pendekatan:** Hybrid Local Core + Remote Addressables Packs dengan verifikasi integritas atomik  
**Prinsip Utama:** Tidak ada kegagalan startup saat offline jika konten lokal inti sudah terpasang; tidak ada file lama yang dihapus sebelum paket baru lolos verifikasi SHA-256 dan integritas.

## 1. Alur Instalasi Aman (8 Langkah Wajib)

1. **Check Package Version:** Cocokkan `packVersion` & `minAppVersion` di remote manifest dengan versi aplikasi lokal. Tolak paket tidak kompatibel.
2. **Check Free Storage:** Wajib tersedia ruang bebas ≥ `sizeBytes × 1.25 + 150 MB` margin keamanan (menampung file `.tmp` + ekstraksi sementara).
3. **Download to Temporary Location:** Unduh ke `Application.persistentDataPath/ContentPacks/.staging/<packId>_<version>.tmp` (mendukung HTTP `Range` resume bila server mengizinkan).
4. **Verify SHA-256 Checksum:** Hitung SHA-256 secara streaming (tanpa memuat seluruh file besar ke RAM). Jika mismatch, hapus `.tmp`, laporkan error, dan **jangan ubah status terpasang**.
5. **Verify Package Integrity:** Periksa ukuran byte aktual, validitas header bundle / catalog hash, dan ketersediaan dependensi paket prasyarat.
6. **Atomic Install:** Pindahkan `.tmp` -> `.installed/<packId>/<version>/` dan simpan backup referensi versi lama sampai commit manifest berhasil.
7. **Update Local Manifest:** Tulis manifest lokal ke `local-manifest.json.tmp` lalu rename atomic ke `local-manifest.json`.
8. **Mark Pack Available & Clean Staging:** Hapus versi lama yang sudah tidak dipakai dan tandai status `Installed`.

## 2. Mode Offline & Recovery

- Pada startup (`Boot`), `ContentDownloadManager` selalu membaca `local-manifest.json` lebih dulu sebelum melakukan request jaringan apa pun.
- Jika jaringan mati atau timeout, Core APK tetap meluncur ke `MainMenu` dan `Prologue` tanpa crash atau blocking dialog.
- Paket remote yang belum diunduh menampilkan status `Not Installed` beserta tombol `Download` (ukuran + kebutuhan ruang) ketika user kembali online.
- Bila unduhan terputus, file `.partial`/`.tmp` dapat dilanjutkan (HTTP `Range`) atau diulang aman melalui tombol `Retry` (exponential backoff maks 3 percobaan otomatis sebelum menyerahkan kendali ke pemain).

## 3. Strategi Hosting & Migrasi CDN

- **Tahap Awal (v0.1.0–v0.3.0):** Gunakan objek hosting permanen atau GitHub Releases terpisah untuk pengujian terbatas. **Jangan** mengandalkan GitHub Actions Artifacts sebagai hosting permanen (memiliki batas retensi & butuh autentikasi).
- **Tahap Skala (v1.0.0+):** Pindahkan isi `ServerData/<Platform>/` ke Object Storage / CDN (mis. Cloudflare R2, S3 + CloudFront, atau Azure Blob) hanya dengan mengubah `remoteBaseUrl` pada `ContentDelivery/ReleaseConfig/release-config.json` — tanpa mengubah logika C# Content Manager.
