#include "renderer_gles3.hpp"
#include "bitmap_font.hpp"

#include <GLES3/gl3.h>
#include <algorithm>
#include <cmath>
#include <cstring>

#ifdef __ANDROID__
#include <android/log.h>
#define RQLOG(...) __android_log_print(ANDROID_LOG_INFO, "RedQueenGL", __VA_ARGS__)
#else
#include <cstdio>
#define RQLOG(...) do { std::printf(__VA_ARGS__); std::printf("\n"); } while(0)
#endif

namespace rq {

namespace {

constexpr const char* kWorldVS = R"(#version 300 es
precision highp float;
layout(location = 0) in vec3 aPos;
layout(location = 1) in vec3 aNorm;
layout(location = 2) in vec2 aUV;

uniform mat4 uMVP;
uniform mat4 uModel;

out vec3 vWorldPos;
out vec3 vWorldNorm;
out vec2 vUV;

void main() {
    vec4 wp = uModel * vec4(aPos, 1.0);
    vWorldPos = wp.xyz;
    vWorldNorm = normalize(mat3(uModel) * aNorm);
    vUV = aUV;
    gl_Position = uMVP * vec4(aPos, 1.0);
}
)";

constexpr const char* kWorldFS = R"(#version 300 es
precision highp float;

in vec3 vWorldPos;
in vec3 vWorldNorm;
in vec2 vUV;

uniform vec3 uEyePos;
uniform vec3 uEyeDir;
uniform float uFlashOn;
uniform float uFlashFlicker;
uniform float uPowerOn;
uniform float uEmissive;
uniform float uHorrorPulse;
uniform vec3 uBaseTint;

uniform vec3 uLightPos[8];
uniform vec3 uLightCol[8];
uniform float uLightRad[8];

uniform sampler2D uDiffTex;
uniform sampler2D uNormTex;
uniform float uHasNorm;

out vec4 fragColor;

vec3 perturb_normal(vec3 N, vec3 p, vec2 uv) {
    if (uHasNorm < 0.5) return N;
    vec3 mapN = texture(uNormTex, uv).xyz * 2.0 - 1.0;
    vec3 dp1 = dFdx(p);
    vec3 dp2 = dFdy(p);
    vec2 duv1 = dFdx(uv);
    vec2 duv2 = dFdy(uv);
    vec3 dp2perp = cross(dp2, N);
    vec3 dp1perp = cross(N, dp1);
    vec3 T = dp2perp * duv1.x + dp1perp * duv2.x;
    vec3 B = dp2perp * duv1.y + dp1perp * duv2.y;
    float invmax = inversesqrt(max(dot(T, T), dot(B, B)) + 1e-6);
    mat3 TBN = mat3(T * invmax, B * invmax, N);
    return normalize(TBN * mapN);
}

void main() {
    vec4 tex = texture(uDiffTex, vUV);
    vec3 albedo = tex.rgb * uBaseTint;
    vec3 N = perturb_normal(normalize(vWorldNorm), vWorldPos, vUV);
    vec3 V = normalize(uEyePos - vWorldPos);

    // Cold lab dark ambient floor + horror power outage shift
    vec3 lighting = vec3(0.035, 0.045, 0.058) * (0.45 + 0.55 * uPowerOn);

    // Zone point lights
    for (int i = 0; i < 8; ++i) {
        vec3 toL = uLightPos[i] - vWorldPos;
        float dist = length(toL);
        float r = max(uLightRad[i], 0.1);
        if (dist < r) {
            vec3 L = toL / max(dist, 0.001);
            float att = clamp(1.0 - dist / r, 0.0, 1.0);
            att *= att;
            float diff = max(dot(N, L), 0.0);
            vec3 H = normalize(L + V);
            float spec = pow(max(dot(N, H), 0.0), 28.0) * 0.28;
            lighting += uLightCol[i] * (diff + spec) * att;
        }
    }

    // Jee Miko Flashlight spotlight cone
    if (uFlashOn > 0.5) {
        vec3 toCam = uEyePos - vWorldPos;
        float dCam = length(toCam);
        vec3 Lcam = toCam / max(dCam, 0.001);
        float spotCos = dot(-Lcam, normalize(uEyeDir));
        float cone = smoothstep(0.86, 0.96, spotCos);
        float att = clamp(1.0 - dCam / 19.0, 0.0, 1.0);
        att = att * att * uFlashFlicker;
        float diff = max(dot(N, Lcam), 0.0);
        vec3 H = normalize(Lcam + V);
        float spec = pow(max(dot(N, H), 0.0), 36.0) * 0.42;
        lighting += vec3(0.95, 0.92, 0.86) * (diff * 1.45 + spec) * cone * att;
    }

    vec3 color = albedo * lighting + uBaseTint * uEmissive;

    // Exponential distance horror fog
    float distEye = length(uEyePos - vWorldPos);
    float fog = 1.0 - exp(-distEye * 0.068);
    vec3 fogColor = mix(vec3(0.015, 0.022, 0.032), vec3(0.09, 0.01, 0.02), uHorrorPulse * 0.65);
    color = mix(color, fogColor, clamp(fog, 0.0, 0.92));

    // Tone mapping & gamma lift for crisp mobile visibility
    color = color / (color + vec3(0.75));
    color = pow(clamp(color, 0.0, 1.0), vec3(1.0 / 2.15));
    fragColor = vec4(color, 1.0);
}
)";

