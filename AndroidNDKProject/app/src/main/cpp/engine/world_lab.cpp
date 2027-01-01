#include "world_lab.hpp"
#include <algorithm>
#include <cmath>
#include <queue>

namespace rq {

namespace {

void append_box_mesh(
    StaticMeshBatch& batch,
    const Vec3& minP,
    const Vec3& maxP,
    float uvScale,
    bool inwardOnly = false)
{
    const float x0 = minP.x, y0 = minP.y, z0 = minP.z;
    const float x1 = maxP.x, y1 = maxP.y, z1 = maxP.z;
    const float dx = x1 - x0;
    const float dy = y1 - y0;
    const float dz = z1 - z0;

    auto add_face = [&](Vec3 p0, Vec3 p1, Vec3 p2, Vec3 p3, Vec3 n, float uw, float vh) {
        if (inwardOnly) n = n * -1.0f;
        uint32_t base = static_cast<uint32_t>(batch.vertices.size());
        batch.vertices.push_back({p0.x, p0.y, p0.z, n.x, n.y, n.z, 0.0f, 0.0f});
        batch.vertices.push_back({p1.x, p1.y, p1.z, n.x, n.y, n.z, uw * uvScale, 0.0f});
        batch.vertices.push_back({p2.x, p2.y, p2.z, n.x, n.y, n.z, uw * uvScale, vh * uvScale});
        batch.vertices.push_back({p3.x, p3.y, p3.z, n.x, n.y, n.z, 0.0f, vh * uvScale});
        if (inwardOnly) {
            batch.indices.insert(batch.indices.end(), {base, base + 2, base + 1, base, base + 3, base + 2});
        } else {
            batch.indices.insert(batch.indices.end(), {base, base + 1, base + 2, base, base + 2, base + 3});
        }
    };

    // +Z front, -Z back, +X right, -X left, +Y top, -Y bottom
    add_face({x0, y0, z1}, {x1, y0, z1}, {x1, y1, z1}, {x0, y1, z1}, {0, 0, 1}, dx, dy);
    add_face({x1, y0, z0}, {x0, y0, z0}, {x0, y1, z0}, {x1, y1, z0}, {0, 0, -1}, dx, dy);
    add_face({x1, y0, z1}, {x1, y0, z0}, {x1, y1, z0}, {x1, y1, z1}, {1, 0, 0}, dz, dy);
    add_face({x0, y0, z0}, {x0, y0, z1}, {x0, y1, z1}, {x0, y1, z0}, {-1, 0, 0}, dz, dy);
    add_face({x0, y1, z1}, {x1, y1, z1}, {x1, y1, z0}, {x0, y1, z0}, {0, 1, 0}, dx, dz);
    add_face({x0, y0, z0}, {x1, y0, z0}, {x1, y0, z1}, {x0, y0, z1}, {0, -1, 0}, dx, dz);
}

void add_decal_quad(StaticMeshBatch& batch, Vec3 p0, Vec3 p1, Vec3 p2, Vec3 p3, Vec3 n) {
    uint32_t base = static_cast<uint32_t>(batch.vertices.size());
    batch.vertices.push_back({p0.x, p0.y, p0.z, n.x, n.y, n.z, 0.0f, 1.0f});
    batch.vertices.push_back({p1.x, p1.y, p1.z, n.x, n.y, n.z, 1.0f, 1.0f});
    batch.vertices.push_back({p2.x, p2.y, p2.z, n.x, n.y, n.z, 1.0f, 0.0f});
    batch.vertices.push_back({p3.x, p3.y, p3.z, n.x, n.y, n.z, 0.0f, 0.0f});
    batch.indices.insert(batch.indices.end(), {base, base + 1, base + 2, base, base + 2, base + 3});
}

void add_solid_box(
    LabWorld& world,
    MaterialId mat,
    const Vec3& minP,
    const Vec3& maxP,
    float uvScale = 0.5f,
    bool hasCollider = true)
{
    append_box_mesh(world.batches[mat], minP, maxP, uvScale, false);
    if (hasCollider) {
        world.staticColliders.push_back({minP, maxP});
    }
}

// Build a wall along X (at fixed Z center) with an optional doorway gap [doorCenterX - doorHalfW, doorCenterX + doorHalfW]
void add_wall_x(
    LabWorld& w,
    MaterialId mat,
    float x0,
    float x1,
    float zCenter,
    float thickness,
    float ceilingH,
    bool hasDoor = false,
    float doorCenterX = 0.0f,
    float doorHalfW = 0.80f,
    float doorH = 2.35f)
{
    const float z0 = zCenter - thickness * 0.5f;
    const float z1 = zCenter + thickness * 0.5f;
    if (!hasDoor) {
        add_solid_box(w, mat, {x0, 0.0f, z0}, {x1, ceilingH, z1});
        return;
    }
    const float dl = doorCenterX - doorHalfW;
    const float dr = doorCenterX + doorHalfW;
    if (dl > x0 + 0.01f) add_solid_box(w, mat, {x0, 0.0f, z0}, {dl, ceilingH, z1});
    if (x1 > dr + 0.01f) add_solid_box(w, mat, {dr, 0.0f, z0}, {x1, ceilingH, z1});
    // Lintel above doorway
    add_solid_box(w, mat, {dl, doorH, z0}, {dr, ceilingH, z1});
}

// Build a wall along Z (at fixed X center) with optional doorway
void add_wall_z(
    LabWorld& w,
    MaterialId mat,
    float xCenter,
    float z0,
    float z1,
    float thickness,
    float ceilingH,
    bool hasDoor = false,
    float doorCenterZ = 0.0f,
    float doorHalfW = 0.80f,
    float doorH = 2.35f)
{
    const float x0 = xCenter - thickness * 0.5f;
    const float x1 = xCenter + thickness * 0.5f;
    if (!hasDoor) {
        add_solid_box(w, mat, {x0, 0.0f, z0}, {x1, ceilingH, z1});
        return;
    }
    const float db = doorCenterZ - doorHalfW;
    const float dt = doorCenterZ + doorHalfW;
    if (db > z0 + 0.01f) add_solid_box(w, mat, {x0, 0.0f, z0}, {x1, ceilingH, db});
    if (z1 > dt + 0.01f) add_solid_box(w, mat, {x0, 0.0f, dt}, {x1, ceilingH, z1});
    add_solid_box(w, mat, {x0, doorH, db}, {x1, ceilingH, dt});
}

} // namespace

AABB DoorObject::world_aabb() const {
    float yaw = closedYaw + currentYaw;
    Vec3 p0 = hingePos;
    // Door leaf extends along +X in local space
    Vec3 p1 = {
        hingePos.x + std::cos(yaw) * size.x,
        hingePos.y + size.y,
        hingePos.z - std::sin(yaw) * size.x
    };
    float pad = size.z * 0.6f;
    return {
        {std::min(p0.x, p1.x) - pad, p0.y, std::min(p0.z, p1.z) - pad},
        {std::max(p0.x, p1.x) + pad, p1.y, std::max(p0.z, p1.z) + pad}
    };
}

Mat4 DoorObject::model_matrix() const {
    return Mat4::translate(hingePos) *
           Mat4::rotate_y(closedYaw + currentYaw) *
           Mat4::scale(size);
}

void LabWorld::build() {
    for (auto& b : batches) { b.vertices.clear(); b.indices.clear(); }
    doorUnitMesh.vertices.clear(); doorUnitMesh.indices.clear();
    staticColliders.clear();
    propInstances.clear();
    doors.clear();
    interactables.clear();
    zoneLights.clear();
    navGraph.clear();

    // Door unit mesh: origin at hinge (0,0,0), extends [0..1] in X, [0..1] in Y, [-0.5..+0.5] in Z
    append_box_mesh(doorUnitMesh, {0.0f, 0.0f, -0.5f}, {1.0f, 1.0f, 0.5f}, 1.0f, false);

    constexpr float H = 3.2f;
    constexpr float T = 0.24f;

    // 1. FLOORS & CEILINGS (Enclosed 9-Zone Footprint)
    // Entry Hall (X: -3..3, Z: -6..2)
    add_solid_box(*this, MatConcreteFloor, {-3.2f, -0.2f, -6.2f}, {3.2f, 0.0f, 2.2f}, 0.5f, false);
    add_solid_box(*this, MatBrushedConcrete, {-3.2f, H, -6.2f}, {3.2f, H + 0.2f, 2.2f}, 0.4f, false);

    // Central Corridor (X: -2.2..2.2, Z: 2..22)
    add_solid_box(*this, MatConcreteFloor, {-2.3f, -0.2f, 2.0f}, {2.3f, 0.0f, 22.2f}, 0.5f, false);
    add_solid_box(*this, MatBrushedConcrete, {-2.3f, H, 2.0f}, {2.3f, H + 0.2f, 22.2f}, 0.4f, false);

    // Red Queen Control Room (X: -10.2..-2.2, Z: 4..12)
    add_solid_box(*this, MatAntiSkidTiles, {-10.4f, -0.2f, 3.8f}, {-2.1f, 0.0f, 12.2f}, 0.6f, false);
    add_solid_box(*this, MatBrushedConcrete, {-10.4f, H, 3.8f}, {-2.1f, H + 0.2f, 12.2f}, 0.4f, false);

    // Chemical Compounding Lab (X: 2.2..10.2, Z: 4..12)
    add_solid_box(*this, MatAntiSkidTiles, {2.1f, -0.2f, 3.8f}, {10.4f, 0.0f, 12.2f}, 0.6f, false);
    add_solid_box(*this, MatBrushedConcrete, {2.1f, H, 3.8f}, {10.4f, H + 0.2f, 12.2f}, 0.4f, false);

    // Morgue & Containment Bay (X: -10.2..-2.2, Z: 13..22)
    add_solid_box(*this, MatAntiSkidTiles, {-10.4f, -0.2f, 12.8f}, {-2.1f, 0.0f, 22.2f}, 0.65f, false);
    add_solid_box(*this, MatBrushedConcrete, {-10.4f, H, 12.8f}, {-2.1f, H + 0.2f, 22.2f}, 0.4f, false);

    // Power & Breaker Room (X: 2.2..10.2, Z: 13..20)
    add_solid_box(*this, MatConcreteFloor, {2.1f, -0.2f, 12.8f}, {10.4f, 0.0f, 20.2f}, 0.5f, false);
    add_solid_box(*this, MatBlueMetalPlate, {2.1f, H, 12.8f}, {10.4f, H + 0.2f, 20.2f}, 0.4f, false);

    // Jee Miko Study & Archive (X: -9.2..-3.0, Z: -5.2..2.0)
    add_solid_box(*this, MatConcreteFloor, {-9.4f, -0.2f, -5.4f}, {-2.9f, 0.0f, 2.2f}, 0.5f, false);
    add_solid_box(*this, MatBrushedConcrete, {-9.4f, H, -5.4f}, {-2.9f, H + 0.2f, 2.2f}, 0.4f, false);

    // Basement Airlock & Altar (X: -4.5..4.5, Z: 22..31)
    add_solid_box(*this, MatBlueMetalPlate, {-4.7f, -0.2f, 22.0f}, {4.7f, 0.0f, 31.2f}, 0.5f, false);
    add_solid_box(*this, MatBrushedConcrete, {-4.7f, H, 22.0f}, {4.7f, H + 0.2f, 31.2f}, 0.4f, false);

    // 2. PERIMETER & INTERIOR WALLS
    // Entry Hall perimeter
    add_wall_x(*this, MatBrushedConcrete, -3.1f, 3.1f, -6.0f, T, H); // South
    add_wall_z(*this, MatBrushedConcrete, 3.0f, -6.1f, 2.1f, T, H);  // East
    add_wall_z(*this, MatBrushedConcrete, -3.0f, -6.1f, 2.1f, T, H, true, -1.5f, 0.80f); // West -> Study
    add_wall_x(*this, MatBrushedConcrete, -3.1f, -2.1f, 2.0f, T, H); // Entry arch left wing
    add_wall_x(*this, MatBrushedConcrete, 2.1f, 3.1f, 2.0f, T, H);   // Entry arch right wing

    // Study & Archive perimeter
    add_wall_x(*this, MatBrushedConcrete, -9.3f, -2.9f, -5.2f, T, H);
    add_wall_x(*this, MatBrushedConcrete, -9.3f, -2.9f, 2.0f, T, H);
    add_wall_z(*this, MatBrushedConcrete, -9.2f, -5.3f, 2.1f, T, H);

    // Central Corridor West Wall (Doors to Control Room z=8.0, Morgue z=17.5)
    add_wall_z(*this, MatBrushedConcrete, -2.2f, 2.0f, 12.5f, T, H, true, 8.0f, 0.80f);
    add_wall_z(*this, MatBrushedConcrete, -2.2f, 12.5f, 22.1f, T, H, true, 17.5f, 0.80f);

    // Central Corridor East Wall (Doors to Compounding z=8.0, Power z=16.5)
    add_wall_z(*this, MatBrushedConcrete, 2.2f, 2.0f, 12.5f, T, H, true, 8.0f, 0.80f);
    add_wall_z(*this, MatBrushedConcrete, 2.2f, 12.5f, 22.1f, T, H, true, 16.5f, 0.80f);

    // Control Room outer walls
    add_wall_x(*this, MatBrushedConcrete, -10.3f, -2.1f, 4.0f, T, H);
    add_wall_x(*this, MatBrushedConcrete, -10.3f, -2.1f, 12.0f, T, H);
    add_wall_z(*this, MatBrushedConcrete, -10.2f, 3.9f, 12.1f, T, H);

    // Compounding Lab outer walls
    add_wall_x(*this, MatBrushedConcrete, 2.1f, 10.3f, 4.0f, T, H);
    add_wall_x(*this, MatBrushedConcrete, 2.1f, 10.3f, 12.0f, T, H);
    add_wall_z(*this, MatBrushedConcrete, 10.2f, 3.9f, 12.1f, T, H);

    // Morgue & Containment Bay outer walls
    add_wall_x(*this, MatAntiSkidTiles, -10.3f, -2.1f, 13.0f, T, H);
    add_wall_x(*this, MatAntiSkidTiles, -10.3f, -2.1f, 22.0f, T, H);
    add_wall_z(*this, MatAntiSkidTiles, -10.2f, 12.9f, 22.1f, T, H);

    // Power & Breaker Room outer walls
    add_wall_x(*this, MatBlueMetalPlate, 2.1f, 10.3f, 13.0f, T, H);
    add_wall_x(*this, MatBlueMetalPlate, 2.1f, 10.3f, 20.0f, T, H);
    add_wall_z(*this, MatBlueMetalPlate, 10.2f, 12.9f, 20.1f, T, H);

    // Corridor North Security Bulkhead -> Basement Airlock (Door at X=0, Z=22)
    add_wall_x(*this, MatBlueMetalPlate, -2.3f, 2.3f, 22.0f, T, H, true, 0.0f, 0.80f);

    // Basement Airlock & Altar walls
    add_wall_z(*this, MatBlueMetalPlate, -2.2f, 22.0f, 26.0f, T, H);
    add_wall_z(*this, MatBlueMetalPlate, 2.2f, 22.0f, 26.0f, T, H);
    add_wall_x(*this, MatBlueMetalPlate, -4.6f, -2.1f, 26.0f, T, H);
    add_wall_x(*this, MatBlueMetalPlate, 2.1f, 4.6f, 26.0f, T, H);
    add_wall_z(*this, MatBlueMetalPlate, -4.5f, 25.9f, 31.1f, T, H);
    add_wall_z(*this, MatBlueMetalPlate, 4.5f, 25.9f, 31.1f, T, H);
    add_wall_x(*this, MatBlueMetalPlate, -4.6f, 4.6f, 31.0f, T, H);

    // 3. REALISTIC 3D GLB LAB PROPS, SCREENS, BIOHAZARD PLAQUES & COLLIDERS
    // Entry Reception Desk + Desk Dossier & Wall Signage
    add_solid_box(*this, MatDarkProp, {-2.75f, 0.0f, -4.2f}, {-1.55f, 0.86f, -2.4f});
    add_solid_box(*this, MatEmissiveRed, {-2.35f, 0.86f, -3.5f}, {-1.95f, 1.02f, -3.2f}, 1.0f, false);
    add_decal_quad(batches[MatLabSignage], {-2.86f, 1.15f, -3.8f}, {-2.86f, 1.15f, -2.8f}, {-2.86f, 2.05f, -2.8f}, {-2.86f, 2.05f, -3.8f}, {1, 0, 0});

    // Jee Miko Study Desk & Monitor
    add_solid_box(*this, MatDarkProp, {-8.2f, 0.0f, -3.8f}, {-5.8f, 0.82f, -2.2f});
    add_decal_quad(batches[MatRedQueenScreen], {-7.45f, 0.84f, -3.18f}, {-6.65f, 0.84f, -3.18f}, {-6.65f, 1.32f, -3.18f}, {-7.45f, 1.32f, -3.18f}, {0, 0, 1});

    // Red Queen Control Room: Server Racks, Workstation GLB Prop + Live Monitor Texture + Catalyst Pedestal
    add_solid_box(*this, MatBlueMetalPlate, {-9.6f, 0.0f, 4.7f}, {-8.6f, 2.35f, 6.2f});
    add_solid_box(*this, MatBlueMetalPlate, {-9.6f, 0.0f, 9.8f}, {-8.6f, 2.35f, 11.3f});
    add_solid_box(*this, MatDarkProp, {-9.3f, 0.0f, 7.3f}, {-8.2f, 0.86f, 8.7f}); // Catalyst stand
    staticColliders.push_back({{-7.65f, 0.0f, 6.95f}, {-6.40f, 1.65f, 9.05f}});
    propInstances.push_back({PropRedQueenConsole, MatDarkProp, Mat4::translate({-7.0f, 0.0f, 8.0f}), {0.42f, 0.48f, 0.54f}, 0.0f, -1});
    // Crisp glowing Red Queen neural topology screen on workstation monitor
    add_decal_quad(batches[MatRedQueenScreen], {-7.18f, 1.07f, 7.45f}, {-7.18f, 1.07f, 8.55f}, {-7.18f, 1.60f, 8.55f}, {-7.18f, 1.60f, 7.45f}, {1, 0, 0});

    // Compounding Lab: Bespoke Arrhenius Chemistry Synthesis Rig GLB + Side Counters
    staticColliders.push_back({{6.2f, 0.0f, 6.85f}, {7.6f, 1.55f, 9.15f}});
    propInstances.push_back({PropCompoundingRig, MatBlueMetalPlate, Mat4::translate({6.9f, 0.0f, 8.0f}), {0.72f, 0.82f, 0.88f}, 0.0f, -1});
    add_solid_box(*this, MatDarkProp, {8.4f, 0.0f, 4.6f}, {9.7f, 0.88f, 5.8f});
    add_solid_box(*this, MatDarkProp, {8.4f, 0.0f, 10.2f}, {9.7f, 0.88f, 11.4f});

    // Morgue & Containment Bay: Bespoke Cryo Containment Pod GLB + Biohazard Plaques
    staticColliders.push_back({{-8.15f, 0.0f, 18.0f}, {-5.85f, 1.25f, 19.35f}});
    propInstances.push_back({PropCryoCapsule, MatAntiSkidTiles, Mat4::translate({-7.0f, 0.0f, 18.7f}), {0.74f, 0.82f, 0.88f}, 0.0f, -1});
    add_solid_box(*this, MatDarkProp, {-4.8f, 0.0f, 14.0f}, {-3.2f, 0.84f, 15.0f});
    add_decal_quad(batches[MatLabSignage], {-2.06f, 1.25f, 15.0f}, {-2.06f, 1.25f, 16.0f}, {-2.06f, 2.15f, 16.0f}, {-2.06f, 2.15f, 15.0f}, {1, 0, 0});
    add_decal_quad(batches[MatLabSignage], {-7.5f, 1.25f, 21.86f}, {-6.5f, 1.25f, 21.86f}, {-6.5f, 2.15f, 21.86f}, {-7.5f, 2.15f, 21.86f}, {0, 0, -1});

    // Power & Breaker Room: Transformer Cabinets + Bespoke Breaker Cabinet GLB
    add_solid_box(*this, MatBlueMetalPlate, {8.8f, 0.0f, 15.0f}, {9.9f, 2.20f, 18.0f});
    propInstances.push_back({PropBreakerCabinet, MatBlueMetalPlate, Mat4::translate({8.76f, 0.65f, 16.5f}), {0.65f, 0.50f, 0.45f}, 0.05f, -1});

    // Pickable 3D Reagent Vial Props
    propInstances.push_back({PropReagentVial, MatEmissiveCyan, Mat4::translate({9.0f, 0.88f, 5.2f}), {0.35f, 0.92f, 0.88f}, 0.25f, 30});
    propInstances.push_back({PropReagentVial, MatEmissiveCyan, Mat4::translate({9.0f, 0.88f, 10.8f}), {0.42f, 0.72f, 0.98f}, 0.25f, 31});
    propInstances.push_back({PropReagentVial, MatEmissiveRed, Mat4::translate({-8.7f, 0.86f, 8.0f}), {0.95f, 0.32f, 0.28f}, 0.30f, 32});

    // Hanging Industrial Ceiling Lamps across the 9 zones
    const Vec3 lampPositions[8] = {
        {0.0f, H, -2.5f}, {0.0f, H, 6.0f}, {0.0f, H, 14.5f}, {-6.2f, H, 8.0f},
        {6.2f, H, 8.0f}, {-6.2f, H, 17.5f}, {6.2f, H, 16.5f}, {0.0f, H, 28.5f}
    };
    for (const auto& lp : lampPositions) {
        propInstances.push_back({PropIndustrialLamp, MatDarkProp, Mat4::translate(lp), {0.32f, 0.36f, 0.40f}, 0.0f, -1});
    }

    // Basement Altar Core + Neural Screen
    add_solid_box(*this, MatBlueMetalPlate, {-1.1f, 0.0f, 28.4f}, {1.1f, 1.05f, 30.0f});
    add_solid_box(*this, MatEmissiveCyan, {-0.45f, 1.05f, 28.85f}, {0.45f, 1.95f, 29.55f}, 1.0f, false);
    add_decal_quad(batches[MatRedQueenScreen], {-0.42f, 1.15f, 28.83f}, {0.42f, 1.15f, 28.83f}, {0.42f, 1.85f, 28.83f}, {-0.42f, 1.85f, 28.83f}, {0, 0, -1});

    // 4. DOORS (6 Swinging Doors)
    auto add_door = [&](int32_t id, const char* name, Vec3 hinge, float closedYaw, bool locked, bool alongZ) {
        DoorObject d;
        d.id = id;
        d.label = name;
        d.hingePos = hinge;
        d.size = {1.56f, 2.32f, 0.08f};
        d.closedYaw = closedYaw;
        d.openYaw = 1.45f;
        d.isOpen = false;
        d.isLocked = locked;
        d.alongZAxis = alongZ;
        doors.push_back(d);
    };

    // Door along Z wall (X=const): leaf extends +Z -> closedYaw = -PI/2 (cos=0, -sin=1)
    add_door(0, "Pintu Ruang Kontrol", {-2.2f, 0.0f, 7.22f}, -kPi * 0.5f, false, true);
    add_door(1, "Pintu Ruang Isolasi Sintya", {-2.2f, 0.0f, 16.72f}, -kPi * 0.5f, false, true);
    add_door(2, "Pintu Lab Kimia", {2.2f, 0.0f, 7.22f}, -kPi * 0.5f, false, true);
    add_door(3, "Pintu Panel Daya", {2.2f, 0.0f, 15.72f}, -kPi * 0.5f, false, true);
    add_door(4, "Pintu Keamanan Basement", {-0.78f, 0.0f, 22.0f}, 0.0f, true, false);
    add_door(5, "Pintu Ruang Kerja Jee", {-3.0f, 0.0f, -2.28f}, -kPi * 0.5f, false, true);

    // 5. INTERACTABLES
    // Doors
    interactables.push_back({0, InteractType::Door, 0, {-2.2f, 1.15f, 8.0f}, 2.3f, "Buka/Tutup Pintu Kontrol"});
    interactables.push_back({1, InteractType::Door, 1, {-2.2f, 1.15f, 17.5f}, 2.3f, "Buka/Tutup Ruang Isolasi"});
    interactables.push_back({2, InteractType::Door, 2, {2.2f, 1.15f, 8.0f}, 2.3f, "Buka/Tutup Lab Kimia"});
    interactables.push_back({3, InteractType::Door, 3, {2.2f, 1.15f, 16.5f}, 2.3f, "Buka/Tutup Ruang Daya"});
    interactables.push_back({4, InteractType::Door, 4, {0.0f, 1.15f, 22.0f}, 2.3f, "Pintu Keamanan Basement"});
    interactables.push_back({5, InteractType::Door, 5, {-3.0f, 1.15f, -1.5f}, 2.3f, "Buka/Tutup Ruang Kerja"});

    // Terminals, Breaker, Switches, Documents, Reagents, Basement Core
    interactables.push_back({10, InteractType::RedQueenTerminal, 0, {-7.0f, 1.25f, 8.0f}, 2.5f, "Akses Terminal Red Queen"});
    interactables.push_back({11, InteractType::ExperimentBench, 0, {6.9f, 1.15f, 8.0f}, 2.5f, "Gunakan Meja Sintesis Kimia"});
    interactables.push_back({12, InteractType::PowerBreaker, 0, {8.7f, 1.45f, 16.5f}, 2.5f, "Pulihkan Saklar Daya Utama"});

    interactables.push_back({20, InteractType::Document, 0, {-2.15f, 0.95f, -3.35f}, 2.2f, "Baca Transkrip Telepon Misterius"});
    interactables.push_back({21, InteractType::Document, 1, {-4.0f, 0.90f, 14.5f}, 2.2f, "Baca Catatan Transfer Neural Sintya"});
    interactables.push_back({22, InteractType::Document, 2, {-7.0f, 0.95f, -3.0f}, 2.2f, "Baca Jurnal Terakhir Jee & Kartu Akses"});

    interactables.push_back({30, InteractType::ReagentItem, 0, {9.0f, 1.0f, 5.2f}, 2.2f, "Ambil Neuro-Sedative (x2)"});
    interactables.push_back({31, InteractType::ReagentItem, 1, {9.0f, 1.0f, 10.8f}, 2.2f, "Ambil Cryo-Buffer (x2)"});
    interactables.push_back({32, InteractType::ReagentItem, 2, {-8.7f, 1.0f, 8.0f}, 2.2f, "Ambil Synaptic Catalyst (x1)"});

    interactables.push_back({40, InteractType::LightSwitch, 1, {-1.95f, 1.35f, 2.5f}, 2.0f, "Saklar Lampu Koridor Utama"});
    interactables.push_back({50, InteractType::BasementCore, 0, {0.0f, 1.4f, 29.2f}, 2.8f, "Aktifkan Inti Stabilisasi Sintya"});

    // 6. ZONE LIGHTS (Cold horror lighting)
    zoneLights.push_back({0, {0.0f, 2.85f, -2.5f}, {0.72f, 0.78f, 0.85f}, 11.0f, true, 0.0f});   // Entry
    zoneLights.push_back({1, {0.0f, 2.85f, 9.0f}, {0.58f, 0.72f, 0.82f}, 13.0f, true, 1.3f});    // Corridor S
    zoneLights.push_back({1, {0.0f, 2.85f, 18.0f}, {0.55f, 0.68f, 0.78f}, 12.0f, true, 2.9f});   // Corridor N
    zoneLights.push_back({2, {-6.2f, 2.85f, 8.0f}, {0.32f, 0.78f, 0.95f}, 11.0f, true, 0.7f});   // Control Cyan
    zoneLights.push_back({3, {6.2f, 2.85f, 8.0f}, {0.70f, 0.88f, 0.82f}, 11.0f, true, 2.1f});    // Chemistry
    zoneLights.push_back({4, {-6.2f, 2.85f, 17.5f}, {0.42f, 0.56f, 0.72f}, 12.0f, true, 3.7f});  // Morgue Cold
    zoneLights.push_back({5, {6.2f, 2.85f, 16.5f}, {0.95f, 0.42f, 0.28f}, 10.5f, true, 4.4f});   // Breaker Amber/Red
    zoneLights.push_back({6, {-6.2f, 2.85f, -1.5f}, {0.85f, 0.72f, 0.55f}, 10.0f, true, 1.8f});  // Study Warm
    zoneLights.push_back({8, {0.0f, 2.85f, 28.5f}, {0.35f, 0.85f, 0.92f}, 12.0f, true, 5.1f});   // Basement

    // 7. WAYPOINT GRAPH (for Sintya AI obstacle-free navigation across corridors/doorways)
    navGraph = {
        /*0 Entry*/          {{0.0f, 0.0f, -2.5f}, {1, 2}},
        /*1 Study*/          {{-5.2f, 0.0f, -1.5f}, {0}},
        /*2 Corr South*/     {{0.0f, 0.0f, 2.8f}, {0, 3}},
        /*3 Corr Mid*/       {{0.0f, 0.0f, 8.0f}, {2, 4, 5, 6}},
        /*4 Control Room*/   {{-5.0f, 0.0f, 8.0f}, {3}},
        /*5 Compound Lab*/   {{4.8f, 0.0f, 8.0f}, {3}},
        /*6 Corr North*/     {{0.0f, 0.0f, 17.0f}, {3, 7, 8, 9}},
        /*7 Morgue Entry*/   {{-4.6f, 0.0f, 17.5f}, {6, 10}},
        /*8 Power Room*/     {{5.2f, 0.0f, 16.5f}, {6}},
        /*9 Basement*/       {{0.0f, 0.0f, 24.5f}, {6}},
        /*10 Morgue Center*/ {{-7.2f, 0.0f, 16.2f}, {7}},
    };
}

void LabWorld::update_doors(float dt) {
    for (auto& d : doors) {
        float target = d.isOpen ? d.openYaw : 0.0f;
        float diff = target - d.currentYaw;
        float step = std::clamp(diff * 5.5f * dt, -3.5f * dt, 3.5f * dt);
        if (std::fabs(diff) < 0.01f) {
            d.currentYaw = target;
        } else {
            d.currentYaw += step;
        }
    }
}

Vec3 LabWorld::move_capsule(Vec3 pos, Vec3 delta, float radius, float height) const {
    auto collides = [&](const Vec3& p) -> bool {
        for (const auto& box : staticColliders) {
            if (box.overlaps_xz_circle(p.x, p.z, radius, p.y + 0.05f, p.y + height)) {
                return true;
            }
        }
        for (const auto& door : doors) {
            if (door.currentYaw > 0.85f) continue; // sufficiently open to pass
            if (door.world_aabb().overlaps_xz_circle(p.x, p.z, radius, p.y + 0.05f, p.y + height)) {
                return true;
            }
        }
        return false;
    };

    // Sub-step sweep (max 6cm per substep) so fast movement or thin doors cannot tunnel
    float dist = length(delta);
    int steps = std::max(1, static_cast<int>(std::ceil(dist / 0.06f)));
    Vec3 step = delta * (1.0f / static_cast<float>(steps));

    Vec3 next = pos;
    for (int s = 0; s < steps; ++s) {
        Vec3 tryX = {next.x + step.x, next.y, next.z};
        if (!collides(tryX)) next.x = tryX.x;

        Vec3 tryZ = {next.x, next.y, next.z + step.z};
        if (!collides(tryZ)) next.z = tryZ.z;
    }

    return next;
}

bool LabWorld::raycast_blocked(const Vec3& from, const Vec3& to) const {
    Vec3 diff = to - from;
    float dist = length(diff);
    if (dist < 0.05f) return false;
    Vec3 dir = diff * (1.0f / dist);

    float tHit = 0.0f;
    for (const auto& box : staticColliders) {
        if (box.ray_intersect(from, dir, dist - 0.05f, tHit)) {
            return true;
        }
    }
    for (const auto& d : doors) {
        if (!d.isOpen && d.currentYaw < 0.5f) {
            if (d.world_aabb().ray_intersect(from, dir, dist - 0.05f, tHit)) {
                return true;
            }
        }
    }
    return false;
}

const Interactable* LabWorld::find_best_interactable(
    const Vec3& eyePos,
    const Vec3& eyeForward,
    float maxRange) const
{
    const Interactable* best = nullptr;
    float bestScore = -1.0f;
    Vec3 fwd = normalize(eyeForward);

    for (const auto& it : interactables) {
        if (it.consumed) continue;
        Vec3 toObj = it.position - eyePos;
        float dist = length(toObj);
        if (dist > std::min(maxRange, it.radius + 1.1f) || dist < 0.1f) continue;

        Vec3 dir = toObj * (1.0f / dist);
        float alignment = dot(fwd, dir);
        if (alignment < 0.68f) continue; // ~47 deg cone

        // Ensure no solid wall blocks interaction through walls
        if (raycast_blocked(eyePos, it.position)) continue;

        float score = alignment * 2.0f - dist * 0.25f;
        if (score > bestScore) {
            bestScore = score;
            best = &it;
        }
    }
    return best;
}

const Interactable* LabWorld::find_interactable_by_id(int32_t id) const {
    for (const auto& it : interactables) {
        if (it.id == id) return &it;
    }
    return nullptr;
}

int LabWorld::nearest_waypoint(const Vec3& p) const {
    int best = 0;
    float bestD = 1e9f;
    for (size_t i = 0; i < navGraph.size(); ++i) {
        float d = distance(p, navGraph[i].pos);
        if (d < bestD) {
            bestD = d;
            best = static_cast<int>(i);
        }
    }
    return best;
}

Vec3 LabWorld::next_waypoint_toward(const Vec3& from, const Vec3& to) const {
    if (!raycast_blocked({from.x, 1.0f, from.z}, {to.x, 1.0f, to.z})) {
        return to;
    }
    int start = nearest_waypoint(from);
    int goal = nearest_waypoint(to);
    if (start == goal || navGraph.empty()) return to;

    int n = static_cast<int>(navGraph.size());
    std::vector<int> parent(n, -1);
    std::vector<bool> vis(n, false);
    std::queue<int> q;
    q.push(start);
    vis[start] = true;

    while (!q.empty()) {
        int cur = q.front();
        q.pop();
        if (cur == goal) break;
        for (int nb : navGraph[cur].neighbors) {
            if (!vis[nb]) {
                vis[nb] = true;
                parent[nb] = cur;
                q.push(nb);
            }
        }
    }

    if (!vis[goal]) return navGraph[start].pos;

    int step = goal;
    while (parent[step] != -1 && parent[step] != start) {
        step = parent[step];
    }
    if (distance(from, navGraph[start].pos) > 0.75f) {
        return navGraph[start].pos;
    }
    return navGraph[step].pos;
}

} // namespace rq
