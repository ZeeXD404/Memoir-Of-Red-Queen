#pragma once

#include "math3d.hpp"
#include <cstdint>
#include <string>
#include <vector>

namespace rq {

enum MaterialId : int32_t {
    MatConcreteFloor = 0,
    MatBrushedConcrete = 1,
    MatAntiSkidTiles = 2,
    MatBlueMetalPlate = 3,
    MatDarkProp = 4,
    MatEmissiveCyan = 5,
    MatEmissiveRed = 6,
    MatCount = 7
};

struct WorldVertex {
    float px, py, pz;
    float nx, ny, nz;
    float u, v;
};

struct StaticMeshBatch {
    std::vector<WorldVertex> vertices;
    std::vector<uint32_t> indices;
};

struct DoorObject {
    int32_t id = 0;
    std::string label;
    Vec3 hingePos;
    Vec3 size;          // width along local X, height Y, thickness Z
    float closedYaw = 0.0f;
    float openYaw = 1.48f; // ~85 deg
    float currentYaw = 0.0f;
    bool isOpen = false;
    bool isLocked = false;
    bool alongZAxis = false; // true if doorway sits on a wall running along Z (X=const)

    AABB world_aabb() const;
    Mat4 model_matrix() const;
};

enum class InteractType : int32_t {
    Door = 0,
    LightSwitch = 1,
    PowerBreaker = 2,
    Document = 3,
    RedQueenTerminal = 4,
    ExperimentBench = 5,
    ReagentItem = 6,
    BasementCore = 7
};

struct Interactable {
    int32_t id = 0;
    InteractType type = InteractType::Door;
    int32_t targetId = 0; // door id, doc id, zone id, or reagent type
    Vec3 position;
    float radius = 1.4f;
    std::string prompt;
    bool consumed = false;
};

struct ZoneLight {
    int32_t zoneId = 0;
    Vec3 position;
    Vec3 baseColor;
    float radius = 10.0f;
    bool enabled = true;
    float flickerSeed = 0.0f;
};

struct WaypointNode {
    Vec3 pos;
    std::vector<int> neighbors;
};

struct LabWorld {
    StaticMeshBatch batches[MatCount];
    StaticMeshBatch doorUnitMesh; // 1x1x1 pivot-at-hinge box mesh reused for all doors
    std::vector<AABB> staticColliders;
    std::vector<DoorObject> doors;
    std::vector<Interactable> interactables;
    std::vector<ZoneLight> zoneLights;
    std::vector<WaypointNode> navGraph;

    void build();
    void update_doors(float dt);

    // Physics & AI queries
    Vec3 move_capsule(Vec3 currentPos, Vec3 desiredDelta, float radius, float height) const;
    bool raycast_blocked(const Vec3& from, const Vec3& to) const;
    const Interactable* find_best_interactable(const Vec3& eyePos, const Vec3& eyeForward, float maxRange = 2.75f) const;
    int nearest_waypoint(const Vec3& p) const;
    Vec3 next_waypoint_toward(const Vec3& from, const Vec3& to) const;
};

} // namespace rq
