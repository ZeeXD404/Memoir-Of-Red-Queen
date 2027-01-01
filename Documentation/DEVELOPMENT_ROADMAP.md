# Memoir of Red Queen — Development Roadmap

Setiap fase memiliki gerbang kualitas (Quality Gate). Fase berikutnya **tidak boleh** dimulai sebelum bukti validasi fase sebelumnya selesai.

## Ringkasan Fase

| Fase | Nama | Status Saat Ini | Blocker Utama |
| --- | --- | --- | --- |
| Phase 0 | Foundation and Architecture | Blueprint & Dokumentasi Siap; **Menunggu Bootstrap Unity 6 LTS** | Unity 6 LTS Editor & repositori Git belum tersedia di container |
| Phase 1 | Core Gameplay | **Belum Dimulai** (ditahan oleh Quality Gate Phase 0) | Phase 0 belum selesai |
| Phase 2 | Environment and World | Belum Dimulai | Aset lab & kota Inggris belum diunduh |
| Phase 3 | Characters and Animation | Belum Dimulai | Aset humanoid Jee & Sintya + Animator belum tersedia |
| Phase 4 | Research and Experiment | Belum Dimulai | Phase 1–2 |
| Phase 5 | Sintya AI | Belum Dimulai | Phase 2–3 (NavMesh & Animations) |
| Phase 6 | Horror Director | Belum Dimulai | Phase 2 & 5 |
| Phase 7 | Story and Cinematics | Belum Dimulai | Phase 3–6 |
| Phase 8 | Full Integration | Belum Dimulai | Phase 1–7 |
| Phase 9 | Optimization and Release | Infrastruktur Packaging & CI/CD **Draft Siap**; **Belum Divalidasi Build** | Unity Build, Addressables compile, dan uji perangkat Android fisik |

## Rincian Tiap Fase

### Phase 0 — Foundation and Architecture
- **Scope:** Inspeksi workspace, arsitektur modular, URP Windows/Android spec, asset pipeline, asset registry, roadmap, C# contracts, dan pondasi CI/CD packaging.
- **Files:** `Documentation/*.md`, `Assets/_Project/` scaffold, `Assets/_Project/Systems/Core/IMoirContracts.cs`, `Assets/_Project/Systems/ContentDelivery/*`, `BuildScripts/Editor/*.cs`, `ContentDelivery/*`, `.github/workflows/*.yml`.
- **Dependencies:** Tidak ada.
- **Tests:** Validasi JSON/YAML/Asset Registry/State Machine (Node `tsx --test` + Python parser). Kompilasi C# & Unity Editor test **belum dapat dijalankan**.
- **Acceptance Criteria:** Sesuai Bagian M prompt utama.
- **Known Limitations:** Tidak ada Unity Editor, Blender, `.NET`, Android SDK, atau Git LFS di workspace saat ini.

### Phase 1 — Core Gameplay
- First-person controller (`CharacterController`), kamera realistis, walk/run/crouch/stamina.
- Adaptive input PC (Keyboard/Mouse) & Android (Virtual Joystick + Swipe + Action Buttons).
- Sistem interaksi raycast (pickup, carry, doors, terminal), Inventory berkapasitas & Save/Load slot awal.
- Footstep surface detection & Audio Mixer dasar.

### Phase 2 — Environment and World
- Greyboxing lalu penggantian dengan aset final untuk 9 zona laboratorium & cuplikan kota Inggris (Prologue).
- Baked GI lighting, Reflection Probes, LOD, Occlusion Culling, Addressables group assignment.

### Phase 3 — Characters and Animation
- Integrasi rig & Animator Controller untuk Jee Miko & Sintya (termasuk facial blendshapes bila aset mendukung).
- Animation blending, IK tangan sederhana untuk interaksi, dan sinkronisasi audio.

### Phase 4 — Research and Experiment
- Terminal komputer, arsip dokumen, hipotesis, pencampuran formula berbasis parameter aktual (tidak selalu berhasil).
- Koneksi hasil eksperimen ke kestabilan Sintya dan perkembangan model Red Queen.

### Phase 5 — Sintya AI
- 10-state FSM (`Dormant` s/d `Stabilized`), sistem persepsi (suara/visual/cahaya), memory, cooldown, navigasi anti-stuck, recovery & attack logic.
- Integrasi penuh parameter stabilitas ke perilaku, suara, dan tingkat ancaman.

### Phase 6 — Horror Director
- Pengelola kejadian dinamis berbasis kondisi trigger, prioritas, cooldown, batas frekuensi, jarak, kompatibilitas misi, dan anti-repetition.

### Phase 7 — Story and Cinematics
- Alur telepon misterius, catatan Jee Miko, insiden Sintya, progresi bab, multi-ending berdasarkan status Sintya & Red Queen.

### Phase 8 — Full Integration
- Integrasi seluruh sistem, audit transisi scene `Boot -> MainMenu -> Prologue -> Laboratory -> Basement -> Ending`, audit Save/Load penuh & recovery korup.

### Phase 9 — Optimization and Release
- Kompilasi Addressables remote & manifest SHA-256 aktual, build APK ARM64 IL2CPP & Windows x64, pengujian perangkat Android nyata (min/mid/high spec), profiling RAM/CPU/GPU/termal, dan publikasi GitHub Release (`v0.1.0` -> `v1.0.0`).
