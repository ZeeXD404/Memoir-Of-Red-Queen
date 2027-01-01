# Memoir of Red Queen — Addressables Configuration

**Sumber Konfigurasi Blueprint:** `ContentDelivery/ReleaseConfig/addressables-groups.json`  
**Status:** Desain & Konfigurasi JSON Tervalidasi (menunggu pembuatan asset Addressables di Unity 6 LTS Editor)

## 1. Profile & Path Variables

| Variabel | Dev / Local | Production Remote |
| --- | --- | --- |
| `Local.BuildPath` | `[UnityEngine.AddressableAssets.Addressables.BuildPath]/[BuildTarget]` | Sama |
| `Local.LoadPath` | `{UnityEngine.AddressableAssets.Addressables.RuntimePath}/[BuildTarget]` | Sama |
| `Remote.BuildPath` | `ServerData/[BuildTarget]` | `ServerData/[BuildTarget]/[AppVersion]` |
| `Remote.LoadPath` | `http://127.0.0.1:8080/[BuildTarget]` | `https://cdn.example.invalid/memoir/[BuildTarget]/[AppVersion]` *(placeholder — ganti dengan URL CDN resmi sebelum rilis)* |

## 2. Pemisahan Local vs Remote Content Groups

| Group Name | Placement | Pack Strategy | Compression | Startup Required | Estimated Size (MB) | Dependencies |
| --- | --- | --- | --- | --- | --- | --- |
| `core_bootstrap` | Local | Pack Together | LZ4 | Yes | 45 MB | — |
| `core_ui_and_audio` | Local | Pack Together | LZ4 | Yes | 38 MB | `core_bootstrap` |
| `core_prologue_scene` | Local | Pack Separately | LZ4 | Yes | 62 MB | `core_bootstrap`, `core_ui_and_audio` |
| `core_characters_base` | Local | Pack Together | LZ4 | Yes | 40 MB | `core_bootstrap` |
| `env_laboratory_core` | Remote | Pack Separately | LZ4HC | No | 340 MB | `core_bootstrap`, `core_characters_base` |
| `env_basement_core` | Remote | Pack Separately | LZ4HC | No | 210 MB | `core_bootstrap`, `env_laboratory_core` |
| `props_and_equipment` | Remote | Pack Separately | LZ4HC | No | 240 MB | `core_bootstrap` |
| `audio_extended_pack` | Remote | Pack Together | LZ4 | No | 160 MB | `core_ui_and_audio` |
| `chapters_ending_cinematics` | Remote | Pack Separately | LZ4HC | No | 280 MB | `env_laboratory_core`, `env_basement_core` |
| `textures_high_res_optional` | Remote | Pack Separately | LZ4HC | No | 320 MB | `env_laboratory_core`, `props_and_equipment` |

**Estimasi Total Local Asset Groups:** ~185 MB (+ ~55–85 MB overhead runtime Unity 6 IL2CPP ARM64 ≈ **240–270 MB Core APK planning band**).  
**Estimasi Total Remote Packs:** ~1,550 MB (~1.55 GB).

## 3. Aturan Build Remote Catalog & Validasi

1. Aktifkan **Build Remote Catalog** di `AddressableAssetSettings` hanya untuk profil rilis hybrid.
2. Gunakan **Pack Separately** untuk scene/konten besar agar update satu ruangan tidak memaksa unduh ulang seluruh pack.
3. Aktifkan **Bundle Naming Mode: Append Hash to AssetBundle Name** untuk cache busting deterministik.
4. **Build Validation Wajib:** Jalankan `Analyze -> Check Duplicate Bundle Dependencies` di Unity Addressables Analyzer dan pastikan tidak ada circular dependency maupun asset startup yang ikut pindah ke grup `Remote`.
5. **Update Strategy:** Gunakan `ContentUpdateScript.BuildContentUpdate` untuk patch minor konten remote agar katalog lama dapat membedakan bundle yang berubah.
