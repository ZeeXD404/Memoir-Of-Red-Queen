#pragma once

#include "math3d.hpp"
#include <cstdint>
#include <string>
#include <vector>

namespace rq {

struct ImageData {
    int width = 0;
    int height = 0;
    int channels = 4;
    std::vector<uint8_t> pixels;
    bool valid() const { return width > 0 && height > 0 && !pixels.empty(); }
};

struct WavData {
    uint32_t sampleRate = 44100;
    uint16_t channels = 1;
    uint16_t bitsPerSample = 16;
    std::vector<int16_t> samples;
    bool valid() const { return !samples.empty() && sampleRate > 0; }
};

struct SkinnedVertex {
    float px, py, pz;
    float nx, ny, nz;
    float u, v;
    uint8_t j0, j1, j2, j3;
    float w0, w1, w2, w3;
};

struct GlbNode {
    std::string name;
    int parent = -1;
    std::vector<int> children;
    Vec3 translation{0.0f, 0.0f, 0.0f};
    Quat rotation{0.0f, 0.0f, 0.0f, 1.0f};
    Vec3 scale{1.0f, 1.0f, 1.0f};
    Mat4 localBind{Mat4::identity()};
};

struct SemanticRigJoints {
    int hips = -1;
    int spine = -1;
    int spine1 = -1;
    int spine2 = -1;
    int neck = -1;
    int head = -1;
    int leftShoulder = -1;
    int leftArm = -1;
    int leftForeArm = -1;
    int rightShoulder = -1;
    int rightArm = -1;
    int rightForeArm = -1;
    int leftUpLeg = -1;
    int leftLeg = -1;
    int leftFoot = -1;
    int rightUpLeg = -1;
    int rightLeg = -1;
    int rightFoot = -1;
};

struct WorldVertex;
struct StaticMeshBatch;

struct SkinnedMeshData {
    std::vector<SkinnedVertex> vertices;
    std::vector<uint32_t> indices;
    std::vector<GlbNode> nodes;
    std::vector<int> jointNodeIndices;
    std::vector<Mat4> inverseBindMatrices;
    SemanticRigJoints rig;
    ImageData diffuseTexture;
    ImageData normalTexture;
    float minY = 0.0f;
    float maxY = 1.66f;
    bool valid() const { return !vertices.empty() && !indices.empty(); }
};

ImageData decode_image_memory(const uint8_t* data, size_t size, int targetChannels = 4);
WavData parse_wav_memory(const uint8_t* data, size_t size);
SkinnedMeshData load_glb_from_memory(const uint8_t* data, size_t size);
bool load_static_glb_from_memory(const uint8_t* data, size_t size, StaticMeshBatch& outBatch);

void compute_sintya_joint_matrices(
    const SkinnedMeshData& mesh,
    int32_t fsmState,
    float animTime,
    float agitation,
    float walkSpeed,
    std::vector<Mat4>& outJoints);

} // namespace rq
