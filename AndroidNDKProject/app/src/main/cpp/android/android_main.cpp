#include <EGL/egl.h>
#include <GLES3/gl3.h>
#include <android/asset_manager.h>
#include <android/log.h>
#include <android_native_app_glue.h>

#include "../engine/asset_loader.hpp"
#include "../engine/audio_opensl.hpp"
#include "../engine/renderer_gles3.hpp"
#include "../game/game_session.hpp"

#include <algorithm>
#include <chrono>
#include <cmath>
#include <cstdint>
#include <cstring>
#include <string>
#include <vector>

#define LOGI(...) __android_log_print(ANDROID_LOG_INFO, "MemoirRedQueen", __VA_ARGS__)
#define LOGE(...) __android_log_print(ANDROID_LOG_ERROR, "MemoirRedQueen", __VA_ARGS__)

namespace {

std::vector<uint8_t> read_android_asset(AAssetManager* mgr, const char* path) {
    std::vector<uint8_t> buf;
    if (!mgr || !path) return buf;
    AAsset* asset = AAssetManager_open(mgr, path, AASSET_MODE_BUFFER);
    if (!asset) {
        LOGE("Missing Android asset: %s", path);
        return buf;
    }
    off_t len = AAsset_getLength(asset);
    if (len > 0) {
        buf.resize(static_cast<size_t>(len));
        AAsset_read(asset, buf.data(), static_cast<size_t>(len));
    }
    AAsset_close(asset);
    return buf;
}

struct AppEngine {
    android_app* app = nullptr;
    EGLDisplay display = EGL_NO_DISPLAY;
    EGLSurface surface = EGL_NO_SURFACE;
    EGLContext context = EGL_NO_CONTEXT;
    bool hasFocus = false;
    bool assetsLoaded = false;

    rq::RendererGLES3 renderer;
    rq::AudioEngineOpenSL audio;
    rq::SkinnedMeshData sintyaMesh;
    rq::GameSession session;

    // Multi-touch state
    int32_t movePointerId = -1;
    int32_t lookPointerId = -1;
    float lastLookX = 0.0f;
    float lastLookY = 0.0f;
    float tapDownX = 0.0f;
    float tapDownY = 0.0f;
    float tapTravel = 0.0f;
    int32_t tapPointerId = -1;

