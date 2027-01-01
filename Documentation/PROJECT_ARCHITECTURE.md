# Memoir of Red Queen — Project Architecture

**Status Dokumen:** Phase 0 Blueprint (Draft Terverifikasi secara Struktural, Belum Dikompilasi di Unity Editor)  
**Target Engine:** Unity 6 LTS (`6000.0.x LTS`, direkomendasikan mengunci patch spesifik di `ProjectSettings/ProjectVersion.txt` saat inisialisasi Unity Hub)  
**Render Pipeline:** Universal Render Pipeline (URP) — Balanced Target (Windows PC & Android)  
**Basis Kode:** Satu proyek Unity lintas platform (Windows x64 & Android ARM64 IL2CPP)

> **Catatan Kejujuran Lingkungan:** Workspace ini saat ini berisi lingkungan React/Vite/Node.js tanpa Unity Editor, `ProjectSettings/`, atau `Packages/`. Semua arsitektur, kontrak C#, dan struktur direktori di bawah ini disiapkan sebagai cetak biru siap-impor ke proyek Unity 6 LTS yang sebenarnya. Tidak ada build Unity, `.meta`, atau scene biner yang diklaim telah dikompilasi.

## 1. Prinsip Arsitektur

1. **Pemisahan Tanggung Jawab (Modular Decoupling):** Sistem berkomunikasi melalui *interfaces* dan *domain events* (ScriptableObject Event Channels / C# interfaces), bukan referensi langsung antar `MonoBehaviour`.
2. **Data-Driven Configuration:** Parameter gameplay, stabilitas Sintya, profil grafis, tabel formula, dan anggaran paket Addressables disimpan dalam `ScriptableObject` dan JSON manifest.
3. **Tanpa God Object & Minimal Static State:** Tidak ada `GameManager` monolitik yang menyimpan status AI, inventory, UI, dan audio sekaligus. Koordinasi hanya dilakukan oleh orkestrator tipis (`IBootstrapService`, `ISceneRouter`, `ISaveCoordinator`).
4. **Satu Codebase PC & Android:** Perbedaan input (Keyboard/Mouse vs Virtual Joystick/Touch) diabstraksi di belakang `IPlayerInputProvider`. Perbedaan kualitas visual ditangani oleh URP Asset terpisah (`URP_Windows_Balanced`, `URP_Android_Balanced`).
5. **Phase-Gate Discipline:** Seluruh implementasi gameplay Phase 1 (movement, door interaction, inventory runtime) dilarang dimulai hingga proyek Unity 6 LTS diinisialisasi secara nyata di mesin pengembang atau runner CI.

## 2. Peta Modul Utama

| Modul | Path Target (`Assets/_Project/...`) | Tanggung Jawab | Dependensi yang Diizinkan |
| --- | --- | --- | --- |
| Core Contracts | `Systems/Core/` | Interface inti, result types, versioning, service locator terbatas | Tidak ada (zero-dependency root) |
| Platform Input | `UI/PC/`, `UI/MobileControls/` | Abstraksi input PC & Touch melalui Unity Input System | `Systems/Core` |
| Player Controller | `Characters/JeeMiko/` | First-person locomotion, stance (walk/run/crouch), stamina, footstep surface query | `Systems/Core`, Input abstraction |
| Camera System | `Characters/JeeMiko/` | Kamera realistis, head-bob terukur, FOV adaptif, motion-sickness safe toggle | `Systems/Core`, Player state |
| Interaction System | `Gameplay/Interaction/` | Raycast interactable, carry physics, doors, terminals, lab equipment | `Systems/Core` |
| Inventory System | `Gameplay/Inventory/` | Item registry, kapasitas terkonfigurasi, kategori (reagen, obat, dokumen, kunci, alat, cerita) | `Systems/Core` |
| Research System | `Gameplay/Research/` | Dokumen, log komputer, hipotesis, catatan eksperimen, evaluasi model Red Queen | `Systems/Core`, `Gameplay/Inventory` |
| Experiment & Stabilization | `Gameplay/Experiments/` | Pencampuran formula, probabilitas berbasis parameter & kondisi lingkungan, dampak ke Sintya | `Systems/Core`, `Gameplay/Research`, `AI/SintyaAI` (via event) |
| Sintya AI | `AI/SintyaAI/`, `AI/Perception/` | 10-state FSM, perception (audio/visual/light), behavioral memory, cooldown, recovery | `Systems/Core`, NavMesh, Event Channel |
| Horror Director | `AI/AnomalyDirector/` | Trigger berbasis konteks, prioritas, cooldown, anti-repetition, kompatibilitas misi | `Systems/Core`, Event Channel |
| Story & Dialogue | `Systems/Dialogue/`, `Gameplay/Objectives/` | Node narasi, telepon misterius, objective graph, ending conditions | `Systems/Core`, `Systems/Save` |
| Audio System | `Systems/Audio/` | Unity Audio Mixer routing, spatial audio, surface footsteps, ambience, horror bus | `Systems/Core` |
| Save & Load | `Systems/Save/` | Slot penyimpanan JSON terstruktur, schema version, checksum, atomic temp-write | `Systems/Core` |
| Content Delivery | `Systems/ContentDelivery/` | Hybrid Addressables, remote manifest, SHA-256 verification, atomic pack install, offline fallback | `Systems/Core` |
| Environment Interaction | `Art/Environments/`, `Gameplay/Interaction/` | Panel listrik, CCTV feed, pencahayaan darurat, pintu terkunci/rusak | `Systems/Core`, Event Channel |
| Cinematic System | `Systems/GameManager/`, `Scenes/Prologue/` | Timeline director, skippable sequences, camera blend | `Systems/Core`, Dialogue |
| UI System | `UI/MainMenu/`, `UI/HUD/`, `UI/Inventory/`, `UI/Research/`, `UI/Settings/` | UI adaptif resolusi & safe-area Android, aksesibel | `Systems/Core` (read-only view-model) |

## 3. Alur Dependensi & Komunikasi

```
[UI Layer (PC / Mobile)] ─── reads ───▶ [Systems/Core Interfaces & Event Channels]
                                                 ▲               ▲
                                                 │               │
[Gameplay: Player / Interaction / Inventory / Research / Experiments]
                                                 │               │
                                          emits domain events    │
                                                 ▼               │
          [AI Layer: SintyaAI · Perception · AnomalyDirector]    │
                                                 │               │
                                      subscribes / persists      │
                                                 ▼               │
       [Infrastructure: Save · Audio · Dialogue · ContentDelivery]
```

**Aturan Ketat:**
- `AI/SintyaAI` tidak boleh memanggil UI atau `Inventory` secara langsung; komunikasi melalui `ISintyaTelemetry` dan event (`StabilityChanged`, `PlayerNoiseEmitted`, `PowerStateChanged`).
- `Gameplay/Experiments` tidak boleh mengubah state AI secara langsung; hasil formula dipancarkan melalui `ExperimentEvaluatedEvent` yang memengaruhi parameter stabilitas Sintya.
- `Systems/ContentDelivery` tidak memiliki dependensi ke scene gameplay tertentu agar dapat dijalankan di scene `Boot` sebelum aset remote terpasang.

## 4. State Machine Sintya (Desain Arsitektur Phase 0)

10 state wajib yang dirancang agar tidak saling tumpang tindih atau memicu teleportasi:

`Dormant` -> `Resting` -> `Awakening` -> `Wandering` -> `Investigating` -> `Following` -> `Aggressive` -> `Pursuing` -> `Attacking` -> `Stabilized`

Setiap transisi wajib melewati guard:
- `StabilityBand` (kritis, tidak stabil, transisi, stabil)
- `PerceptionConfidence` (akumulasi visual + akustik + intensitas cahaya)
- `StateCooldown` (mencegah osilasi frame-ke-frame)
- `NavigationValid` (verifikasi `NavMeshPathStatus.PathComplete` atau jalur fallback)
- `MemoryContext` (lokasi terakhir pemain, gangguan listrik, interaksi eksperimen terakhir)

## 5. Arsitektur Scene

| Scene | Packaging | Deskripsi |
| --- | --- | --- |
| `Assets/_Project/Scenes/Boot/` | Core APK (Local) | Inisialisasi core services, save validator, Content Manager check, offline verification |
| `Assets/_Project/Scenes/MainMenu/` | Core APK (Local) | Menu utama, pengaturan PC/Android, Content Download Manager panel, pemilihan save slot |
| `Assets/_Project/Scenes/Prologue/` | Core APK (Local) | Apartemen/kota kecil Inggris & telepon ancaman sebelum insiden |
| `Assets/_Project/Scenes/Laboratory/` | Remote Group (`env_laboratory_core`) | Kompleks laboratorium utama (9 zona fungsional) |
| `Assets/_Project/Scenes/Basement/` | Remote Group (`env_basement_core`) | Ruang bawah tanah, panel daya utama, penyimpanan jenazah/eksperimen lanjutan |
| `Assets/_Project/Scenes/Ending/` | Remote Group (`chapters_ending`) | Urutan akhir bercabang berdasarkan stabilitas Sintya & model Red Queen |

## 6. Strategi Save System

- **Format:** JSON UTF-8 terstruktur dengan header metadata (`schemaVersion`, `appVersion`, `timestampUtc`, `sha256Payload`).
- **Atomic Write:** Tulis ke `<slot>.tmp` -> `Flush` -> validasi parse & checksum -> ganti `<slot>.bak` -> rename atomic ke `<slot>.json`.
- **Corruption Handling:** Jika slot utama korup atau checksum gagal, sistem mencoba fallback ke `<slot>.bak` dan menampilkan pesan diagnostik yang jelas kepada pengguna tanpa crash.
- **Data Tersimpan:** Transform pemain & scene aktif, progress narasi & objective graph, inventory (item ID, kuantitas, metadata kondisi), catatan penelitian & model Red Queen, state & stabilitas Sintya + memory snapshot ringkas, status eksperimen, serta world state (pintu, panel listrik, lampu, objek berpindah).

## 7. Assembly Definition Plan (Saat Proyek Unity Dibuat)

- `Memoir.Core.asmdef` (noEngineReferences: false, zero project references)
- `Memoir.ContentDelivery.asmdef` -> `Memoir.Core`
- `Memoir.Gameplay.asmdef` -> `Memoir.Core`, `Unity.InputSystem`, `Unity.Addressables`
- `Memoir.AI.asmdef` -> `Memoir.Core`, `Unity.AI.Navigation`
- `Memoir.UI.asmdef` -> `Memoir.Core`, `Memoir.ContentDelivery`
- `Memoir.Editor.Build.asmdef` (Editor-only) -> `Memoir.Core`, `Unity.Addressables.Editor`
- `Memoir.Tests.EditMode.asmdef` / `Memoir.Tests.PlayMode.asmdef`
