#pragma once

#include "../core/redqueen_abi.h"
#include "math3d.hpp"
#include <cstdint>
#include <cstdio>
#include <cstring>
#include <string>

namespace rq {

struct GameSaveBlob {
    uint32_t magic = 0x52515331u; // "RQS1"
    uint32_t version = 1;
    Vec3 playerPos{0.0f, 0.0f, -4.4f};
    float playerYaw = 0.0f;
    float playerPitch = 0.0f;
    float playerHealth = 100.0f;
    float playerStamina = 100.0f;
    int32_t sedativeCount = 0;
    int32_t cryoCount = 0;
    int32_t catalystCount = 0;
    int32_t stabilizerSynthesized = 0;
    int32_t docsCollectedMask = 0;
    int32_t hasBasementKeycard = 0;
    int32_t powerStable = 1;
    int32_t traumaFailures = 0;
    int32_t doorOpenMask = 0;
    uint32_t consumedInteractableMask = 0;
    RQNeuralState neural{};
    RQSintyaMemory sintya{};
    Vec3 sintyaPos{-7.0f, 0.0f, 18.2f};
    uint32_t fnv1aChecksum = 0;
};

inline uint32_t compute_fnv1a(const void* data, size_t bytes) {
    const uint8_t* p = static_cast<const uint8_t*>(data);
    uint32_t h = 2166136261u;
    for (size_t i = 0; i < bytes; ++i) {
        h ^= p[i];
        h *= 16777619u;
    }
    return h;
}

inline bool save_game_atomic(const std::string& path, GameSaveBlob blob) {
    if (path.empty()) return false;
    blob.magic = 0x52515331u;
    blob.version = 1;
    blob.fnv1aChecksum = 0;
    blob.fnv1aChecksum = compute_fnv1a(&blob, sizeof(GameSaveBlob));

    std::string tmp = path + ".tmp";
    FILE* f = std::fopen(tmp.c_str(), "wb");
    if (!f) return false;
    size_t written = std::fwrite(&blob, sizeof(GameSaveBlob), 1, f);
    std::fflush(f);
    std::fclose(f);
    if (written != 1) return false;
    std::remove(path.c_str());
    return std::rename(tmp.c_str(), path.c_str()) == 0;
}

inline bool load_game_verified(const std::string& path, GameSaveBlob& outBlob) {
    if (path.empty()) return false;
    FILE* f = std::fopen(path.c_str(), "rb");
    if (!f) return false;
    GameSaveBlob tmp{};
    size_t rd = std::fread(&tmp, sizeof(GameSaveBlob), 1, f);
    std::fclose(f);
    if (rd != 1 || tmp.magic != 0x52515331u || tmp.version != 1) return false;

    uint32_t expected = tmp.fnv1aChecksum;
    tmp.fnv1aChecksum = 0;
    if (compute_fnv1a(&tmp, sizeof(GameSaveBlob)) != expected) return false;
    outBlob = tmp;
    return true;
}

} // namespace rq