constexpr const char* kSkinVS = R"(#version 300 es
precision highp float;
layout(location = 0) in vec3 aPos;
layout(location = 1) in vec3 aNorm;
layout(location = 2) in vec2 aUV;
layout(location = 3) in uvec4 aJoints;
layout(location = 4) in vec4 aWeights;

uniform mat4 uMVP;
uniform mat4 uModel;
uniform mat4 uJoints[65];

out vec3 vWorldPos;
out vec3 vWorldNorm;
out vec2 vUV;

void main() {
    mat4 skinMat =
        aWeights.x * uJoints[min(aJoints.x, 64u)] +
        aWeights.y * uJoints[min(aJoints.y, 64u)] +
        aWeights.z * uJoints[min(aJoints.z, 64u)] +
        aWeights.w * uJoints[min(aJoints.w, 64u)];

    vec4 localPos = skinMat * vec4(aPos, 1.0);
    vec3 localNorm = mat3(skinMat) * aNorm;

    vec4 wp = uModel * localPos;
    vWorldPos = wp.xyz;
    vWorldNorm = normalize(mat3(uModel) * localNorm);
    vUV = aUV;
    gl_Position = uMVP * localPos;
}
)";

constexpr const char* kHudVS = R"(#version 300 es
precision highp float;
layout(location = 0) in vec2 aPos;
layout(location = 1) in vec2 aUV;
layout(location = 2) in vec4 aCol;

uniform mat4 uProj;
out vec2 vUV;
out vec4 vCol;

void main() {
    vUV = aUV;
    vCol = aCol;
    gl_Position = uProj * vec4(aPos, 0.0, 1.0);
}
)";

constexpr const char* kHudFS = R"(#version 300 es
precision mediump float;
in vec2 vUV;
in vec4 vCol;
uniform sampler2D uTex;
out vec4 fragColor;
void main() {
    fragColor = texture(uTex, vUV) * vCol;
}
)";

uint32_t compile_shader(GLenum type, const char* src) {
    uint32_t s = glCreateShader(type);
    glShaderSource(s, 1, &src, nullptr);
    glCompileShader(s);
    GLint ok = 0;
    glGetShaderiv(s, GL_COMPILE_STATUS, &ok);
    if (!ok) {
        char log[512];
        glGetShaderInfoLog(s, sizeof(log), nullptr, log);
        RQLOG("Shader compile error: %s", log);
    }
    return s;
}

uint32_t link_program(const char* vsSrc, const char* fsSrc) {
    uint32_t vs = compile_shader(GL_VERTEX_SHADER, vsSrc);
    uint32_t fs = compile_shader(GL_FRAGMENT_SHADER, fsSrc);
    uint32_t p = glCreateProgram();
    glAttachShader(p, vs);
    glAttachShader(p, fs);
    glLinkProgram(p);
    GLint ok = 0;
    glGetProgramiv(p, GL_LINK_STATUS, &ok);
    if (!ok) {
        char log[512];
        glGetProgramInfoLog(p, sizeof(log), nullptr, log);
        RQLOG("Program link error: %s", log);
    }
    glDeleteShader(vs);
    glDeleteShader(fs);
    return p;
}

} // namespace

