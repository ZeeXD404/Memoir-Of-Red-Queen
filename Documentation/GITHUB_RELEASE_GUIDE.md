# Memoir of Red Queen — GitHub Release Guide

## 1. Skema Versioning (Semantic Versioning)

- `v0.1.0` — Alpha fondasi & validasi Core APK + Prologue
- `v0.2.0` — Eksplorasi Laboratorium + Research System dasar
- `v0.3.0` — Sintya AI + Horror Director integration
- `v1.0.0` — Rilis produksi penuh Windows PC + Android

## 2. Isi Wajib Setiap GitHub Release

1. Binary rilis (Android: `MemoirOfRedQueen-vX.Y.Z-arm64.apk`; Windows: arsip `.zip` berisi `.exe` dan `*_Data/`).
2. File checksum SHA-256 (`*.sha256`).
3. Release notes terstruktur (perubahan utama, status Addressables remote pack compat, cara instalasi).
4. Daftar known issues & batas kompatibilitas perangkat Android (API minimum, RAM minimum, GPU Vulkan/GLES3).

## 3. Aturan Repository Hygiene

- **JANGAN** commit file `.apk`, `.aab`, `.exe`, `Library/`, `Temp/`, `Obj/`, `Logs/`, atau kredensial ke Git history.
- Gunakan **Git LFS** untuk aset sumber 3D/audio berukuran besar (`.fbx`, `.blend`, `.png`, `.tga`, `.wav`, `.exr`, `.unitypackage`).
- Jangan menggunakan **GitHub Actions Artifacts** sebagai hosting CDN permanen untuk remote Addressables packs.
- Gunakan tag berformat `v*.*.*` untuk memicu pembuatan GitHub Release otomatis pada `android-build.yml`.
- Semua rahasia (keystore, lisensi Unity, token CDN) wajib disimpan di **GitHub Repository Secrets**, tidak pernah di dalam repo.

## 4. Langkah Rilis Manual dari Mesin Pengembang

```bash
# 1. Pastikan working tree bersih dan versi di release-config.json cocok
# 2. Buat tag versi
git tag -a v0.1.0 -m "Memoir of Red Queen v0.1.0"
git push origin v0.1.0
# 3. Pantau workflow android-build.yml, windows-build.yml, dan content-build.yml
# 4. Uji instalasi APK & verifikasi SHA-256 di perangkat nyata sebelum mempublikasikan release
```
