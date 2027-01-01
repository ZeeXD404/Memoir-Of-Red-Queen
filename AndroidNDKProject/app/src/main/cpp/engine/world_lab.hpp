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
    MatRedQueenScreen = 7,
    MatLabSignage = 8,
    MatCount = 9
};

enum PropMeshId : int32_t {
    PropCryoCapsule = 0,
    PropRedQueenConsole = 1,
    PropCompoundingRig = 2,
    PropIndustrialLamp = 3,
    PropReagentVial = 4,
    PropBreakerCabinet = 5,
    PropCount = 6
};

struct PropInstance {
    PropMeshId prop = PropCryoCapsule;
    MaterialId material = MatBlueMetalPlate;
    Mat4 modelMatrix;
    Vec3 tint{0.85f, 0.88f, 0.92f};
    float emissive = 0.0f;
    int32_t linkedInteractableId = -1; // hides automatically when interactable consumed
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
    StaticMeshBatch doorUnitMesh; // 1x1x1 pivot-at-hinge box/armored door mesh
    std::vector<AABB> staticColliders;
    std::vector<PropInstance> propInstances;
    std::vector<DoorObject> doors;
    std::vector<Interactable> interactables;
    std::vector<ZoneLight> zoneLights;
    std::vector<WaypointNode> navGraph;

    const Interactable* find_interactable_by_id(int32_t id) const;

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