uint32_t RendererGLES3::upload_rgba_tex(const uint8_t* rgba, int w, int h, bool /*srgb*/) {
    uint32_t tex = 0;
    glGenTextures(1, &tex);
    glBindTexture(GL_TEXTURE_2D, tex);
    glTexImage2D(GL_TEXTURE_2D, 0, GL_RGBA8, w, h, 0, GL_RGBA, GL_UNSIGNED_BYTE, rgba);
    glGenerateMipmap(GL_TEXTURE_2D);
    glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_WRAP_S, GL_REPEAT);
    glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_WRAP_T, GL_REPEAT);
    glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_MIN_FILTER, GL_LINEAR_MIPMAP_LINEAR);
    glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_MAG_FILTER, GL_LINEAR);
    return tex;
}

void RendererGLES3::create_fallback_textures() {
    uint8_t white[4] = {255, 255, 255, 255};
    whiteTex_ = upload_rgba_tex(white, 1, 1, false);
    uint8_t flatN[4] = {128, 128, 255, 255};
    flatNormTex_ = upload_rgba_tex(flatN, 1, 1, false);
    for (int i = 0; i < MatCount; ++i) {
        materials_[i].diffTex = whiteTex_;
        materials_[i].normTex = flatNormTex_;
        materials_[i].hasNorm = false;
    }
    sintyaDiffTex_ = whiteTex_;
    sintyaNormTex_ = flatNormTex_;
}

void RendererGLES3::create_font_atlas() {
    // 16 cols x 6 rows of 6x8 cells -> 96x48 RGBA atlas
    constexpr int cellW = 6;
    constexpr int cellH = 8;
    constexpr int atlasW = 16 * cellW;
    constexpr int atlasH = 6 * cellH;
    std::vector<uint8_t> rgba(atlasW * atlasH * 4, 0);

    for (int idx = 0; idx < 95; ++idx) {
        char ch = static_cast<char>(32 + idx);
        const uint8_t* colBytes = get_font_5x7(ch);
        int gx = (idx % 16) * cellW;
        int gy = (idx / 16) * cellH;
        for (int cx = 0; cx < 5; ++cx) {
            uint8_t col = colBytes[cx];
            for (int ry = 0; ry < 7; ++ry) {
                if (col & (1u << ry)) {
                    size_t p = (static_cast<size_t>(gy + ry) * atlasW + (gx + cx)) * 4;
                    rgba[p + 0] = 255;
                    rgba[p + 1] = 255;
                    rgba[p + 2] = 255;
                    rgba[p + 3] = 255;
                }
            }
        }
    }

    glGenTextures(1, &fontTex_);
    glBindTexture(GL_TEXTURE_2D, fontTex_);
    glTexImage2D(GL_TEXTURE_2D, 0, GL_RGBA8, atlasW, atlasH, 0, GL_RGBA, GL_UNSIGNED_BYTE, rgba.data());
    glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_MIN_FILTER, GL_NEAREST);
    glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_MAG_FILTER, GL_NEAREST);
    glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_WRAP_S, GL_CLAMP_TO_EDGE);
    glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_WRAP_T, GL_CLAMP_TO_EDGE);
}

bool RendererGLES3::init(int width, int height) {
    width_ = std::max(width, 1);
    height_ = std::max(height, 1);

    worldProg_ = link_program(kWorldVS, kWorldFS);
    skinProg_ = link_program(kSkinVS, kWorldFS);
    hudProg_ = link_program(kHudVS, kHudFS);

    create_fallback_textures();
    create_font_atlas();

    glGenVertexArrays(1, &hudVao_);
    glGenBuffers(1, &hudVbo_);
    glBindVertexArray(hudVao_);
    glBindBuffer(GL_ARRAY_BUFFER, hudVbo_);
    glEnableVertexAttribArray(0);
    glVertexAttribPointer(0, 2, GL_FLOAT, GL_FALSE, sizeof(Vertex2D), reinterpret_cast<void*>(0));
    glEnableVertexAttribArray(1);
    glVertexAttribPointer(1, 2, GL_FLOAT, GL_FALSE, sizeof(Vertex2D), reinterpret_cast<void*>(8));
    glEnableVertexAttribArray(2);
    glVertexAttribPointer(2, 4, GL_FLOAT, GL_FALSE, sizeof(Vertex2D), reinterpret_cast<void*>(16));
    glBindVertexArray(0);

    glViewport(0, 0, width_, height_);
    glEnable(GL_DEPTH_TEST);
    glEnable(GL_CULL_FACE);
    glCullFace(GL_BACK);
    return true;
}