    void load_assets_once() {
        if (assetsLoaded || !app || !app->activity) return;
        AAssetManager* mgr = app->activity->assetManager;

        // Decode full PBR materials (Diffuse, Normal, Roughness, AO, Metallic)
        auto load_mat = [&](rq::MaterialId mat,
                            const char* diffPath,
                            const char* normPath,
                            const char* roughPath,
                            const char* aoPath,
                            float metallic) {
            auto dBytes = read_android_asset(mgr, diffPath);
            auto nBytes = read_android_asset(mgr, normPath);
            auto rBytes = read_android_asset(mgr, roughPath);
            auto aBytes = read_android_asset(mgr, aoPath);
            rq::ImageData dImg = rq::decode_image_memory(dBytes.data(), dBytes.size(), 4);
            rq::ImageData nImg = rq::decode_image_memory(nBytes.data(), nBytes.size(), 4);
            rq::ImageData rImg = rq::decode_image_memory(rBytes.data(), rBytes.size(), 4);
            rq::ImageData aImg = rq::decode_image_memory(aBytes.data(), aBytes.size(), 4);
            renderer.upload_material_texture(mat, dImg, nImg, rImg, aImg, metallic);
        };

        load_mat(rq::MatConcreteFloor,
                 "Textures/concrete_floor_02_diff_1k.jpg",
                 "Textures/concrete_floor_02_nor_gl_1k.jpg",
                 "Textures/concrete_floor_02_rough_1k.jpg",
                 "Textures/concrete_floor_02_ao_1k.jpg",
                 0.04f);
        load_mat(rq::MatBrushedConcrete,
                 "Textures/brushed_concrete_diff_1k.jpg",
                 "Textures/brushed_concrete_nor_gl_1k.jpg",
                 "Textures/brushed_concrete_rough_1k.jpg",
                 "Textures/brushed_concrete_ao_1k.jpg",
                 0.04f);
        load_mat(rq::MatAntiSkidTiles,
                 "Textures/anti_skid_tiles_diff_1k.jpg",
                 "Textures/anti_skid_tiles_nor_gl_1k.jpg",
                 "Textures/anti_skid_tiles_rough_1k.jpg",
                 "Textures/anti_skid_tiles_ao_1k.jpg",
                 0.06f);
        load_mat(rq::MatBlueMetalPlate,
                 "Textures/blue_metal_plate_diff_1k.jpg",
                 "Textures/blue_metal_plate_nor_gl_1k.jpg",
                 "Textures/blue_metal_plate_rough_1k.jpg",
                 "Textures/blue_metal_plate_ao_1k.jpg",
                 0.62f);

        // Load bespoke Red Queen monitor UI & laboratory biohazard wall signage
        {
            auto scrBytes = read_android_asset(mgr, "Textures/redqueen_screen.jpg");
            rq::ImageData scrImg = rq::decode_image_memory(scrBytes.data(), scrBytes.size(), 4);
            renderer.upload_material_texture(rq::MatRedQueenScreen, scrImg, {}, {}, {}, 0.05f);

            auto signBytes = read_android_asset(mgr, "Textures/lab_signage.jpg");
            rq::ImageData signImg = rq::decode_image_memory(signBytes.data(), signBytes.size(), 4);
            renderer.upload_material_texture(rq::MatLabSignage, signImg, {}, {}, {}, 0.25f);
        }

        // Load bespoke 3D GLB armored door & 6 lab props
        {
            auto doorBytes = read_android_asset(mgr, "Props/prop_armored_door.glb");
            rq::StaticMeshBatch doorBatch;
            if (rq::load_static_glb_from_memory(doorBytes.data(), doorBytes.size(), doorBatch)) {
                renderer.upload_door_mesh(doorBatch);
                LOGI("Loaded prop_armored_door.glb: %zu verts, %zu indices",
                     doorBatch.vertices.size(), doorBatch.indices.size());
            }

            struct PropEntry { rq::PropMeshId id; const char* path; };
            const PropEntry propList[] = {
                {rq::PropCryoCapsule, "Props/prop_cryo_capsule.glb"},
                {rq::PropRedQueenConsole, "Props/prop_redqueen_console.glb"},
                {rq::PropCompoundingRig, "Props/prop_compounding_rig.glb"},
                {rq::PropIndustrialLamp, "Props/prop_industrial_lamp.glb"},
                {rq::PropReagentVial, "Props/prop_reagent_vial.glb"},
                {rq::PropBreakerCabinet, "Props/prop_breaker_cabinet.glb"},
            };
            for (const auto& pe : propList) {
                auto pBytes = read_android_asset(mgr, pe.path);
                rq::StaticMeshBatch pBatch;
                if (rq::load_static_glb_from_memory(pBytes.data(), pBytes.size(), pBatch)) {
                    renderer.upload_prop_mesh(pe.id, pBatch);
                }
            }
        }

        // Load rigged Sintya (Michelle.glb)
        auto glbBytes = read_android_asset(mgr, "Characters/Michelle.glb");
        sintyaMesh = rq::load_glb_from_memory(glbBytes.data(), glbBytes.size());
        if (sintyaMesh.valid()) {
            renderer.upload_sintya_mesh(sintyaMesh);
            LOGI("Loaded Sintya Michelle.glb: %zu verts, %zu indices, %zu joints",
                 sintyaMesh.vertices.size(), sintyaMesh.indices.size(), sintyaMesh.jointNodeIndices.size());
        }

        // Load 12 synthesized PCM WAVs into OpenSL ES
        audio.init();
        auto load_wav = [&](rq::SoundId id, const char* p) {
            auto bytes = read_android_asset(mgr, p);
            rq::WavData w = rq::parse_wav_memory(bytes.data(), bytes.size());
            if (w.valid()) audio.load_clip(id, std::move(w));
        };
        load_wav(rq::SoundId::AmbienceHvac, "Audio/Ambience/lab_hvac_ambience.wav");
        load_wav(rq::SoundId::FootstepConcrete, "Audio/SFX/footstep_concrete.wav");
        load_wav(rq::SoundId::FootstepTile, "Audio/SFX/footstep_tile.wav");
        load_wav(rq::SoundId::FootstepMetal, "Audio/SFX/footstep_metal.wav");
        load_wav(rq::SoundId::DoorCreak, "Audio/SFX/door_creak.wav");
        load_wav(rq::SoundId::FlashlightClick, "Audio/SFX/flashlight_click.wav");
        load_wav(rq::SoundId::SwitchClick, "Audio/SFX/switch_click.wav");
        load_wav(rq::SoundId::BreakerClunk, "Audio/SFX/breaker_clunk.wav");
        load_wav(rq::SoundId::TerminalBeep, "Audio/SFX/terminal_beep.wav");
        load_wav(rq::SoundId::PhoneRing, "Audio/SFX/phone_ring.wav");
        load_wav(rq::SoundId::SintyaLaugh, "Audio/Voice/sintya_laugh_echo.wav");
        load_wav(rq::SoundId::SintyaBreath, "Audio/Voice/sintya_aggressive_breath.wav");
        audio.start_ambience(0.32f);

        std::string savePath = app->activity->internalDataPath
            ? std::string(app->activity->internalDataPath) + "/redqueen_save.dat"
            : "";

        session.init(savePath, [this](rq::SoundId id, float vol) {
            audio.play_sfx(id, vol);
        });
        renderer.upload_world(session.world());
        assetsLoaded = true;
    }

