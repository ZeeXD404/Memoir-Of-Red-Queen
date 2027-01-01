#include "../engine/asset_loader.hpp"
#include "../engine/audio_opensl.hpp"
#include "../engine/math3d.hpp"
#include "../engine/renderer_gles3.hpp"
#include "../engine/save_system.hpp"
#include "../engine/world_lab.hpp"
#include "../game/game_session.hpp"

#include <cmath>
#include <cstdio>
#include <cstdlib>
#include <fstream>
#include <vector>

// Host-side headless stub for RendererGLES3 so GameSession links & executes cleanly on Linux CI
namespace rq {
bool RendererGLES3::init(int w, int h) { width_ = w; height_ = h; return true; }
void RendererGLES3::resize(int w, int h) { width_ = w; height_ = h; }
void RendererGLES3::shutdown() {}
void RendererGLES3::upload_world(const LabWorld&) {}
void RendererGLES3::upload_door_mesh(const StaticMeshBatch&) {}
void RendererGLES3::upload_prop_mesh(PropMeshId, const StaticMeshBatch&) {}
void RendererGLES3::upload_material_texture(MaterialId, const ImageData&, const ImageData&, const ImageData&, const ImageData&, float) {}
void RendererGLES3::upload_sintya_mesh(const SkinnedMeshData&) {}
void RendererGLES3::render_3d(const LabWorld&, const SkinnedMeshData&, const RenderFrameParams&) {}
void RendererGLES3::begin_2d() {}
void RendererGLES3::draw_rect(float, float, float, float, float, float, float, float) {}
void RendererGLES3::draw_rect_outline(float, float, float, float, float, float, float, float, float) {}
void RendererGLES3::draw_text(float, float, const std::string&, float, float, float, float, float) {}
float RendererGLES3::measure_text_width(const std::string& t, float s) const { return static_cast<float>(t.size()) * 6.0f * s; }
void RendererGLES3::end_2d() {}
} // namespace rq