void RendererGLES3::resize(int width, int height) {
    width_ = std::max(width, 1);
    height_ = std::max(height, 1);
    glViewport(0, 0, width_, height_);
}

void RendererGLES3::shutdown() {
    auto free_mesh = [](GpuMesh& m) {
        if (m.ibo) glDeleteBuffers(1, &m.ibo);
        if (m.vbo) glDeleteBuffers(1, &m.vbo);
        if (m.vao) glDeleteVertexArrays(1, &m.vao);
        m = {};
    };
    for (auto& wm : worldMeshes_) free_mesh(wm);
    free_mesh(doorMesh_);
    free_mesh(sintyaGpuMesh_);
    if (hudVbo_) { glDeleteBuffers(1, &hudVbo_); hudVbo_ = 0; }
    if (hudVao_) { glDeleteVertexArrays(1, &hudVao_); hudVao_ = 0; }
    if (worldProg_) { glDeleteProgram(worldProg_); worldProg_ = 0; }
    if (skinProg_) { glDeleteProgram(skinProg_); skinProg_ = 0; }
    if (hudProg_) { glDeleteProgram(hudProg_); hudProg_ = 0; }
}

void RendererGLES3::upload_world(const LabWorld& world) {
    auto upload_batch = [](GpuMesh& gm, const StaticMeshBatch& batch) {
        if (batch.indices.empty() || batch.vertices.empty()) return;
        glGenVertexArrays(1, &gm.vao);
        glGenBuffers(1, &gm.vbo);
        glGenBuffers(1, &gm.ibo);
        glBindVertexArray(gm.vao);
        glBindBuffer(GL_ARRAY_BUFFER, gm.vbo);
        glBufferData(GL_ARRAY_BUFFER, batch.vertices.size() * sizeof(WorldVertex), batch.vertices.data(), GL_STATIC_DRAW);
        glBindBuffer(GL_ELEMENT_ARRAY_BUFFER, gm.ibo);
        glBufferData(GL_ELEMENT_ARRAY_BUFFER, batch.indices.size() * sizeof(uint32_t), batch.indices.data(), GL_STATIC_DRAW);
        glEnableVertexAttribArray(0);
        glVertexAttribPointer(0, 3, GL_FLOAT, GL_FALSE, sizeof(WorldVertex), reinterpret_cast<void*>(0));
        glEnableVertexAttribArray(1);
        glVertexAttribPointer(1, 3, GL_FLOAT, GL_FALSE, sizeof(WorldVertex), reinterpret_cast<void*>(12));
        glEnableVertexAttribArray(2);
        glVertexAttribPointer(2, 2, GL_FLOAT, GL_FALSE, sizeof(WorldVertex), reinterpret_cast<void*>(24));
        glBindVertexArray(0);
        gm.indexCount = static_cast<uint32_t>(batch.indices.size());
    };

    for (int i = 0; i < MatCount; ++i) {
        upload_batch(worldMeshes_[i], world.batches[i]);
    }
    upload_batch(doorMesh_, world.doorUnitMesh);
}

void RendererGLES3::upload_material_texture(MaterialId mat, const ImageData& diff, const ImageData& norm) {
    if (mat < 0 || mat >= MatCount) return;
    if (diff.valid()) materials_[mat].diffTex = upload_rgba_tex(diff.pixels.data(), diff.width, diff.height, true);
    if (norm.valid()) {
        materials_[mat].normTex = upload_rgba_tex(norm.pixels.data(), norm.width, norm.height, false);
        materials_[mat].hasNorm = true;
    }
}