    bool init_display() {
        if (!app || !app->window) return false;
        display = eglGetDisplay(EGL_DEFAULT_DISPLAY);
        eglInitialize(display, nullptr, nullptr);

        const EGLint attribs[] = {
            EGL_RENDERABLE_TYPE, EGL_OPENGL_ES3_BIT,
            EGL_SURFACE_TYPE, EGL_WINDOW_BIT,
            EGL_RED_SIZE, 8,
            EGL_GREEN_SIZE, 8,
            EGL_BLUE_SIZE, 8,
            EGL_ALPHA_SIZE, 8,
            EGL_DEPTH_SIZE, 24,
            EGL_NONE
        };
        EGLConfig config{};
        EGLint numConfigs = 0;
        eglChooseConfig(display, attribs, &config, 1, &numConfigs);
        if (numConfigs <= 0) {
            LOGE("No matching EGL GLES3 config found");
            return false;
        }

        const EGLint ctxAttribs[] = {EGL_CONTEXT_CLIENT_VERSION, 3, EGL_NONE};
        surface = eglCreateWindowSurface(display, config, app->window, nullptr);
        context = eglCreateContext(display, config, EGL_NO_CONTEXT, ctxAttribs);
        if (!eglMakeCurrent(display, surface, surface, context)) {
            LOGE("eglMakeCurrent failed");
            return false;
        }

        EGLint w = 1280, h = 720;
        eglQuerySurface(display, surface, EGL_WIDTH, &w);
        eglQuerySurface(display, surface, EGL_HEIGHT, &h);
        renderer.init(w, h);
        session.resize(w, h);

        if (assetsLoaded) {
            // Re-upload meshes after EGL context recreation if returning from background
            assetsLoaded = false;
        }
        load_assets_once();
        session.resize(w, h);
        return true;
    }

    void term_display() {
        if (display != EGL_NO_DISPLAY) {
            renderer.shutdown();
            eglMakeCurrent(display, EGL_NO_SURFACE, EGL_NO_SURFACE, EGL_NO_CONTEXT);
            if (context != EGL_NO_CONTEXT) eglDestroyContext(display, context);
            if (surface != EGL_NO_SURFACE) eglDestroySurface(display, surface);
            eglTerminate(display);
        }
        display = EGL_NO_DISPLAY;
        context = EGL_NO_CONTEXT;
        surface = EGL_NO_SURFACE;
    }

    void update_joystick_from_point(float x, float y) {
        const auto& ui = session.layout();
        float dx = x - ui.joyCenter.x;
        float dy = ui.joyCenter.y - y; // screen Y is top-down
        float dist = std::sqrt(dx * dx + dy * dy);
        float nx = (dist > 1e-4f) ? dx / std::max(dist, ui.joyRadius) : 0.0f;
        float ny = (dist > 1e-4f) ? dy / std::max(dist, ui.joyRadius) : 0.0f;
        bool sprint = dist > ui.joyRadius * 0.78f;
        session.set_move_axis(nx, ny, sprint);
    }

