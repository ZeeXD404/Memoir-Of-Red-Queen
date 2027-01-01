#pragma once

#include "asset_loader.hpp"
#include "math3d.hpp"
#include "world_lab.hpp"
#include <array>
#include <cstdint>
#include <string>
#include <vector>

namespace rq {

struct RenderFrameParams {
    Vec3 eyePos;
    Vec3 eyeForward;
    Vec3 eyeUp{0.0f, 1.0f, 0.0f};
    float fovDeg = 68.0f;
    bool flashlightOn = true;
    float flashlightFlicker = 1.0f;
    bool powerOn = true;
    float horrorPulse = 0.0f; // 0..1 blood/agitation pulse
    float timeSec = 0.0f;

    // Sintya transform & state
    Vec3 sintyaPos;
    float sintyaYawRad = 0.0f;
    int32_t sintyaState = 0;
    float sintyaAgitation = 0.18f;
    float sintyaWalkSpeed = 0.0f;
};

class RendererGLES3 {
public:
    bool init(int width, int height);
    void resize(int width, int height);
    void shutdown();

    void upload_world(const LabWorld& world);
    void upload_door_mesh(const StaticMeshBatch& doorBatch);
    void upload_prop_mesh(PropMeshId id, const StaticMeshBatch& batch);
    void upload_material_texture(
        MaterialId mat,
        const ImageData& diff,
        const ImageData& norm,
        const ImageData& rough = {},
        const ImageData& ao = {},
        float metallic = 0.05f);
    void upload_sintya_mesh(const SkinnedMeshData& mesh);

    void render_3d(const LabWorld& world, const SkinnedMeshData& sintyaMesh, const RenderFrameParams& params);

    // 2D HUD batch API
    void begin_2d();
    void draw_rect(float x, float y, float w, float h, float r, float g, float b, float a);
    void draw_rect_outline(float x, float y, float w, float h, float thickness, float r, float g, float b, float a);
    void draw_text(float x, float y, const std::string& text, float scale, float r, float g, float b, float a = 1.0f);
    float measure_text_width(const std::string& text, float scale) const;
    void end_2d();

    int width() const { return width_; }
    int height() const { return height_; }

private:
    struct GpuMesh {
        uint32_t vao = 0;
        uint32_t vbo = 0;
        uint32_t ibo = 0;
        uint32_t indexCount = 0;
    };

    struct GpuMaterial {
        uint32_t diffTex = 0;
        uint32_t normTex = 0;
        uint32_t ormTex = 0; // R=AO, G=Roughness, B=Metallic
        bool hasNorm = false;
    };

    int width_ = 1280;
    int height_ = 720;

    uint32_t worldProg_ = 0;
    uint32_t skinProg_ = 0;
    uint32_t shadowProg_ = 0;
    uint32_t skinShadowProg_ = 0;
    uint32_t hudProg_ = 0;

    uint32_t shadowFbo_ = 0;
    uint32_t shadowDepthTex_ = 0;
    static constexpr int kShadowSize = 1024;

    GpuMesh worldMeshes_[MatCount]{};
    GpuMesh doorMesh_{};
    GpuMesh propMeshes_[PropCount]{};
    GpuMaterial materials_[MatCount]{};

    GpuMesh sintyaGpuMesh_{};
    uint32_t sintyaDiffTex_ = 0;
    uint32_t sintyaNormTex_ = 0;
    uint32_t sintyaOrmTex_ = 0;
    bool sintyaHasNorm_ = false;

    uint32_t whiteTex_ = 0;
    uint32_t flatNormTex_ = 0;
    uint32_t defaultOrmTex_ = 0;
    uint32_t fontTex_ = 0;

    uint32_t hudVao_ = 0;
    uint32_t hudVbo_ = 0;

    struct Vertex2D {
        float x, y, u, v, r, g, b, a;
    };
    std::vector<Vertex2D> hudSolidVerts_;
    std::vector<Vertex2D> hudFontVerts_;

    void create_fallback_textures();
    void create_shadow_fbo();
    void create_font_atlas();
    static uint32_t upload_rgba_tex(const uint8_t* rgba, int w, int h, bool repeat = true);
    static void upload_static_gpu_mesh(GpuMesh& gm, const StaticMeshBatch& batch);
};

} // namespace rq