void RendererGLES3::upload_sintya_mesh(const SkinnedMeshData& mesh) {
    if (!mesh.valid()) return;
    glGenVertexArrays(1, &sintyaGpuMesh_.vao);
    glGenBuffers(1, &sintyaGpuMesh_.vbo);
    glGenBuffers(1, &sintyaGpuMesh_.ibo);
    glBindVertexArray(sintyaGpuMesh_.vao);
    glBindBuffer(GL_ARRAY_BUFFER, sintyaGpuMesh_.vbo);
    glBufferData(GL_ARRAY_BUFFER, mesh.vertices.size() * sizeof(SkinnedVertex), mesh.vertices.data(), GL_STATIC_DRAW);
    glBindBuffer(GL_ELEMENT_ARRAY_BUFFER, sintyaGpuMesh_.ibo);
    glBufferData(GL_ELEMENT_ARRAY_BUFFER, mesh.indices.size() * sizeof(uint32_t), mesh.indices.data(), GL_STATIC_DRAW);

    glEnableVertexAttribArray(0);
    glVertexAttribPointer(0, 3, GL_FLOAT, GL_FALSE, sizeof(SkinnedVertex), reinterpret_cast<void*>(offsetof(SkinnedVertex, px)));
    glEnableVertexAttribArray(1);
    glVertexAttribPointer(1, 3, GL_FLOAT, GL_FALSE, sizeof(SkinnedVertex), reinterpret_cast<void*>(offsetof(SkinnedVertex, nx)));
    glEnableVertexAttribArray(2);
    glVertexAttribPointer(2, 2, GL_FLOAT, GL_FALSE, sizeof(SkinnedVertex), reinterpret_cast<void*>(offsetof(SkinnedVertex, u)));
    glEnableVertexAttribArray(3);
    glVertexAttribIPointer(3, 4, GL_UNSIGNED_BYTE, sizeof(SkinnedVertex), reinterpret_cast<void*>(offsetof(SkinnedVertex, j0)));
    glEnableVertexAttribArray(4);
    glVertexAttribPointer(4, 4, GL_FLOAT, GL_FALSE, sizeof(SkinnedVertex), reinterpret_cast<void*>(offsetof(SkinnedVertex, w0)));
    glBindVertexArray(0);

    sintyaGpuMesh_.indexCount = static_cast<uint32_t>(mesh.indices.size());
    if (mesh.diffuseTexture.valid()) {
        sintyaDiffTex_ = upload_rgba_tex(mesh.diffuseTexture.pixels.data(), mesh.diffuseTexture.width, mesh.diffuseTexture.height, true);
    }
    if (mesh.normalTexture.valid()) {
        sintyaNormTex_ = upload_rgba_tex(mesh.normalTexture.pixels.data(), mesh.normalTexture.width, mesh.normalTexture.height, false);
        sintyaHasNorm_ = true;
    }
}