    int32_t handle_input(AInputEvent* event) {
        if (AInputEvent_getType(event) != AINPUT_EVENT_TYPE_MOTION) return 0;

        int32_t action = AMotionEvent_getAction(event);
        int32_t actionMasked = action & AMOTION_EVENT_ACTION_MASK;
        int32_t ptrIndex = (action & AMOTION_EVENT_ACTION_POINTER_INDEX_MASK) >> AMOTION_EVENT_ACTION_POINTER_INDEX_SHIFT;

        if (actionMasked == AMOTION_EVENT_ACTION_DOWN || actionMasked == AMOTION_EVENT_ACTION_POINTER_DOWN) {
            int32_t pid = AMotionEvent_getPointerId(event, ptrIndex);
            float px = AMotionEvent_getX(event, ptrIndex);
            float py = AMotionEvent_getY(event, ptrIndex);

            if (tapPointerId == -1) {
                tapPointerId = pid;
                tapDownX = px;
                tapDownY = py;
                tapTravel = 0.0f;
            }

            if (session.screen() == rq::ScreenMode::Playing) {
                const auto& ui = session.layout();
                float distJoy = std::hypot(px - ui.joyCenter.x, py - ui.joyCenter.y);
                bool hitsButton = ui.btnInteract.contains(px, py) ||
                                  ui.btnFlashlight.contains(px, py) ||
                                  ui.btnCrouch.contains(px, py) ||
                                  ui.btnPause.contains(px, py);
                if (movePointerId == -1 && (distJoy <= ui.joyRadius * 1.65f || (px < renderer.width() * 0.42f && !hitsButton))) {
                    movePointerId = pid;
                    update_joystick_from_point(px, py);
                } else if (lookPointerId == -1 && !hitsButton) {
                    lookPointerId = pid;
                    lastLookX = px;
                    lastLookY = py;
                }
            }
            return 1;
        }

        if (actionMasked == AMOTION_EVENT_ACTION_MOVE) {
            size_t count = AMotionEvent_getPointerCount(event);
            for (size_t i = 0; i < count; ++i) {
                int32_t pid = AMotionEvent_getPointerId(event, i);
                float px = AMotionEvent_getX(event, i);
                float py = AMotionEvent_getY(event, i);

                if (pid == tapPointerId) {
                    tapTravel = std::max(tapTravel, std::hypot(px - tapDownX, py - tapDownY));
                }
                if (pid == movePointerId) {
                    update_joystick_from_point(px, py);
                } else if (pid == lookPointerId) {
                    session.add_look_delta(px - lastLookX, py - lastLookY);
                    lastLookX = px;
                    lastLookY = py;
                }
            }
            return 1;
        }

        if (actionMasked == AMOTION_EVENT_ACTION_UP ||
            actionMasked == AMOTION_EVENT_ACTION_POINTER_UP ||
            actionMasked == AMOTION_EVENT_ACTION_CANCEL) {
            int32_t pid = AMotionEvent_getPointerId(event, ptrIndex);
            float px = AMotionEvent_getX(event, ptrIndex);
            float py = AMotionEvent_getY(event, ptrIndex);

            if (pid == tapPointerId) {
                if (actionMasked != AMOTION_EVENT_ACTION_CANCEL && tapTravel < 28.0f) {
                    session.on_tap(px, py);
                    audio.set_master_volume(session.masterVolume);
                }
                tapPointerId = -1;
            } else if (actionMasked != AMOTION_EVENT_ACTION_CANCEL) {
                // Allow second-finger taps on HUD buttons while walking with left thumb
                const auto& ui = session.layout();
                if (ui.btnInteract.contains(px, py) || ui.btnFlashlight.contains(px, py) ||
                    ui.btnCrouch.contains(px, py) || ui.btnPause.contains(px, py)) {
                    session.on_tap(px, py);
                }
            }

            if (pid == movePointerId) {
                movePointerId = -1;
                session.set_move_axis(0.0f, 0.0f, false);
            }
            if (pid == lookPointerId) {
                lookPointerId = -1;
            }
            return 1;
        }
        return 0;
    }
};

void on_app_cmd(android_app* app, int32_t cmd) {
    auto* eng = static_cast<AppEngine*>(app->userData);
    switch (cmd) {
        case APP_CMD_INIT_WINDOW:
            if (app->window) eng->init_display();
            break;
        case APP_CMD_TERM_WINDOW:
            eng->term_display();
            break;
        case APP_CMD_GAINED_FOCUS:
            eng->hasFocus = true;
            break;
        case APP_CMD_LOST_FOCUS:
            eng->hasFocus = false;
            eng->session.set_move_axis(0.0f, 0.0f, false);
            break;
        case APP_CMD_SAVE_STATE:
            if (eng->session.screen() == rq::ScreenMode::Playing) {
                eng->session.save_now();
            }
            break;
        default:
            break;
    }
}

int32_t on_input_event(android_app* app, AInputEvent* event) {
    auto* eng = static_cast<AppEngine*>(app->userData);
    return eng->handle_input(event);
}

} // namespace

void android_main(struct android_app* state) {
    AppEngine engine;
    engine.app = state;
    state->userData = &engine;
    state->onAppCmd = on_app_cmd;
    state->onInputEvent = on_input_event;

    auto lastTime = std::chrono::steady_clock::now();

    while (true) {
        int events = 0;
        android_poll_source* source = nullptr;
        int timeoutMs = (engine.display != EGL_NO_DISPLAY && engine.hasFocus) ? 0 : -1;

        while (ALooper_pollOnce(timeoutMs, nullptr, &events, reinterpret_cast<void**>(&source)) >= 0) {
            if (source) source->process(state, source);
            if (state->destroyRequested) {
                engine.audio.shutdown();
                engine.term_display();
                return;
            }
            source = nullptr;
            timeoutMs = 0;
        }

        if (engine.display != EGL_NO_DISPLAY && engine.surface != EGL_NO_SURFACE && engine.assetsLoaded) {
            auto now = std::chrono::steady_clock::now();
            float dt = std::chrono::duration<float>(now - lastTime).count();
            lastTime = now;

            engine.session.update(dt);
            engine.session.render(engine.renderer, engine.sintyaMesh);
            eglSwapBuffers(engine.display, engine.surface);
        }
    }
}
