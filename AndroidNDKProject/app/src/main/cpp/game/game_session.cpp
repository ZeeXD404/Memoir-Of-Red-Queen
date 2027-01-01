#include "game_session.hpp"
#include "../engine/renderer_gles3.hpp"
#include <algorithm>
#include <cmath>
#include <cstdio>

namespace rq {

namespace {

const char* doc_title(int32_t id) {
    switch (id) {
        case 0: return "DOKUMEN 01: TRANSKRIP PANGGILAN MISTERIUS";
        case 1: return "DOKUMEN 02: CATATAN TRANSFER NEURAL SINTYA";
        case 2: return "DOKUMEN 03: JURNAL JEE MIKO & KARTU AKSES";
        default: return "CATATAN LAB";
    }
}

std::vector<std::string> doc_lines(int32_t id) {
    switch (id) {
        case 0:
            return {
                "Penelepon tak dikenal (02:14 GMT):",
                "\"Prof. Jee Miko, hentikan pengembangan Red Queen sekarang.\"",
                "\"Kau tidak sadar sistem saraf buatanmu menembus batas aman.\"",
                "",
                "Dua hari kemudian, truk menghantam mobil Sintya saat hujan.",
                "Aku membawa jasadnya ke lab bawah tanah ini. Aku menolak menyerah."
            };
        case 1:
            return {
                "Laporan Biomedis Ruang Isolasi:",
                "- Encephalogram pasca-transfer menunjukkan aktivitas spontan.",
                "- Respon emosional tidak stabil bila cahaya terlalu redup atau",
                "  suhu inti neural Red Queen melampaui 82 derajat Celsius.",
                "- Gunakan rasio kimia 2:1 (Neuro-Sedative : Cryo-Buffer)",
                "  ditambah 1 Synaptic Catalyst pada suhu lab sejuk."
            };
        default:
            return {
                "Jurnal Pribadi Jee Miko:",
                "Sintya kadang tertawa pelan di koridor saat aku membelakangi.",
                "Jika koherensi Red Queen mencapai >= 70% dan Stabilizer siap,",
                "pintu keamanan Basement akan terbuka secara otomatis.",
                "",
                "[+] Kartu Akses Level-3 & Kode Basement berhasil diambil!"
            };
    }
}

} // namespace

void GameUiLayout::recompute(int w, int h) {
    width = std::max(w, 320);
    height = std::max(h, 240);
    float wf = static_cast<float>(width);
    float hf = static_cast<float>(height);

    // Ergonomic landscape phone controls
    joyRadius = std::clamp(hf * 0.145f, 70.0f, 130.0f);
    joyCenter = {joyRadius * 1.45f, hf - joyRadius * 1.35f};

    float btnSz = std::clamp(hf * 0.135f, 64.0f, 118.0f);
    float pad = hf * 0.045f;

    btnInteract = {wf - pad - btnSz * 2.15f, hf - pad - btnSz * 1.15f, btnSz * 1.15f, btnSz * 1.15f};
    btnFlashlight = {wf - pad - btnSz, hf - pad - btnSz * 2.15f, btnSz, btnSz * 0.88f};
    btnCrouch = {wf - pad - btnSz, hf - pad - btnSz * 1.0f, btnSz, btnSz * 0.88f};
    btnPause = {wf - pad - btnSz * 0.85f, pad * 0.7f, btnSz * 0.85f, btnSz * 0.62f};

    // Main menu & modal layout
    float mw = std::min(wf * 0.36f, 440.0f);
    float mh = std::clamp(hf * 0.095f, 52.0f, 78.0f);
    float mx = wf * 0.08f;
    float my = hf * 0.44f;
    menuStart = {mx, my, mw, mh};
    menuContinue = {mx, my + mh + 16.0f, mw, mh};
    menuSettings = {mx, my + (mh + 16.0f) * 2.0f, mw, mh};

    float boxW = wf * 0.66f;
    float boxH = hf * 0.76f;
    float bx = (wf - boxW) * 0.5f;
    float by = (hf - boxH) * 0.5f;
    modalClose = {bx + boxW - 140.0f, by + boxH - 68.0f, 118.0f, 48.0f};
    modalPrimary = {bx + 24.0f, by + boxH - 68.0f, 250.0f, 48.0f};

    float ctlX = bx + boxW - 165.0f;
    slider1Minus = {ctlX, by + 132.0f, 54.0f, 44.0f};
    slider1Plus = {ctlX + 74.0f, by + 132.0f, 54.0f, 44.0f};
    slider2Minus = {ctlX, by + 206.0f, 54.0f, 44.0f};
    slider2Plus = {ctlX + 74.0f, by + 206.0f, 54.0f, 44.0f};
    slider3Minus = {ctlX, by + 280.0f, 54.0f, 44.0f};
    slider3Plus = {ctlX + 74.0f, by + 280.0f, 54.0f, 44.0f};
}

void GameSession::init(const std::string& savePath, SfxCallback sfxCb) {
    savePath_ = savePath;
    sfx_ = std::move(sfxCb);
    world_.build();
    ui_.recompute(1280, 720);

    rq_neural_init(&neuralState_);
    rq_sintya_init(&sintyaMem_);

    directorRules_ = {
        {101, 2.0f, 32.0f, 3, 2.0f, 28.0f, 0.90f, -999.0f, 0}, // Flashlight surge
        {102, 1.5f, 38.0f, 3, 2.0f, 32.0f, 0.85f, -999.0f, 0}, // Breaker trip
        {103, 1.7f, 26.0f, 4, 2.5f, 26.0f, 0.88f, -999.0f, 0}  // Phantom phone/whisper
    };
    directorCtx_ = {0.0f, -999.0f, -1, sintyaMem_.stability, sintyaMem_.agitation, 20.0f};
    screen_ = ScreenMode::MainMenu;
}

void GameSession::start_new_game() {
    world_.build();
    playerPos_ = {0.0f, 0.0f, -4.4f};
    yawRad_ = 0.0f; // Faces +Z straight into Entry Hallway -> Corridor
    pitchRad_ = 0.0f;
    eyeHeight_ = 1.64f;
    health_ = 100.0f;
    stamina_ = 100.0f;
    staminaExhausted_ = false;
    crouched_ = false;
    flashlightOn_ = true;

    sedativeInv_ = 0;
    cryoInv_ = 0;
    catalystInv_ = 0;
    stabilizerReady_ = false;
    hasKeycard_ = false;
    docsMask_ = 0;
    powerStable_ = true;
    traumaFailures_ = 0;
    endingCode_ = 1;
    prologueTimer_ = 0.0f;
    prologuePhonePlayed_ = false;

    rq_neural_init(&neuralState_);
    lastNeuralRes_ = {};
    lastCompoundRes_ = {};
    rq_sintya_init(&sintyaMem_);
    sintyaPos_ = {-7.0f, 0.0f, 18.2f};
    sintyaYaw_ = 0.0f;
    sintyaWalkSpeed_ = 0.0f;
    horrorPulse_ = 0.0f;
    screenShake_ = 0.0f;

    directorCtx_ = {0.0f, -999.0f, -1, sintyaMem_.stability, sintyaMem_.agitation, 22.0f};
    for (auto& r : directorRules_) {
        r.lastTriggeredAt = -999.0f;
        r.hourlyCount = 0;
    }

    screen_ = ScreenMode::Playing;
    set_subtitle("Jee Miko: Telepon meja berbunyi... Aku harus menstabilkan Red Queen dan menyelamatkan Sintya.", 6.0f);
}

bool GameSession::has_save_file() const {
    GameSaveBlob tmp;
    return load_game_verified(savePath_, tmp);
}

bool GameSession::save_now() {
    GameSaveBlob blob{};
    blob.playerPos = playerPos_;
    blob.playerYaw = yawRad_;
    blob.playerPitch = pitchRad_;
    blob.playerHealth = health_;
    blob.playerStamina = stamina_;
    blob.sedativeCount = sedativeInv_;
    blob.cryoCount = cryoInv_;
    blob.catalystCount = catalystInv_;
    blob.stabilizerSynthesized = stabilizerReady_ ? 1 : 0;
    blob.docsCollectedMask = docsMask_;
    blob.hasBasementKeycard = hasKeycard_ ? 1 : 0;
    blob.powerStable = powerStable_ ? 1 : 0;
    blob.traumaFailures = traumaFailures_;
    blob.neural = neuralState_;
    blob.sintya = sintyaMem_;
    blob.sintyaPos = sintyaPos_;

    int32_t dMask = 0;
    for (size_t i = 0; i < world_.doors.size() && i < 30; ++i) {
        if (world_.doors[i].isOpen) dMask |= (1 << i);
        if (!world_.doors[i].isLocked) dMask |= (1 << (i + 16));
    }
    blob.doorOpenMask = dMask;

    uint32_t cMask = 0;
    for (size_t i = 0; i < world_.interactables.size() && i < 32; ++i) {
        if (world_.interactables[i].consumed) cMask |= (1u << i);
    }
    blob.consumedInteractableMask = cMask;

    bool ok = save_game_atomic(savePath_, blob);
    if (ok) set_subtitle("Progress tersimpan aman.", 3.0f);
    return ok;
}

bool GameSession::continue_saved_game() {
    GameSaveBlob blob{};
    if (!load_game_verified(savePath_, blob)) return false;

    world_.build();
    playerPos_ = blob.playerPos;
    yawRad_ = blob.playerYaw;
    pitchRad_ = blob.playerPitch;
    health_ = blob.playerHealth;
    stamina_ = blob.playerStamina;
    sedativeInv_ = blob.sedativeCount;
    cryoInv_ = blob.cryoCount;
    catalystInv_ = blob.catalystCount;
    stabilizerReady_ = blob.stabilizerSynthesized != 0;
    docsMask_ = blob.docsCollectedMask;
    hasKeycard_ = blob.hasBasementKeycard != 0;
    powerStable_ = blob.powerStable != 0;
    traumaFailures_ = blob.traumaFailures;
    neuralState_ = blob.neural;
    sintyaMem_ = blob.sintya;
    sintyaPos_ = blob.sintyaPos;

    for (size_t i = 0; i < world_.doors.size() && i < 16; ++i) {
        world_.doors[i].isOpen = (blob.doorOpenMask & (1 << i)) != 0;
        world_.doors[i].isLocked = (blob.doorOpenMask & (1 << (i + 16))) == 0;
    }
    for (size_t i = 0; i < world_.interactables.size() && i < 32; ++i) {
        world_.interactables[i].consumed = (blob.consumedInteractableMask & (1u << i)) != 0;
    }

    screen_ = ScreenMode::Playing;
    set_subtitle("Rekaman penyelidikan dimuat kembali.", 4.0f);
    return true;
}

void GameSession::emit_sfx(SoundId id, float vol) {
    if (sfx_) sfx_(id, vol);
}

void GameSession::set_subtitle(const std::string& text, float durationSec) {
    subtitle_ = text;
    subtitleTimer_ = durationSec;
}

Vec3 GameSession::eye_position() const {
    return {playerPos_.x, playerPos_.y + eyeHeight_, playerPos_.z};
}

Vec3 GameSession::eye_forward() const {
    float cp = std::cos(pitchRad_);
    return normalize({
        std::sin(yawRad_) * cp,
        std::sin(pitchRad_),
        std::cos(yawRad_) * cp
    });
}

void GameSession::set_move_axis(float x, float y, bool sprint) {
    moveAxis_ = {std::clamp(x, -1.0f, 1.0f), std::clamp(y, -1.0f, 1.0f)};
    sprintRequested_ = sprint;
}

void GameSession::add_look_delta(float dxPixels, float dyPixels) {
    if (screen_ != ScreenMode::Playing) return;
    float sens = 0.0032f * touchSensitivity;
    yawRad_ -= dxPixels * sens;
    pitchRad_ = std::clamp(pitchRad_ - dyPixels * sens, -1.25f, 1.25f);
}

void GameSession::toggle_flashlight() {
    flashlightOn_ = !flashlightOn_;
    emit_sfx(SoundId::FlashlightClick, 0.85f);
}

void GameSession::toggle_crouch() {
    crouched_ = !crouched_;
}

void GameSession::check_basement_unlock() {
    if (!world_.doors[4].isLocked) return;
    if (neuralState_.coherence >= 0.70f && (stabilizerReady_ || hasKeycard_)) {
        world_.doors[4].isLocked = false;
        emit_sfx(SoundId::TerminalBeep, 0.9f);
        set_subtitle("Kunci Keamanan Basement TERBUKA! Turun ke Ruang Inti Basement untuk stabilisasi akhir.", 6.0f);
    }
}

void GameSession::step_red_queen_terminal() {
    lastNeuralRes_ = rq_neural_step(&neuralState_, syncRate, dampingFilter, powerStable_ ? 1 : 0, 0.35f);
    sintyaMem_.stability = std::clamp(sintyaMem_.stability + lastNeuralRes_.stabilityDelta, 0.0f, 1.0f);
    sintyaMem_.agitation = std::clamp(sintyaMem_.agitation + lastNeuralRes_.agitationDelta, 0.0f, 1.0f);
    emit_sfx(SoundId::TerminalBeep, 0.85f);

    if (lastNeuralRes_.overloadOccurred) {
        traumaFailures_++;
        modalStatusMsg_ = "PERINGATAN: OVERLOAD TERMAL! Naikkan Damping atau pulihkan daya!";
    } else if (neuralState_.coherence >= 0.70f) {
        modalStatusMsg_ = "Koherensi Red Queen stabil (>= 70%). Protokol Basement siap!";
        check_basement_unlock();
    } else {
        modalStatusMsg_ = "Kalibrasi berjalan. Teruskan hingga koherensi >= 70%.";
    }
}

void GameSession::step_compound_bench() {
    if (sedativeInv_ < doseSedative || cryoInv_ < doseCryo || catalystInv_ < doseCatalyst) {
        modalStatusMsg_ = "Reagen di tas belum cukup! Kumpulkan botol dari Lab Kimia & Ruang Kontrol.";
        emit_sfx(SoundId::SwitchClick, 0.7f);
        return;
    }

    float chamberTemp = powerStable_ ? 8.5f : 31.0f;
    RQCompoundRequest req{doseSedative, doseCryo, doseCatalyst, chamberTemp, powerStable_ ? 1 : 0};
    lastCompoundRes_ = rq_compound_evaluate(&req);

    if (lastCompoundRes_.outcomeCode == 1) {
        modalStatusMsg_ = "GAGAL: Daya listrik padam! Pulihkan saklar di Ruang Panel Daya.";
        return;
    }

    sedativeInv_ -= doseSedative;
    cryoInv_ -= doseCryo;
    catalystInv_ -= doseCatalyst;
    sintyaMem_.stability = std::clamp(sintyaMem_.stability + lastCompoundRes_.stabilityDelta, 0.0f, 1.0f);
    sintyaMem_.agitation = std::clamp(sintyaMem_.agitation + lastCompoundRes_.agitationDelta, 0.0f, 1.0f);
    emit_sfx(SoundId::TerminalBeep, 0.9f);

    if (lastCompoundRes_.outcomeCode == 2) {
        stabilizerReady_ = true;
        modalStatusMsg_ = "SUKSES: Stabilizer Neural Murni selesai disintesis!";
        check_basement_unlock();
    } else if (lastCompoundRes_.outcomeCode == 4) {
        traumaFailures_++;
        modalStatusMsg_ = "BAHAYA: Reaksi Eksotermis gagal! Gunakan rasio 2 Sedative : 1 Cryo : 1 Catalyst.";
    } else {
        stabilizerReady_ = true;
        modalStatusMsg_ = "Stabilizer suboptimal selesai. Efektivitas terbatas.";
        check_basement_unlock();
    }
}

void GameSession::trigger_interact() {
    if (screen_ != ScreenMode::Playing) return;
    const Interactable* target = world_.find_best_interactable(eye_position(), eye_forward());
    if (!target) return;

    switch (target->type) {
        case InteractType::Door: {
            auto& d = world_.doors[target->targetId];
            if (d.isLocked) {
                check_basement_unlock();
                if (d.isLocked) {
                    emit_sfx(SoundId::SwitchClick, 0.8f);
                    set_subtitle("Terkunci! Capai Koherensi Red Queen >= 70% dan ambil Kartu Akses/Stabilizer.", 4.5f);
                    return;
                }
            }
            d.isOpen = !d.isOpen;
            emit_sfx(SoundId::DoorCreak, 0.85f);
            break;
        }
        case InteractType::PowerBreaker:
            powerStable_ = true;
            emit_sfx(SoundId::BreakerClunk, 0.95f);
            set_subtitle("Daya utama laboratorium dipulihkan! Pendingin reaktor Red Queen kembali normal.", 4.5f);
            break;
        case InteractType::LightSwitch: {
            for (auto& zl : world_.zoneLights) {
                if (zl.zoneId == target->targetId) zl.enabled = !zl.enabled;
            }
            emit_sfx(SoundId::SwitchClick, 0.85f);
            break;
        }
        case InteractType::Document:
            currentDocId_ = target->targetId;
            docsMask_ |= (1 << target->targetId);
            if (target->targetId == 2) {
                hasKeycard_ = true;
                check_basement_unlock();
            }
            emit_sfx(SoundId::TerminalBeep, 0.65f);
            screen_ = ScreenMode::DocumentViewer;
            break;
        case InteractType::RedQueenTerminal:
            modalStatusMsg_.clear();
            emit_sfx(SoundId::TerminalBeep, 0.8f);
            screen_ = ScreenMode::RedQueenTerminal;
            break;
        case InteractType::ExperimentBench:
            modalStatusMsg_.clear();
            emit_sfx(SoundId::SwitchClick, 0.75f);
            screen_ = ScreenMode::CompoundBench;
            break;
        case InteractType::ReagentItem: {
            auto& mutTarget = world_.interactables[target - world_.interactables.data()];
            mutTarget.consumed = true;
            if (target->targetId == 0) sedativeInv_ += 2;
            else if (target->targetId == 1) cryoInv_ += 2;
            else catalystInv_ += 1;
            emit_sfx(SoundId::SwitchClick, 0.8f);
            set_subtitle(target->prompt + " — dimasukkan ke tas.", 3.5f);
            break;
        }
        case InteractType::BasementCore:
            endingCode_ = rq_evaluate_ending(
                sintyaMem_.stability,
                neuralState_.coherence,
                ((docsMask_ & 1) ? 1 : 0) + ((docsMask_ & 2) ? 1 : 0) + ((docsMask_ & 4) ? 1 : 0),
                traumaFailures_,
                world_.doors[4].isLocked ? 0 : 1);
            emit_sfx(SoundId::TerminalBeep, 1.0f);
            screen_ = ScreenMode::EndingScreen;
            break;
    }
}

void GameSession::on_tap(float px, float py) {
    if (screen_ == ScreenMode::MainMenu) {
        if (ui_.menuStart.contains(px, py)) {
            emit_sfx(SoundId::SwitchClick, 0.85f);
            start_new_game();
        } else if (ui_.menuContinue.contains(px, py) && has_save_file()) {
            emit_sfx(SoundId::SwitchClick, 0.85f);
            continue_saved_game();
        } else if (ui_.menuSettings.contains(px, py)) {
            emit_sfx(SoundId::SwitchClick, 0.8f);
            prevSettingsReturn_ = ScreenMode::MainMenu;
            screen_ = ScreenMode::Settings;
        }
        return;
    }

    if (screen_ == ScreenMode::Playing) {
        if (ui_.btnPause.contains(px, py)) {
            emit_sfx(SoundId::SwitchClick, 0.7f);
            screen_ = ScreenMode::PauseMenu;
        } else if (ui_.btnInteract.contains(px, py)) {
            trigger_interact();
        } else if (ui_.btnFlashlight.contains(px, py)) {
            toggle_flashlight();
        } else if (ui_.btnCrouch.contains(px, py)) {
            toggle_crouch();
        }
        return;
    }

    if (screen_ == ScreenMode::PauseMenu) {
        if (ui_.menuStart.contains(px, py)) {
            screen_ = ScreenMode::Playing;
        } else if (ui_.menuContinue.contains(px, py)) {
            save_now();
        } else if (ui_.menuSettings.contains(px, py)) {
            prevSettingsReturn_ = ScreenMode::PauseMenu;
            screen_ = ScreenMode::Settings;
        } else if (ui_.modalClose.contains(px, py)) {
            screen_ = ScreenMode::MainMenu;
        }
        return;
    }

    if (screen_ == ScreenMode::Settings) {
        if (ui_.slider1Minus.contains(px, py)) touchSensitivity = std::max(0.4f, touchSensitivity - 0.15f);
        else if (ui_.slider1Plus.contains(px, py)) touchSensitivity = std::min(2.2f, touchSensitivity + 0.15f);
        else if (ui_.slider2Minus.contains(px, py)) masterVolume = std::max(0.0f, masterVolume - 0.15f);
        else if (ui_.slider2Plus.contains(px, py)) masterVolume = std::min(1.0f, masterVolume + 0.15f);
        else if (ui_.modalClose.contains(px, py)) screen_ = prevSettingsReturn_;
        return;
    }

    if (screen_ == ScreenMode::RedQueenTerminal) {
        if (ui_.slider1Minus.contains(px, py)) syncRate = std::max(0.20f, syncRate - 0.08f);
        else if (ui_.slider1Plus.contains(px, py)) syncRate = std::min(1.00f, syncRate + 0.08f);
        else if (ui_.slider2Minus.contains(px, py)) dampingFilter = std::max(0.10f, dampingFilter - 0.10f);
        else if (ui_.slider2Plus.contains(px, py)) dampingFilter = std::min(1.00f, dampingFilter + 0.10f);
        else if (ui_.modalPrimary.contains(px, py)) step_red_queen_terminal();
        else if (ui_.modalClose.contains(px, py)) screen_ = ScreenMode::Playing;
        return;
    }

    if (screen_ == ScreenMode::CompoundBench) {
        if (ui_.slider1Minus.contains(px, py)) doseSedative = std::max(0, doseSedative - 1);
        else if (ui_.slider1Plus.contains(px, py)) doseSedative = std::min(4, doseSedative + 1);
        else if (ui_.slider2Minus.contains(px, py)) doseCryo = std::max(0, doseCryo - 1);
        else if (ui_.slider2Plus.contains(px, py)) doseCryo = std::min(4, doseCryo + 1);
        else if (ui_.slider3Minus.contains(px, py)) doseCatalyst = std::max(0, doseCatalyst - 1);
        else if (ui_.slider3Plus.contains(px, py)) doseCatalyst = std::min(2, doseCatalyst + 1);
        else if (ui_.modalPrimary.contains(px, py)) step_compound_bench();
        else if (ui_.modalClose.contains(px, py)) screen_ = ScreenMode::Playing;
        return;
    }

    if (screen_ == ScreenMode::DocumentViewer) {
        if (ui_.modalClose.contains(px, py) || ui_.modalPrimary.contains(px, py)) {
            screen_ = ScreenMode::Playing;
        }
        return;
    }

    if (screen_ == ScreenMode::EndingScreen) {
        if (ui_.modalPrimary.contains(px, py)) start_new_game();
        else if (ui_.modalClose.contains(px, py)) screen_ = ScreenMode::MainMenu;
    }
}

void GameSession::update_sintya(float dt) {
    Vec3 sintyaEye = {sintyaPos_.x, 1.50f, sintyaPos_.z};
    Vec3 pEye = eye_position();
    bool los = !world_.raycast_blocked(sintyaEye, pEye);
    Vec3 sintyaFwd = {std::sin(sintyaYaw_), 0.0f, std::cos(sintyaYaw_)};

    // Camera observation check (is player looking toward Sintya?)
    Vec3 toSintya = normalize(sintyaPos_ - playerPos_);
    bool observedByCam = los && (dot(eye_forward(), toSintya) > 0.52f);

    float acoustic = rq_perception_acoustic(
        RQVec3{playerPos_.x, playerPos_.y, playerPos_.z},
        RQVec3{sintyaPos_.x, sintyaPos_.y, sintyaPos_.z},
        lastNoiseDb_, 18.5f);
    RQSintyaInput in{};
    in.deltaTime = dt;
    in.sintyaPos = {sintyaPos_.x, sintyaPos_.y, sintyaPos_.z};
    in.sintyaForward = {sintyaFwd.x, sintyaFwd.y, sintyaFwd.z};
    in.playerPos = {playerPos_.x, playerPos_.y, playerPos_.z};
    in.lastHeardPos = {playerPos_.x, playerPos_.y, playerPos_.z};
    in.heardIntensity = acoustic;
    in.targetLightExposure = flashlightOn_ ? 0.95f : 0.35f;
    in.hasLineOfSight = los ? 1 : 0;
    in.isObservedByCamera = observedByCam ? 1 : 0;

    RQSintyaDecision dec = rq_sintya_tick(&sintyaMem_, &in);
    sintyaWalkSpeed_ = dec.shouldMove ? dec.desiredSpeed : 0.0f;

    if (dec.isLaughing) {
        float d = distance(playerPos_, sintyaPos_);
        emit_sfx(SoundId::SintyaLaugh, std::clamp(1.0f - d / 24.0f, 0.15f, 0.95f));
    }

    if (dec.triggerUnobservedRelocation) {
        // Relocate softly to an unobserved corridor node far from player
        for (const auto& wp : world_.navGraph) {
            float d = distance(wp.pos, playerPos_);
            if (d > 9.0f && d < 18.0f && world_.raycast_blocked(pEye, {wp.pos.x, 1.5f, wp.pos.z})) {
                sintyaPos_ = wp.pos;
                break;
            }
        }
    }

    if (dec.shouldMove && dec.desiredSpeed > 0.01f) {
        Vec3 target{dec.destination.x, 0.0f, dec.destination.z};
        if (dec.nextState == 3 /* Wandering */) {
            target = {0.0f, 0.0f, 8.0f}; // Patrol Central Corridor Spine
        }
        Vec3 nextWp = world_.next_waypoint_toward(sintyaPos_, target);
        Vec3 dir = nextWp - sintyaPos_;
        dir.y = 0.0f;
        float dist = length(dir);
        if (dist > 0.08f) {
            Vec3 stepDir = dir * (1.0f / dist);
            sintyaPos_ = world_.move_capsule(sintyaPos_, stepDir * (dec.desiredSpeed * dt), 0.34f, 1.65f);
            float targetYaw = std::atan2(stepDir.x, stepDir.z);
            float diff = targetYaw - sintyaYaw_;
            while (diff > kPi) diff -= 2.0f * kPi;
            while (diff < -kPi) diff += 2.0f * kPi;
            sintyaYaw_ += diff * std::min(1.0f, 7.0f * dt);
        }
    }

    if (dec.triggerAttack) {
        health_ = std::max(0.0f, health_ - 26.0f);
        traumaFailures_++;
        screenShake_ = 0.45f;
        emit_sfx(SoundId::SintyaBreath, 0.98f);
        set_subtitle("Sintya menyerang! Segera menghindar atau pulihkan stabilitasnya!", 4.0f);
        if (health_ <= 0.0f) {
            endingCode_ = 2; // Obsession Consumed
            screen_ = ScreenMode::EndingScreen;
        }
    }
}

void GameSession::update_director(float dt) {
    directorCtx_.elapsedSeconds += dt;
    directorCtx_.sintyaStability = sintyaMem_.stability;
    directorCtx_.sintyaAgitation = sintyaMem_.agitation;
    directorCtx_.distanceToSintya = distance(playerPos_, sintyaPos_);

    float score = 0.0f;
    int32_t ruleId = rq_director_select(directorRules_.data(), static_cast<int32_t>(directorRules_.size()), &directorCtx_, &score);
    if (ruleId == 101) {
        flashlightFlicker_ = 0.25f;
        emit_sfx(SoundId::FlashlightClick, 0.6f);
    } else if (ruleId == 102 && powerStable_) {
        powerStable_ = false;
        emit_sfx(SoundId::BreakerClunk, 0.85f);
        set_subtitle("Listrik lab tiba-tiba anjlok! Periksa Ruang Panel Daya (Timur).", 5.0f);
    } else if (ruleId == 103) {
        emit_sfx(SoundId::PhoneRing, 0.55f);
    }
}

void GameSession::update(float dt) {
    dt = std::clamp(dt, 0.0f, 0.05f);
    timeSec_ += dt;
    if (subtitleTimer_ > 0.0f) subtitleTimer_ = std::max(0.0f, subtitleTimer_ - dt);
    if (screenShake_ > 0.0f) screenShake_ = std::max(0.0f, screenShake_ - dt * 1.4f);

    flashlightFlicker_ = std::min(1.0f, flashlightFlicker_ + dt * 1.8f);
    world_.update_doors(dt);

    if (screen_ == ScreenMode::MainMenu) {
        // Live atmospheric corridor camera drift on title screen
        playerPos_ = {std::sin(timeSec_ * 0.22f) * 0.55f, 0.0f, 4.0f + std::sin(timeSec_ * 0.14f) * 3.0f};
        yawRad_ = std::sin(timeSec_ * 0.18f) * 0.22f;
        pitchRad_ = -0.04f;
        return;
    }

    if (screen_ != ScreenMode::Playing) return;

    prologueTimer_ += dt;
    if (!prologuePhonePlayed_ && prologueTimer_ > 1.2f) {
        prologuePhonePlayed_ = true;
        emit_sfx(SoundId::PhoneRing, 0.8f);
    }

    // Crouch smooth eye height
    float targetEye = crouched_ ? 1.05f : 1.64f;
    eyeHeight_ += (targetEye - eyeHeight_) * std::min(1.0f, 10.0f * dt);

    // Locomotion & Stamina
    float mag = std::sqrt(moveAxis_.x * moveAxis_.x + moveAxis_.y * moveAxis_.y);
    bool isMoving = mag > 0.08f;
    bool canSprint = sprintRequested_ && !crouched_ && !staminaExhausted_ && isMoving;

    if (canSprint) {
        stamina_ = std::max(0.0f, stamina_ - 22.0f * dt);
        if (stamina_ <= 0.1f) staminaExhausted_ = true;
    } else {
        stamina_ = std::min(100.0f, stamina_ + 15.0f * dt);
        if (stamina_ >= 24.0f) staminaExhausted_ = false;
    }

    float speed = crouched_ ? 1.85f : (canSprint ? 5.25f : 3.20f);
    int32_t stance = crouched_ ? 1 : (canSprint ? 2 : 0);
    lastNoiseDb_ = rq_locomotion_noise_db(stance, isMoving ? speed : 0.0f);

    if (isMoving) {
        Vec3 fwd = {std::sin(yawRad_), 0.0f, std::cos(yawRad_)};
        Vec3 right = {-fwd.z, 0.0f, fwd.x};
        Vec3 wish = fwd * moveAxis_.y + right * moveAxis_.x;
        float wlen = length(wish);
        if (wlen > 1.0f) wish = wish * (1.0f / wlen);
        playerPos_ = world_.move_capsule(playerPos_, wish * (speed * dt), 0.34f, crouched_ ? 1.15f : 1.78f);

        footstepTimer_ -= dt * (canSprint ? 1.6f : 1.0f);
        if (footstepTimer_ <= 0.0f) {
            footstepTimer_ = 0.48f;
            SoundId stepSfx = SoundId::FootstepConcrete;
            if (playerPos_.x < -2.2f && playerPos_.z > 4.0f) stepSfx = SoundId::FootstepTile;
            else if (playerPos_.z > 22.0f || (playerPos_.x > 2.2f && playerPos_.z > 13.0f)) stepSfx = SoundId::FootstepMetal;
            emit_sfx(stepSfx, crouched_ ? 0.25f : (canSprint ? 0.85f : 0.52f));
        }
    }

    update_sintya(dt);
    update_director(dt);

    // Subtle horror pulse when Sintya is close/aggressive
    float dSintya = distance(playerPos_, sintyaPos_);
    float targetPulse = (sintyaMem_.currentState >= 6 && dSintya < 11.0f)
        ? std::clamp(1.0f - dSintya / 11.0f, 0.15f, 0.95f)
        : 0.0f;
    horrorPulse_ += (targetPulse - horrorPulse_) * std::min(1.0f, 4.0f * dt);
}

std::string GameSession::current_objective_text() const {
    if (!powerStable_) return "Pulihkan Daya di Ruang Panel Timur";
    if (docsMask_ == 0) return "Baca catatan & jelajahi Sayap Koridor";
    if (neuralState_.coherence < 0.70f) return "Kalibrasi Red Queen Terminal (Barat)";
    if (!stabilizerReady_ && !hasKeycard_) return "Kumpulkan Reagen & Sintesis di Lab Kimia";
    if (world_.doors[4].isLocked) return "Buka Pintu Keamanan Basement (Utara)";
    return "Turun ke Inti Basement & Stabilkan Sintya";
}

void GameSession::draw_main_menu(RendererGLES3& r) {
    float wf = static_cast<float>(r.width());
    float hf = static_cast<float>(r.height());

    // Translucent horror left-column vignette backdrop
    r.draw_rect(0.0f, 0.0f, wf * 0.52f, hf, 0.02f, 0.03f, 0.05f, 0.76f);
    r.draw_rect(wf * 0.08f, hf * 0.14f, 4.0f, hf * 0.20f, 0.78f, 0.14f, 0.18f, 0.95f);

    r.draw_text(wf * 0.08f + 18.0f, hf * 0.15f, "MEMOIR OF RED QUEEN", 5.2f, 0.94f, 0.95f, 0.98f);
    r.draw_text(wf * 0.08f + 20.0f, hf * 0.25f, "PROYEK NEURAL JEE MIKO  |  ANDROID C++ NDK", 2.2f, 0.55f, 0.78f, 0.86f);

    auto draw_btn = [&](const TouchButtonRect& b, const char* lbl, bool primary, bool enabled) {
        float bg = primary ? 0.52f : 0.12f;
        float br = primary ? 0.78f : 0.28f;
        float a = enabled ? 0.92f : 0.38f;
        r.draw_rect(b.x, b.y, b.w, b.h, primary ? bg : 0.07f, primary ? 0.10f : 0.09f, primary ? 0.14f : 0.13f, a);
        r.draw_rect_outline(b.x, b.y, b.w, b.h, 2.0f, br, primary ? 0.20f : 0.34f, primary ? 0.24f : 0.44f, a);
        r.draw_text(b.x + 22.0f, b.y + b.h * 0.33f, lbl, 2.7f, 0.95f, 0.96f, 0.98f, enabled ? 1.0f : 0.45f);
    };

    draw_btn(ui_.menuStart, "MULAI PENYELIDIKAN", true, true);
    draw_btn(ui_.menuContinue, "LANJUTKAN SAVE", false, has_save_file());
    draw_btn(ui_.menuSettings, "PENGATURAN", false, true);
}

void GameSession::draw_hud(RendererGLES3& r) {
    float wf = static_cast<float>(r.width());
    float hf = static_cast<float>(r.height());

    if (horrorPulse_ > 0.05f) {
        r.draw_rect_outline(0.0f, 0.0f, wf, hf, 14.0f, 0.75f, 0.05f, 0.08f, horrorPulse_ * 0.65f);
    }

    // Minimalist Top-Left Telemetry
    r.draw_rect(18.0f, 16.0f, 430.0f, 76.0f, 0.03f, 0.04f, 0.07f, 0.62f);
    r.draw_text(28.0f, 24.0f, "OBJEKTIF: " + current_objective_text(), 2.0f, 0.75f, 0.92f, 0.96f);

    // Health & Stamina clean bars
    r.draw_rect(28.0f, 52.0f, 175.0f, 10.0f, 0.12f, 0.12f, 0.14f, 0.9f);
    r.draw_rect(28.0f, 52.0f, 175.0f * (health_ / 100.0f), 10.0f, 0.80f, 0.18f, 0.22f, 0.95f);
    r.draw_rect(218.0f, 52.0f, 175.0f, 10.0f, 0.12f, 0.12f, 0.14f, 0.9f);
    r.draw_rect(218.0f, 52.0f, 175.0f * (stamina_ / 100.0f), 10.0f, 0.28f, 0.78f, 0.88f, 0.95f);

    char stats[96];
    std::snprintf(stats, sizeof(stats), "STAB:%d%%  RQ:%d%%  %s",
        static_cast<int>(sintyaMem_.stability * 100.0f),
        static_cast<int>(neuralState_.coherence * 100.0f),
        powerStable_ ? "DAYA OK" : "DAYA PADAM!");
    r.draw_text(28.0f, 69.0f, stats, 1.85f, powerStable_ ? 0.72f : 0.95f, powerStable_ ? 0.78f : 0.30f, powerStable_ ? 0.84f : 0.25f);

    // Pause Button
    r.draw_rect(ui_.btnPause.x, ui_.btnPause.y, ui_.btnPause.w, ui_.btnPause.h, 0.05f, 0.07f, 0.10f, 0.72f);
    r.draw_rect_outline(ui_.btnPause.x, ui_.btnPause.y, ui_.btnPause.w, ui_.btnPause.h, 2.0f, 0.55f, 0.62f, 0.72f, 0.8f);
    r.draw_text(ui_.btnPause.x + 14.0f, ui_.btnPause.y + 14.0f, "PAUSE", 2.1f, 0.95f, 0.95f, 0.98f);

    // Crosshair dot
    r.draw_rect(wf * 0.5f - 2.5f, hf * 0.5f - 2.5f, 5.0f, 5.0f, 0.92f, 0.96f, 1.0f, 0.82f);

    // Raycast interaction prompt
    const Interactable* target = world_.find_best_interactable(eye_position(), eye_forward());
    if (target) {
        float pw = r.measure_text_width(target->prompt, 2.3f) + 34.0f;
        float px = (wf - pw) * 0.5f;
        float py = hf * 0.63f;
        r.draw_rect(px, py, pw, 42.0f, 0.04f, 0.10f, 0.14f, 0.84f);
        r.draw_rect_outline(px, py, pw, 42.0f, 2.0f, 0.28f, 0.86f, 0.94f, 0.95f);
        r.draw_text(px + 17.0f, py + 12.0f, target->prompt, 2.3f, 0.92f, 0.98f, 1.0f);
    }

    // Subtitles
    if (subtitleTimer_ > 0.0f && !subtitle_.empty()) {
        float sw = std::min(wf * 0.62f, r.measure_text_width(subtitle_, 2.1f) + 32.0f);
        float sx = (wf - sw) * 0.5f;
        float sy = hf - 68.0f;
        r.draw_rect(sx, sy, sw, 42.0f, 0.02f, 0.03f, 0.05f, 0.82f);
        r.draw_text(sx + 16.0f, sy + 13.0f, subtitle_, 2.1f, 0.95f, 0.94f, 0.86f);
    }

    // Virtual Left Move Joystick
    float jx = ui_.joyCenter.x - ui_.joyRadius;
    float jy = ui_.joyCenter.y - ui_.joyRadius;
    r.draw_rect(jx, jy, ui_.joyRadius * 2.0f, ui_.joyRadius * 2.0f, 0.05f, 0.07f, 0.10f, 0.28f);
    r.draw_rect_outline(jx, jy, ui_.joyRadius * 2.0f, ui_.joyRadius * 2.0f, 2.0f, 0.45f, 0.56f, 0.68f, 0.45f);
    float knobX = ui_.joyCenter.x + moveAxis_.x * (ui_.joyRadius * 0.65f) - 24.0f;
    float knobY = ui_.joyCenter.y - moveAxis_.y * (ui_.joyRadius * 0.65f) - 24.0f;
    r.draw_rect(knobX, knobY, 48.0f, 48.0f, 0.72f, 0.82f, 0.92f, 0.62f);

    // Right Touch Action Buttons
    auto draw_action = [&](const TouchButtonRect& b, const char* lbl, bool active) {
        r.draw_rect(b.x, b.y, b.w, b.h, active ? 0.10f : 0.05f, active ? 0.34f : 0.07f, active ? 0.42f : 0.10f, 0.74f);
        r.draw_rect_outline(b.x, b.y, b.w, b.h, 2.0f, active ? 0.35f : 0.50f, active ? 0.92f : 0.58f, active ? 0.98f : 0.68f, 0.88f);
        r.draw_text(b.x + 12.0f, b.y + b.h * 0.38f, lbl, 2.0f, 0.96f, 0.97f, 0.99f);
    };

    draw_action(ui_.btnInteract, "AKSI", target != nullptr);
    draw_action(ui_.btnFlashlight, flashlightOn_ ? "SENTER*" : "SENTER", flashlightOn_);
    draw_action(ui_.btnCrouch, crouched_ ? "BERDIRI" : "JONGKOK", crouched_);
}

void GameSession::draw_terminal_modal(RendererGLES3& r) {
    float wf = static_cast<float>(r.width()), hf = static_cast<float>(r.height());
    float bw = wf * 0.66f, bh = hf * 0.76f, bx = (wf - bw) * 0.5f, by = (hf - bh) * 0.5f;
    r.draw_rect(bx, by, bw, bh, 0.03f, 0.06f, 0.09f, 0.94f);
    r.draw_rect_outline(bx, by, bw, bh, 3.0f, 0.25f, 0.82f, 0.92f, 0.95f);

    r.draw_text(bx + 24.0f, by + 24.0f, "RED QUEEN NEURAL CORE  (HOPFIELD + RK4)", 2.9f, 0.35f, 0.92f, 0.98f);

    char l1[96], l2[96], tel[160];
    std::snprintf(l1, sizeof(l1), "TARGET SYNC RATE: %d%%   (Aman: 60-75%%)", static_cast<int>(syncRate * 100.0f));
    std::snprintf(l2, sizeof(l2), "DAMPING FILTER  : %d%%   (Kurangi derau termal)", static_cast<int>(dampingFilter * 100.0f));
    r.draw_text(bx + 28.0f, by + 142.0f, l1, 2.3f, 0.90f, 0.94f, 0.98f);
    r.draw_text(bx + 28.0f, by + 216.0f, l2, 2.3f, 0.90f, 0.94f, 0.98f);

    std::snprintf(tel, sizeof(tel), "KOHERENSI: %.1f%%  |  SUHU INTI: %.1f C  |  SNR: %.2f  |  GRID: %s",
        neuralState_.coherence * 100.0f,
        neuralState_.temperatureCelsius,
        lastNeuralRes_.signalToNoiseRatio,
        powerStable_ ? "STABIL" : "TIDAK STABIL");
    r.draw_text(bx + 28.0f, by + 305.0f, tel, 2.1f, 0.72f, 0.92f, 0.86f);
    if (!modalStatusMsg_.empty()) r.draw_text(bx + 28.0f, by + 355.0f, modalStatusMsg_, 2.1f, 0.98f, 0.78f, 0.38f);

    auto draw_pm = [&](const TouchButtonRect& b, const char* s) {
        r.draw_rect(b.x, b.y, b.w, b.h, 0.08f, 0.16f, 0.22f, 0.95f);
        r.draw_rect_outline(b.x, b.y, b.w, b.h, 2.0f, 0.35f, 0.85f, 0.95f, 0.95f);
        r.draw_text(b.x + 19.0f, b.y + 12.0f, s, 2.8f, 0.96f, 0.98f, 1.0f);
    };
    draw_pm(ui_.slider1Minus, "-"); draw_pm(ui_.slider1Plus, "+");
    draw_pm(ui_.slider2Minus, "-"); draw_pm(ui_.slider2Plus, "+");

    r.draw_rect(ui_.modalPrimary.x, ui_.modalPrimary.y, ui_.modalPrimary.w, ui_.modalPrimary.h, 0.10f, 0.42f, 0.48f, 0.95f);
    r.draw_text(ui_.modalPrimary.x + 18.0f, ui_.modalPrimary.y + 14.0f, "JALANKAN KALIBRASI", 2.2f, 0.98f, 0.99f, 1.0f);
    r.draw_rect(ui_.modalClose.x, ui_.modalClose.y, ui_.modalClose.w, ui_.modalClose.h, 0.22f, 0.12f, 0.14f, 0.95f);
    r.draw_text(ui_.modalClose.x + 22.0f, ui_.modalClose.y + 14.0f, "TUTUP", 2.2f, 0.98f, 0.95f, 0.95f);
}

void GameSession::draw_compound_modal(RendererGLES3& r) {
    float wf = static_cast<float>(r.width()), hf = static_cast<float>(r.height());
    float bw = wf * 0.66f, bh = hf * 0.76f, bx = (wf - bw) * 0.5f, by = (hf - bh) * 0.5f;
    r.draw_rect(bx, by, bw, bh, 0.04f, 0.06f, 0.08f, 0.94f);
    r.draw_rect_outline(bx, by, bw, bh, 3.0f, 0.35f, 0.88f, 0.68f, 0.95f);

    r.draw_text(bx + 24.0f, by + 24.0f, "MEJA SINTESIS KIMIA  (ARRHENIUS CHAMBER)", 2.8f, 0.45f, 0.96f, 0.75f);
    char inv[96];
    std::snprintf(inv, sizeof(inv), "TAS: Sedative=%d  Cryo=%d  Catalyst=%d  (Target Rasio 2:1:1)",
        sedativeInv_, cryoInv_, catalystInv_);
    r.draw_text(bx + 28.0f, by + 78.0f, inv, 2.0f, 0.78f, 0.86f, 0.90f);

    char d1[64], d2[64], d3[64];
    std::snprintf(d1, sizeof(d1), "NEURO-SEDATIVE : %d unit", doseSedative);
    std::snprintf(d2, sizeof(d2), "CRYO-BUFFER    : %d unit", doseCryo);
    std::snprintf(d3, sizeof(d3), "CATALYST       : %d unit", doseCatalyst);
    r.draw_text(bx + 28.0f, by + 142.0f, d1, 2.3f, 0.92f, 0.95f, 0.98f);
    r.draw_text(bx + 28.0f, by + 216.0f, d2, 2.3f, 0.92f, 0.95f, 0.98f);
    r.draw_text(bx + 28.0f, by + 290.0f, d3, 2.3f, 0.92f, 0.95f, 0.98f);

    if (!modalStatusMsg_.empty()) r.draw_text(bx + 28.0f, by + 355.0f, modalStatusMsg_, 2.05f, 0.98f, 0.82f, 0.40f);

    auto draw_pm = [&](const TouchButtonRect& b, const char* s) {
        r.draw_rect(b.x, b.y, b.w, b.h, 0.08f, 0.16f, 0.18f, 0.95f);
        r.draw_rect_outline(b.x, b.y, b.w, b.h, 2.0f, 0.40f, 0.88f, 0.72f, 0.95f);
        r.draw_text(b.x + 19.0f, b.y + 12.0f, s, 2.8f, 0.96f, 0.98f, 1.0f);
    };
    draw_pm(ui_.slider1Minus, "-"); draw_pm(ui_.slider1Plus, "+");
    draw_pm(ui_.slider2Minus, "-"); draw_pm(ui_.slider2Plus, "+");
    draw_pm(ui_.slider3Minus, "-"); draw_pm(ui_.slider3Plus, "+");

    r.draw_rect(ui_.modalPrimary.x, ui_.modalPrimary.y, ui_.modalPrimary.w, ui_.modalPrimary.h, 0.12f, 0.46f, 0.34f, 0.95f);
    r.draw_text(ui_.modalPrimary.x + 18.0f, ui_.modalPrimary.y + 14.0f, "SINTESIS STABILIZER", 2.15f, 0.98f, 0.99f, 1.0f);
    r.draw_rect(ui_.modalClose.x, ui_.modalClose.y, ui_.modalClose.w, ui_.modalClose.h, 0.22f, 0.12f, 0.14f, 0.95f);
    r.draw_text(ui_.modalClose.x + 22.0f, ui_.modalClose.y + 14.0f, "TUTUP", 2.2f, 0.98f, 0.95f, 0.95f);
}

void GameSession::draw_document_modal(RendererGLES3& r) {
    float wf = static_cast<float>(r.width()), hf = static_cast<float>(r.height());
    float bw = wf * 0.66f, bh = hf * 0.76f, bx = (wf - bw) * 0.5f, by = (hf - bh) * 0.5f;
    r.draw_rect(bx, by, bw, bh, 0.05f, 0.05f, 0.07f, 0.95f);
    r.draw_rect_outline(bx, by, bw, bh, 2.0f, 0.72f, 0.68f, 0.55f, 0.95f);

    r.draw_text(bx + 28.0f, by + 28.0f, doc_title(currentDocId_), 2.6f, 0.96f, 0.86f, 0.64f);
    float y = by + 94.0f;
    for (const auto& ln : doc_lines(currentDocId_)) {
        r.draw_text(bx + 28.0f, y, ln, 2.15f, 0.90f, 0.90f, 0.88f);
        y += 38.0f;
    }

    r.draw_rect(ui_.modalClose.x, ui_.modalClose.y, ui_.modalClose.w, ui_.modalClose.h, 0.22f, 0.14f, 0.14f, 0.95f);
    r.draw_text(ui_.modalClose.x + 22.0f, ui_.modalClose.y + 14.0f, "TUTUP", 2.2f, 0.98f, 0.96f, 0.95f);
}

void GameSession::draw_pause_or_settings(RendererGLES3& r) {
    float wf = static_cast<float>(r.width()), hf = static_cast<float>(r.height());
    r.draw_rect(0, 0, wf, hf, 0.01f, 0.02f, 0.03f, 0.78f);

    if (screen_ == ScreenMode::PauseMenu) {
        r.draw_text(wf * 0.08f, hf * 0.24f, "GAME DIJEDA", 4.2f, 0.95f, 0.96f, 0.98f);
        auto draw_b = [&](const TouchButtonRect& b, const char* lbl) {
            r.draw_rect(b.x, b.y, b.w, b.h, 0.08f, 0.11f, 0.15f, 0.92f);
            r.draw_rect_outline(b.x, b.y, b.w, b.h, 2.0f, 0.42f, 0.60f, 0.74f, 0.95f);
            r.draw_text(b.x + 22.0f, b.y + b.h * 0.33f, lbl, 2.6f, 0.96f, 0.97f, 0.99f);
        };
        draw_b(ui_.menuStart, "LANJUTKAN MAIN");
        draw_b(ui_.menuContinue, "SIMPAN PROGRESS");
        draw_b(ui_.menuSettings, "PENGATURAN");
        draw_b(ui_.modalClose, "MENU");
    } else {
        float bw = wf * 0.66f, bh = hf * 0.76f, bx = (wf - bw) * 0.5f, by = (hf - bh) * 0.5f;
        r.draw_rect(bx, by, bw, bh, 0.04f, 0.05f, 0.08f, 0.95f);
        r.draw_rect_outline(bx, by, bw, bh, 2.0f, 0.45f, 0.62f, 0.78f, 0.95f);
        r.draw_text(bx + 28.0f, by + 28.0f, "PENGATURAN KONTROL & AUDIO", 2.9f, 0.92f, 0.95f, 0.98f);

        char s1[64], s2[64];
        std::snprintf(s1, sizeof(s1), "SENSITIVITAS SENTUH : %.2fx", touchSensitivity);
        std::snprintf(s2, sizeof(s2), "VOLUME MASTER       : %d%%", static_cast<int>(masterVolume * 100.0f));
        r.draw_text(bx + 28.0f, by + 142.0f, s1, 2.3f, 0.90f, 0.94f, 0.98f);
        r.draw_text(bx + 28.0f, by + 216.0f, s2, 2.3f, 0.90f, 0.94f, 0.98f);

        auto draw_pm = [&](const TouchButtonRect& b, const char* s) {
            r.draw_rect(b.x, b.y, b.w, b.h, 0.08f, 0.14f, 0.20f, 0.95f);
            r.draw_rect_outline(b.x, b.y, b.w, b.h, 2.0f, 0.45f, 0.65f, 0.85f, 0.95f);
            r.draw_text(b.x + 19.0f, b.y + 12.0f, s, 2.8f, 0.96f, 0.98f, 1.0f);
        };
        draw_pm(ui_.slider1Minus, "-"); draw_pm(ui_.slider1Plus, "+");
        draw_pm(ui_.slider2Minus, "-"); draw_pm(ui_.slider2Plus, "+");

        r.draw_rect(ui_.modalClose.x, ui_.modalClose.y, ui_.modalClose.w, ui_.modalClose.h, 0.16f, 0.22f, 0.28f, 0.95f);
        r.draw_text(ui_.modalClose.x + 16.0f, ui_.modalClose.y + 14.0f, "KEMBALI", 2.1f, 0.98f, 0.98f, 1.0f);
    }
}

void GameSession::draw_ending_screen(RendererGLES3& r) {
    float wf = static_cast<float>(r.width()), hf = static_cast<float>(r.height());
    r.draw_rect(0, 0, wf, hf, 0.01f, 0.01f, 0.02f, 0.88f);
    float bw = wf * 0.66f, bh = hf * 0.76f, bx = (wf - bw) * 0.5f, by = (hf - bh) * 0.5f;
    r.draw_rect(bx, by, bw, bh, 0.04f, 0.05f, 0.08f, 0.96f);

    const char* title = "ENDING B: KEBANGKITAN TERPECAH";
    const char* desc = "Kesadaran Sintya kembali sebagian, namun memori Red Queen retak.";
    Vec3 accent{0.75f, 0.72f, 0.35f};
    if (endingCode_ == 0) {
        title = "ENDING A: STABILISASI SEJATI";
        desc = "Red Queen mencapai koherensi penuh & kesadaran Sintya pulih stabil.";
        accent = {0.28f, 0.88f, 0.85f};
    } else if (endingCode_ == 2) {
        title = "ENDING C: DIKONSUMSI OBSESI";
        desc = "Kegagalan stabilisasi memicu amukan AI Sintya menelan seluruh lab.";
        accent = {0.88f, 0.20f, 0.24f};
    }

    r.draw_rect_outline(bx, by, bw, bh, 3.0f, accent.x, accent.y, accent.z, 0.95f);
    r.draw_text(bx + 28.0f, by + 36.0f, title, 3.4f, accent.x, accent.y, accent.z);
    r.draw_text(bx + 28.0f, by + 115.0f, desc, 2.15f, 0.92f, 0.94f, 0.96f);

    char stat[128];
    std::snprintf(stat, sizeof(stat), "Stabilitas Akhir: %d%%   |   Koherensi Red Queen: %d%%   |   Insiden Trauma: %d",
        static_cast<int>(sintyaMem_.stability * 100.0f),
        static_cast<int>(neuralState_.coherence * 100.0f),
        traumaFailures_);
    r.draw_text(bx + 28.0f, by + 185.0f, stat, 2.1f, 0.72f, 0.82f, 0.88f);

    r.draw_rect(ui_.modalPrimary.x, ui_.modalPrimary.y, ui_.modalPrimary.w, ui_.modalPrimary.h, 0.14f, 0.38f, 0.44f, 0.95f);
    r.draw_text(ui_.modalPrimary.x + 28.0f, ui_.modalPrimary.y + 14.0f, "MAIN LAGI", 2.3f, 0.98f, 0.98f, 1.0f);
    r.draw_rect(ui_.modalClose.x, ui_.modalClose.y, ui_.modalClose.w, ui_.modalClose.h, 0.22f, 0.14f, 0.16f, 0.95f);
    r.draw_text(ui_.modalClose.x + 22.0f, ui_.modalClose.y + 14.0f, "MENU", 2.3f, 0.98f, 0.95f, 0.95f);
}

void GameSession::render(RendererGLES3& renderer, const SkinnedMeshData& sintyaMesh) {
    RenderFrameParams p{};
    Vec3 shakeOff = (screenShake_ > 0.01f)
        ? Vec3{std::sin(timeSec_ * 55.0f) * 0.04f * screenShake_, std::cos(timeSec_ * 48.0f) * 0.04f * screenShake_, 0.0f}
        : Vec3{0, 0, 0};

    p.eyePos = eye_position() + shakeOff;
    p.eyeForward = eye_forward();
    p.flashlightOn = flashlightOn_;
    p.flashlightFlicker = flashlightFlicker_;
    p.powerOn = powerStable_;
    p.horrorPulse = horrorPulse_;
    p.timeSec = timeSec_;

    p.sintyaPos = sintyaPos_;
    p.sintyaYawRad = sintyaYaw_;
    p.sintyaState = sintyaMem_.currentState;
    p.sintyaAgitation = sintyaMem_.agitation;
    p.sintyaWalkSpeed = sintyaWalkSpeed_;

    renderer.render_3d(world_, sintyaMesh, p);

    renderer.begin_2d();
    switch (screen_) {
        case ScreenMode::MainMenu: draw_main_menu(renderer); break;
        case ScreenMode::Playing: draw_hud(renderer); break;
        case ScreenMode::RedQueenTerminal: draw_terminal_modal(renderer); break;
        case ScreenMode::CompoundBench: draw_compound_modal(renderer); break;
        case ScreenMode::DocumentViewer: draw_document_modal(renderer); break;
        case ScreenMode::PauseMenu:
        case ScreenMode::Settings: draw_pause_or_settings(renderer); break;
        case ScreenMode::EndingScreen: draw_ending_screen(renderer); break;
    }
    renderer.end_2d();
}

} // namespace rq