void RendererGLES3::render_3d(const LabWorld& world, const SkinnedMeshData& sintyaMesh, const RenderFrameParams& p) {
    glEnable(GL_DEPTH_TEST);
    glDisable(GL_BLEND);
    glClearColor(0.015f, 0.020f, 0.030f, 1.0f);
    glClear(GL_COLOR_BUFFER_BIT | GL_DEPTH_BUFFER_BIT);

    float aspect = static_cast<float>(width_) / static_cast<float>(height_);
    Mat4 proj = Mat4::perspective(p.fovDeg, aspect, 0.08f, 55.0f);
    Mat4 view = Mat4::look_at(p.eyePos, p.eyePos + p.eyeForward, p.eyeUp);
    Mat4 vp = proj * view;

    // Pack up to 8 closest/active zone lights
    float lPos[24]{};
    float lCol[24]{};
    float lRad[8]{};
    int lCount = std::min(static_cast<int>(world.zoneLights.size()), 8);
    for (int i = 0; i < lCount; ++i) {
        const auto& zl = world.zoneLights[i];
        lPos[i * 3 + 0] = zl.position.x;
        lPos[i * 3 + 1] = zl.position.y;
        lPos[i * 3 + 2] = zl.position.z;
        float flick = zl.enabled ? (p.powerOn ? (0.88f + 0.12f * std::sin(p.timeSec * 3.1f + zl.flickerSeed)) : 0.15f) : 0.0f;
        lCol[i * 3 + 0] = zl.baseColor.x * flick;
        lCol[i * 3 + 1] = zl.baseColor.y * flick;
        lCol[i * 3 + 2] = zl.baseColor.z * flick;
        lRad[i] = zl.radius;
    }

    auto set_shared_uniforms = [&](uint32_t prog) {
        glUniform3f(glGetUniformLocation(prog, "uEyePos"), p.eyePos.x, p.eyePos.y, p.eyePos.z);
        glUniform3f(glGetUniformLocation(prog, "uEyeDir"), p.eyeForward.x, p.eyeForward.y, p.eyeForward.z);
        glUniform1f(glGetUniformLocation(prog, "uFlashOn"), p.flashlightOn ? 1.0f : 0.0f);
        glUniform1f(glGetUniformLocation(prog, "uFlashFlicker"), p.flashlightFlicker);
        glUniform1f(glGetUniformLocation(prog, "uPowerOn"), p.powerOn ? 1.0f : 0.0f);
        glUniform1f(glGetUniformLocation(prog, "uHorrorPulse"), p.horrorPulse);
        glUniform3fv(glGetUniformLocation(prog, "uLightPos"), 8, lPos);
        glUniform3fv(glGetUniformLocation(prog, "uLightCol"), 8, lCol);
        glUniform1fv(glGetUniformLocation(prog, "uLightRad"), 8, lRad);
        glUniform1i(glGetUniformLocation(prog, "uDiffTex"), 0);
        glUniform1i(glGetUniformLocation(prog, "uNormTex"), 1);
    };

    glUseProgram(worldProg_);
    set_shared_uniforms(worldProg_);
    Mat4 ident = Mat4::identity();
    glUniformMatrix4fv(glGetUniformLocation(worldProg_, "uMVP"), 1, GL_FALSE, vp.m);
    glUniformMatrix4fv(glGetUniformLocation(worldProg_, "uModel"), 1, GL_FALSE, ident.m);

    const Vec3 tints[MatCount] = {
        {0.82f, 0.84f, 0.86f}, // ConcreteFloor
        {0.76f, 0.78f, 0.82f}, // BrushedConcrete
        {0.88f, 0.92f, 0.95f}, // AntiSkidTiles
        {0.68f, 0.78f, 0.90f}, // BlueMetalPlate
        {0.18f, 0.20f, 0.24f}, // DarkProp
        {0.25f, 0.92f, 0.96f}, // EmissiveCyan
        {0.96f, 0.22f, 0.18f}  // EmissiveRed
    };
    const float emissives[MatCount] = {0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.85f, 0.90f};

    for (int i = 0; i < MatCount; ++i) {
        if (worldMeshes_[i].indexCount == 0) continue;
        glActiveTexture(GL_TEXTURE0);
        glBindTexture(GL_TEXTURE_2D, materials_[i].diffTex);
        glActiveTexture(GL_TEXTURE1);
        glBindTexture(GL_TEXTURE_2D, materials_[i].normTex);
        glUniform1f(glGetUniformLocation(worldProg_, "uHasNorm"), materials_[i].hasNorm ? 1.0f : 0.0f);
        glUniform3f(glGetUniformLocation(worldProg_, "uBaseTint"), tints[i].x, tints[i].y, tints[i].z);
        glUniform1f(glGetUniformLocation(worldProg_, "uEmissive"), emissives[i]);
        glBindVertexArray(worldMeshes_[i].vao);
        glDrawElements(GL_TRIANGLES, worldMeshes_[i].indexCount, GL_UNSIGNED_INT, nullptr);
    }

    // Draw dynamic doors
    if (doorMesh_.indexCount > 0) {
        glActiveTexture(GL_TEXTURE0);
        glBindTexture(GL_TEXTURE_2D, materials_[MatBlueMetalPlate].diffTex);
        glActiveTexture(GL_TEXTURE1);
        glBindTexture(GL_TEXTURE_2D, materials_[MatBlueMetalPlate].normTex);
        glUniform1f(glGetUniformLocation(worldProg_, "uHasNorm"), materials_[MatBlueMetalPlate].hasNorm ? 1.0f : 0.0f);
        glUniform1f(glGetUniformLocation(worldProg_, "uEmissive"), 0.0f);
        glBindVertexArray(doorMesh_.vao);
        for (const auto& d : world.doors) {
            Mat4 dm = d.model_matrix();
            Mat4 dmvp = vp * dm;
            glUniformMatrix4fv(glGetUniformLocation(worldProg_, "uMVP"), 1, GL_FALSE, dmvp.m);
            glUniformMatrix4fv(glGetUniformLocation(worldProg_, "uModel"), 1, GL_FALSE, dm.m);
            if (d.isLocked) {
                glUniform3f(glGetUniformLocation(worldProg_, "uBaseTint"), 0.55f, 0.28f, 0.28f);
            } else {
                glUniform3f(glGetUniformLocation(worldProg_, "uBaseTint"), 0.48f, 0.56f, 0.64f);
            }
            glDrawElements(GL_TRIANGLES, doorMesh_.indexCount, GL_UNSIGNED_INT, nullptr);
        }
    }

    // Draw rigged 3D Sintya (Michelle.glb) with GPU Linear Blend Skinning
    if (sintyaGpuMesh_.indexCount > 0) {
        glDisable(GL_CULL_FACE); // Michelle.glb material has doubleSided=true
        glUseProgram(skinProg_);
        set_shared_uniforms(skinProg_);

        std::vector<Mat4> joints;
        compute_sintya_joint_matrices(sintyaMesh, p.sintyaState, p.timeSec, p.sintyaAgitation, p.sintyaWalkSpeed, joints);
        if (joints.size() < 65) joints.resize(65, Mat4::identity());

        Mat4 model = Mat4::translate(p.sintyaPos) * Mat4::rotate_y(p.sintyaYawRad);
        Mat4 mvp = vp * model;
        glUniformMatrix4fv(glGetUniformLocation(skinProg_, "uMVP"), 1, GL_FALSE, mvp.m);
        glUniformMatrix4fv(glGetUniformLocation(skinProg_, "uModel"), 1, GL_FALSE, model.m);
        glUniformMatrix4fv(glGetUniformLocation(skinProg_, "uJoints"), 65, GL_FALSE, joints[0].m);

        // Pale cold tint shifts slightly crimson when hostile
        float rTint = 0.92f + 0.12f * p.sintyaAgitation;
        float gbTint = 0.90f - 0.22f * p.sintyaAgitation;
        glUniform3f(glGetUniformLocation(skinProg_, "uBaseTint"), rTint, gbTint, gbTint);
        glUniform1f(glGetUniformLocation(skinProg_, "uEmissive"), p.sintyaState == 6 || p.sintyaState == 8 ? 0.08f : 0.01f);
        glUniform1f(glGetUniformLocation(skinProg_, "uHasNorm"), sintyaHasNorm_ ? 1.0f : 0.0f);

        glActiveTexture(GL_TEXTURE0);
        glBindTexture(GL_TEXTURE_2D, sintyaDiffTex_);
        glActiveTexture(GL_TEXTURE1);
        glBindTexture(GL_TEXTURE_2D, sintyaNormTex_);

        glBindVertexArray(sintyaGpuMesh_.vao);
        glDrawElements(GL_TRIANGLES, sintyaGpuMesh_.indexCount, GL_UNSIGNED_INT, nullptr);
        glEnable(GL_CULL_FACE);
    }

    glBindVertexArray(0);
}

