#pragma once

#include "../core/redqueen_abi.h"
#include "../engine/audio_opensl.hpp"
#include "../engine/math3d.hpp"
#include "../engine/save_system.hpp"
#include "../engine/world_lab.hpp"
#include <functional>
#include <string>
#include <vector>

namespace rq {

class RendererGLES3;

enum class ScreenMode : int32_t {
    MainMenu = 0,
    Playing = 1,
    PauseMenu = 2,
    Settings = 3,
    RedQueenTerminal = 4,
    CompoundBench = 5,
    DocumentViewer = 6,
    EndingScreen = 7
};

struct TouchButtonRect {
    float x = 0, y = 0, w = 0, h = 0;
    bool contains(float px, float py) const {
        return px >= x && px <= x + w && py >= y && py <= y + h;
    }
};

struct GameUiLayout {
    int width = 1280;
    int height = 720;

    // Gameplay touch zones
    Vec2 joyCenter{150.0f, 560.0f};
    float joyRadius = 96.0f;
    TouchButtonRect btnInteract;
    TouchButtonRect btnFlashlight;
    TouchButtonRect btnCrouch;
    TouchButtonRect btnPause;

    // Menu buttons
    TouchButtonRect menuStart;
    TouchButtonRect menuContinue;
    TouchButtonRect menuSettings;

    // Modal action rects (computed consistently for render & hit-test)
    TouchButtonRect modalClose;
    TouchButtonRect modalPrimary;
    TouchButtonRect slider1Minus, slider1Plus;
    TouchButtonRect slider2Minus, slider2Plus;
    TouchButtonRect slider3Minus, slider3Plus;

    void recompute(int w, int h);
};

class GameSession {
public:
    using SfxCallback = std::function<void(SoundId, float)>;

    void init(const std::string& savePath, SfxCallback sfxCb = nullptr);
    void start_new_game();
    bool continue_saved_game();
    bool has_save_file() const;
    bool save_now();

    void update(float dt);
    void render(RendererGLES3& renderer, const SkinnedMeshData& sintyaMesh);

    // Input actions from Android NativeActivity or tests
    void set_move_axis(float x, float y, bool sprint);
    void add_look_delta(float dxPixels, float dyPixels);
    void on_tap(float px, float py);
    void trigger_interact();
    void toggle_flashlight();
    void toggle_crouch();

    const GameUiLayout& layout() const { return ui_; }
    void resize(int w, int h) { ui_.recompute(w, h); }

    // Inspection getters (used by HUD & deterministic tests)
    ScreenMode screen() const { return screen_; }
    Vec3 player_pos() const { return playerPos_; }
    float player_health() const { return health_; }
    float player_stamina() const { return stamina_; }
    float sintya_stability() const { return sintyaMem_.stability; }
    int32_t sintya_state() const { return sintyaMem_.currentState; }
    float neural_coherence() const { return neuralState_.coherence; }
    bool basement_unlocked() const { return !world_.doors[4].isLocked; }
    int32_t ending_code() const { return endingCode_; }
    bool power_stable() const { return powerStable_; }
    const LabWorld& world() const { return world_; }

    // Exposed modal actions for deterministic verification
    void step_red_queen_terminal();
    void step_compound_bench();

    // Controls config
    float touchSensitivity = 1.0f;
    float masterVolume = 0.85f;
    float syncRate = 0.68f;
    float dampingFilter = 0.88f;
    int32_t doseSedative = 2;
    int32_t doseCryo = 1;
    int32_t doseCatalyst = 1;

private:
    LabWorld world_;
    GameUiLayout ui_;
    SfxCallback sfx_;
    std::string savePath_;

    ScreenMode screen_ = ScreenMode::MainMenu;
    ScreenMode prevSettingsReturn_ = ScreenMode::MainMenu;
    float timeSec_ = 0.0f;

    // Player Jee Miko state
    Vec3 playerPos_{0.0f, 0.0f, -4.4f};
    float yawRad_ = 0.0f;
    float pitchRad_ = 0.0f;
    float eyeHeight_ = 1.64f;
    float health_ = 100.0f;
    float stamina_ = 100.0f;
    bool staminaExhausted_ = false;
    bool crouched_ = false;
    bool flashlightOn_ = true;
    Vec2 moveAxis_{0.0f, 0.0f};
    bool sprintRequested_ = false;
    float footstepTimer_ = 0.0f;
    float lastNoiseDb_ = 0.0f;

    // Lab progression & inventory
    int32_t sedativeInv_ = 0;
    int32_t cryoInv_ = 0;
    int32_t catalystInv_ = 0;
    bool stabilizerReady_ = false;
    bool hasKeycard_ = false;
    int32_t docsMask_ = 0;
    int32_t currentDocId_ = 0;
    bool powerStable_ = true;
    int32_t traumaFailures_ = 0;
    int32_t endingCode_ = 1;
    float prologueTimer_ = 0.0f;
    bool prologuePhonePlayed_ = false;

    // Native C++20 Simulation State
    RQNeuralState neuralState_{};
    RQNeuralStepResult lastNeuralRes_{};
    RQCompoundResult lastCompoundRes_{};
    RQSintyaMemory sintyaMem_{};
    Vec3 sintyaPos_{-7.0f, 0.0f, 18.2f};
    float sintyaYaw_ = 0.0f;
    float sintyaWalkSpeed_ = 0.0f;
    float horrorPulse_ = 0.0f;
    float screenShake_ = 0.0f;
    float flashlightFlicker_ = 1.0f;

    std::vector<RQDirectorRule> directorRules_;
    RQDirectorContext directorCtx_{};

    std::string subtitle_;
    float subtitleTimer_ = 0.0f;
    std::string modalStatusMsg_;

    void emit_sfx(SoundId id, float vol);
    void set_subtitle(const std::string& text, float durationSec = 5.0f);
    Vec3 eye_position() const;
    Vec3 eye_forward() const;
    std::string current_objective_text() const;
    void check_basement_unlock();
    void update_sintya(float dt);
    void update_director(float dt);
    void draw_main_menu(RendererGLES3& r);
    void draw_hud(RendererGLES3& r);
    void draw_terminal_modal(RendererGLES3& r);
    void draw_compound_modal(RendererGLES3& r);
    void draw_document_modal(RendererGLES3& r);
    void draw_pause_or_settings(RendererGLES3& r);
    void draw_ending_screen(RendererGLES3& r);
};

} // namespace rq