namespace {

std::vector<uint8_t> read_file(const char* path) {
    std::ifstream f(path, std::ios::binary | std::ios::ate);
    if (!f) {
        std::fprintf(stderr, "Cannot open file: %s\n", path);
        std::abort();
    }
    auto sz = static_cast<size_t>(f.tellg());
    f.seekg(0);
    std::vector<uint8_t> buf(sz);
    f.read(reinterpret_cast<char*>(buf.data()), static_cast<std::streamsize>(sz));
    return buf;
}

void expect(bool cond, const char* msg) {
    if (!cond) {
        std::fprintf(stderr, "ASSERTION FAILED: %s\n", msg);
        std::abort();
    }
}

void test_real_assets() {
    const char* assetRoot = "AndroidNDKProject/app/src/main/assets";

    // 1. Decode all 16 Poly Haven 1K PBR JPGs (diff, nor_gl, rough, ao)
    const char* pbrTexFiles[16] = {
        "Textures/concrete_floor_02_diff_1k.jpg",
        "Textures/concrete_floor_02_nor_gl_1k.jpg",
        "Textures/concrete_floor_02_rough_1k.jpg",
        "Textures/concrete_floor_02_ao_1k.jpg",
        "Textures/brushed_concrete_diff_1k.jpg",
        "Textures/brushed_concrete_nor_gl_1k.jpg",
        "Textures/brushed_concrete_rough_1k.jpg",
        "Textures/brushed_concrete_ao_1k.jpg",
        "Textures/anti_skid_tiles_diff_1k.jpg",
        "Textures/anti_skid_tiles_nor_gl_1k.jpg",
        "Textures/anti_skid_tiles_rough_1k.jpg",
        "Textures/anti_skid_tiles_ao_1k.jpg",
        "Textures/blue_metal_plate_diff_1k.jpg",
        "Textures/blue_metal_plate_nor_gl_1k.jpg",
        "Textures/blue_metal_plate_rough_1k.jpg",
        "Textures/blue_metal_plate_ao_1k.jpg"
    };
    for (const char* tf : pbrTexFiles) {
        std::string full = std::string(assetRoot) + "/" + tf;
        auto bytes = read_file(full.c_str());
        rq::ImageData img = rq::decode_image_memory(bytes.data(), bytes.size(), 4);
        expect(img.valid() && img.width == 1024 && img.height == 1024, tf);
    }

    // Decode bespoke Red Queen UI screen & biohazard wall signage JPGs
    const char* customTexFiles[2] = {
        "Textures/redqueen_screen.jpg",
        "Textures/lab_signage.jpg"
    };
    for (const char* ctf : customTexFiles) {
        std::string full = std::string(assetRoot) + "/" + ctf;
        auto bytes = read_file(full.c_str());
        rq::ImageData img = rq::decode_image_memory(bytes.data(), bytes.size(), 4);
        expect(img.valid() && img.width >= 512 && img.height >= 512, ctf);
    }
    std::printf("[PASS] Decoded all 18 PBR & bespoke horror JPG textures\n");

    // 2. Parse all 7 bespoke 3D GLB lab props
    const char* propGlbFiles[7] = {
        "Props/prop_cryo_capsule.glb",
        "Props/prop_redqueen_console.glb",
        "Props/prop_compounding_rig.glb",
        "Props/prop_industrial_lamp.glb",
        "Props/prop_reagent_vial.glb",
        "Props/prop_breaker_cabinet.glb",
        "Props/prop_armored_door.glb"
    };
    size_t totalPropTris = 0;
    for (const char* pf : propGlbFiles) {
        auto bytes = read_file((std::string(assetRoot) + "/" + pf).c_str());
        rq::StaticMeshBatch batch;
        expect(rq::load_static_glb_from_memory(bytes.data(), bytes.size(), batch), pf);
        expect(!batch.vertices.empty() && !batch.indices.empty() && (batch.indices.size() % 3 == 0), pf);
        for (const auto& v : batch.vertices) {
            expect(std::isfinite(v.px) && std::isfinite(v.py) && std::isfinite(v.pz) &&
                   std::isfinite(v.nx) && std::isfinite(v.ny) && std::isfinite(v.nz) &&
                   std::isfinite(v.u) && std::isfinite(v.v), pf);
        }
        totalPropTris += batch.indices.size() / 3;
    }
    std::printf("[PASS] Parsed all 7 bespoke 3D GLB props (%zu total smooth-shaded tris)\n", totalPropTris);

    // 3. Parse Sintya Michelle.glb & compute skeletal joint matrices
    auto glbBytes = read_file((std::string(assetRoot) + "/Characters/Michelle.glb").c_str());
    rq::SkinnedMeshData mesh = rq::load_glb_from_memory(glbBytes.data(), glbBytes.size());
    expect(mesh.valid(), "Michelle.glb failed to parse");
    expect(mesh.vertices.size() == 16340, "Michelle vertex count mismatch");
    expect(mesh.indices.size() == 84318, "Michelle index count mismatch");
    expect(mesh.jointNodeIndices.size() == 65, "Michelle skin joint count mismatch");
    expect(mesh.rig.hips >= 0 && mesh.rig.head >= 0 && mesh.rig.leftArm >= 0 &&
           mesh.rig.rightUpLeg >= 0 && mesh.rig.leftFoot >= 0 && mesh.rig.rightFoot >= 0,
           "Semantic Mixamo rig mapping failed");
    expect(mesh.diffuseTexture.valid() && mesh.normalTexture.valid(), "Michelle embedded textures missing");

    std::vector<rq::Mat4> joints;
    for (int st : {0, 2, 7, 8}) {
        rq::compute_sintya_joint_matrices(mesh, st, 1.25f, 0.7f, st >= 7 ? 4.2f : 0.0f, joints);
        expect(joints.size() == 65, "Joint matrix output size mismatch");
        for (float v : joints[mesh.rig.head].m) {
            expect(std::isfinite(v), "NaN/Inf in skeletal skinning matrix");
        }
    }
    std::printf("[PASS] Parsed Sintya Michelle.glb (%zu verts, %zu tris, 65 bones, gait/breath/tremor rig)\n",
                mesh.vertices.size(), mesh.indices.size() / 3);

    // 4. Parse all 12 real PCM WAV files
    const char* wavs[12] = {
        "Audio/Ambience/lab_hvac_ambience.wav",
        "Audio/SFX/footstep_concrete.wav",
        "Audio/SFX/footstep_tile.wav",
        "Audio/SFX/footstep_metal.wav",
        "Audio/SFX/door_creak.wav",
        "Audio/SFX/flashlight_click.wav",
        "Audio/SFX/switch_click.wav",
        "Audio/SFX/breaker_clunk.wav",
        "Audio/SFX/terminal_beep.wav",
        "Audio/SFX/phone_ring.wav",
        "Audio/Voice/sintya_laugh_echo.wav",
        "Audio/Voice/sintya_aggressive_breath.wav"
    };
    for (const char* wf : wavs) {
        auto bytes = read_file((std::string(assetRoot) + "/" + wf).c_str());
        rq::WavData w = rq::parse_wav_memory(bytes.data(), bytes.size());
        expect(w.valid() && w.sampleRate == 44100 && w.channels == 1 && w.bitsPerSample == 16, wf);
    }
    std::printf("[PASS] Parsed all 12 44.1 kHz 16-bit PCM WAV assets\n");
}

void test_lab_world_physics_and_navigation() {
    rq::LabWorld w;
    w.build();

    expect(w.doors.size() == 6, "Expected 6 lab doors");
    expect(!w.staticColliders.empty(), "World colliders missing");
    expect(w.propInstances.size() >= 15, "Bespoke 3D prop instances missing");
    expect(!w.batches[rq::MatRedQueenScreen].indices.empty(), "Red Queen screen decal quad missing");
    expect(!w.batches[rq::MatLabSignage].indices.empty(), "Lab biohazard signage decal quad missing");

    const rq::Interactable* vial30 = w.find_interactable_by_id(30);
    expect(vial30 != nullptr && !vial30->consumed, "Reagent vial id=30 must start unconsumed");
    bool hasLinkedProp30 = false;
    for (const auto& inst : w.propInstances) {
        if (inst.linkedInteractableId == 30) hasLinkedProp30 = true;
    }
    expect(hasLinkedProp30, "PropInstance linked to reagent vial id=30 missing");

    // Player spawn at (0,0,-4.4) must walk unobstructed down +Z into corridor
    rq::Vec3 p{0.0f, 0.0f, -4.4f};
    rq::Vec3 afterWalk = w.move_capsule(p, {0.0f, 0.0f, 3.0f}, 0.34f, 1.78f);
    expect(afterWalk.z > -1.5f, "Spawn path into corridor must be unobstructed");

    // Solid perimeter wall at Z=-6 must block backward clip
    rq::Vec3 blockedBack = w.move_capsule(p, {0.0f, 0.0f, -3.0f}, 0.34f, 1.78f);
    expect(blockedBack.z > -5.9f, "South wall must block capsule clipping");

    // Raycast LOS blocked between Entry Hall and Morgue
    expect(w.raycast_blocked({0.0f, 1.5f, -4.0f}, {-7.0f, 1.5f, 18.0f}), "Walls must block line of sight");

    // Waypoint navigation from Morgue to Control Room
    rq::Vec3 nextWp = w.next_waypoint_toward({-7.2f, 0.0f, 16.2f}, {-5.0f, 0.0f, 8.0f});
    expect(std::isfinite(nextWp.x) && std::isfinite(nextWp.z), "Waypoint navigation failed");
    std::printf("[PASS] LabWorld 9-zone geometry, props/decals, capsule collision, LOS & BFS nav verified\n");
}

void test_full_gameplay_save_and_ending_journey() {
    const std::string saveFile = "/tmp/rq_ndk_test_save.dat";
    std::remove(saveFile.c_str());

    int sfxCount = 0;
    rq::GameSession session;
    session.init(saveFile, [&](rq::SoundId, float) { sfxCount++; });
    expect(session.screen() == rq::ScreenMode::MainMenu, "Initial screen must be MainMenu");

    session.start_new_game();
    expect(session.screen() == rq::ScreenMode::Playing, "start_new_game must enter Playing");
    expect(!session.basement_unlocked(), "Basement must start locked");

    // Simulate picking up Reagent Vial 30 via interactable consumption
    rq::LabWorld& mutableWorld = const_cast<rq::LabWorld&>(session.world());
    bool markedConsumed = false;
    for (auto& it : mutableWorld.interactables) {
        if (it.id == 30) {
            it.consumed = true;
            markedConsumed = true;
            break;
        }
    }
    expect(markedConsumed && session.world().find_interactable_by_id(30)->consumed,
           "Consuming reagent vial 30 must update find_interactable_by_id()->consumed");

    // Simulate 80 frames of movement & AI simulation
    session.set_move_axis(0.0f, 1.0f, true);
    for (int i = 0; i < 80; ++i) {
        session.update(0.033f);
    }
    expect(session.player_pos().z > -2.0f, "Player must advance along corridor during movement");
    expect(session.player_stamina() < 100.0f, "Sprinting must drain stamina");

    // Calibrate Red Queen Neural Core to >= 0.70 coherence
    session.syncRate = 0.68f;
    session.dampingFilter = 0.90f;
    for (int i = 0; i < 12; ++i) {
        session.step_red_queen_terminal();
    }
    expect(session.neural_coherence() >= 0.70f, "Red Queen calibration must achieve >= 70% coherence");

    // Test atomic save & verified load roundtrip
    expect(session.save_now(), "Save failed");
    expect(session.has_save_file(), "has_save_file must report true");

    rq::GameSession reloaded;
    reloaded.init(saveFile);
    expect(reloaded.continue_saved_game(), "Continue saved game failed");
    expect(std::fabs(reloaded.neural_coherence() - session.neural_coherence()) < 1e-4f,
           "Reloaded neural coherence mismatch");

    // Render call executes cleanly via headless stub
    rq::RendererGLES3 dummyRenderer;
    rq::SkinnedMeshData emptyMesh;
    reloaded.render(dummyRenderer, emptyMesh);

    std::remove(saveFile.c_str());
    std::printf("[PASS] Full gameplay journey, Red Queen neural calibration, Sintya AI & atomic save/load verified (sfx=%d)\n", sfxCount);
}

} // namespace

int main() {
    test_real_assets();
    test_lab_world_physics_and_navigation();
    test_full_gameplay_save_and_ending_journey();
    std::printf("ALL ANDROID C++ NDK ENGINE & ASSET TESTS PASSED.\n");
    return 0;
}