void RendererGLES3::begin_2d() {
    hudSolidVerts_.clear();
    hudFontVerts_.clear();
}

void RendererGLES3::draw_rect(float x, float y, float w, float h, float r, float g, float b, float a) {
    Vertex2D v0{x, y, 0, 0, r, g, b, a};
    Vertex2D v1{x + w, y, 1, 0, r, g, b, a};
    Vertex2D v2{x + w, y + h, 1, 1, r, g, b, a};
    Vertex2D v3{x, y + h, 0, 1, r, g, b, a};
    hudSolidVerts_.insert(hudSolidVerts_.end(), {v0, v1, v2, v0, v2, v3});
}

void RendererGLES3::draw_rect_outline(float x, float y, float w, float h, float t, float r, float g, float b, float a) {
    draw_rect(x, y, w, t, r, g, b, a);
    draw_rect(x, y + h - t, w, t, r, g, b, a);
    draw_rect(x, y + t, t, h - 2 * t, r, g, b, a);
    draw_rect(x + w - t, y + t, t, h - 2 * t, r, g, b, a);
}

float RendererGLES3::measure_text_width(const std::string& text, float scale) const {
    return static_cast<float>(text.size()) * 6.0f * scale;
}

void RendererGLES3::draw_text(float x, float y, const std::string& text, float scale, float r, float g, float b, float a) {
    constexpr float atlasW = 96.0f;
    constexpr float atlasH = 48.0f;
    constexpr float cellW = 6.0f;
    constexpr float cellH = 8.0f;
    float cx = x;
    float cy = y;
    float gw = 5.0f * scale;
    float gh = 7.0f * scale;

    auto emit_char = [&](float px, float py, int idx, float cr, float cg, float cb, float ca) {
        float u0 = ((idx % 16) * cellW) / atlasW;
        float v0 = ((idx / 16) * cellH) / atlasH;
        float u1 = u0 + 5.0f / atlasW;
        float v1 = v0 + 7.0f / atlasH;
        Vertex2D a0{px, py, u0, v0, cr, cg, cb, ca};
        Vertex2D a1{px + gw, py, u1, v0, cr, cg, cb, ca};
        Vertex2D a2{px + gw, py + gh, u1, v1, cr, cg, cb, ca};
        Vertex2D a3{px, py + gh, u0, v1, cr, cg, cb, ca};
        hudFontVerts_.insert(hudFontVerts_.end(), {a0, a1, a2, a0, a2, a3});
    };

    for (char ch : text) {
        if (ch == '\n') {
            cx = x;
            cy += 9.0f * scale;
            continue;
        }
        unsigned char uc = static_cast<unsigned char>(ch);
        if (uc < 32 || uc > 126) uc = '?';
        int idx = static_cast<int>(uc - 32);
        // Subtle crisp drop shadow for legibility over lit surfaces
        emit_char(cx + scale * 0.4f, cy + scale * 0.4f, idx, 0.0f, 0.0f, 0.0f, a * 0.72f);
        emit_char(cx, cy, idx, r, g, b, a);
        cx += 6.0f * scale;
    }
}

void RendererGLES3::end_2d() {
    glDisable(GL_DEPTH_TEST);
    glDisable(GL_CULL_FACE);
    glEnable(GL_BLEND);
    glBlendFunc(GL_SRC_ALPHA, GL_ONE_MINUS_SRC_ALPHA);

    Mat4 ortho = Mat4::ortho(0.0f, static_cast<float>(width_), static_cast<float>(height_), 0.0f, -1.0f, 1.0f);
    glUseProgram(hudProg_);
    glUniformMatrix4fv(glGetUniformLocation(hudProg_, "uProj"), 1, GL_FALSE, ortho.m);
    glUniform1i(glGetUniformLocation(hudProg_, "uTex"), 0);
    glBindVertexArray(hudVao_);
    glBindBuffer(GL_ARRAY_BUFFER, hudVbo_);

    if (!hudSolidVerts_.empty()) {
        glActiveTexture(GL_TEXTURE0);
        glBindTexture(GL_TEXTURE_2D, whiteTex_);
        glBufferData(GL_ARRAY_BUFFER, hudSolidVerts_.size() * sizeof(Vertex2D), hudSolidVerts_.data(), GL_STREAM_DRAW);
        glDrawArrays(GL_TRIANGLES, 0, static_cast<GLsizei>(hudSolidVerts_.size()));
    }

    if (!hudFontVerts_.empty()) {
        glActiveTexture(GL_TEXTURE0);
        glBindTexture(GL_TEXTURE_2D, fontTex_);
        glBufferData(GL_ARRAY_BUFFER, hudFontVerts_.size() * sizeof(Vertex2D), hudFontVerts_.data(), GL_STREAM_DRAW);
        glDrawArrays(GL_TRIANGLES, 0, static_cast<GLsizei>(hudFontVerts_.size()));
    }

    glBindVertexArray(0);
    glEnable(GL_CULL_FACE);
    glEnable(GL_DEPTH_TEST);
}

} // namespace rq
