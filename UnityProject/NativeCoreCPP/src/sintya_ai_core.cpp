#include "../include/redqueen_abi.h"
#include <algorithm>
#include <cmath>

namespace {

enum SintyaState {
    Dormant = 0,
    Resting = 1,
    Awakening = 2,
    Wandering = 3,
    Investigating = 4,
    Following = 5,
    Aggressive = 6,
    Pursuing = 7,
    Attacking = 8,
    Stabilized = 9
};

constexpr float kAttackRange = 1.85f;
constexpr float kAttackCooldown = 2.4f;
constexpr float kRelocationCooldown = 28.0f;
constexpr float kLaughCooldown = 14.0f;

float vec3_dist(RQVec3 a, RQVec3 b) {
    float dx = a.x - b.x;
    float dy = a.y - b.y;
    float dz = a.z - b.z;
    return std::sqrt(dx * dx + dy * dy + dz * dz);
}

float resolve_speed(int32_t state) {
    switch (state) {
        case Wandering: return 1.35f;
        case Investigating: return 2.15f;
        case Following: return 2.45f;
        case Pursuing: return 4.35f;
        default: return 0.0f;
    }
}

bool should_move(int32_t state) {
    return state == Wandering || state == Investigating || state == Following || state == Pursuing;
}

} // namespace

extern "C" {

RQ_EXPORT float rq_perception_acoustic(RQVec3 origin, RQVec3 listener, float loudnessDb, float radiusMeters) {
    if (radiusMeters <= 0.01f || loudnessDb <= 10.0f) return 0.0f;
    const float dist = vec3_dist(origin, listener);
    if (dist > radiusMeters) return 0.0f;
    const float normDist = dist / radiusMeters;
    const float distFactor = std::pow(1.0f - normDist, 1.5f);
    const float loudFactor = std::clamp((loudnessDb - 15.0f) / 70.0f, 0.0f, 1.0f);
    return std::clamp(distFactor * loudFactor, 0.0f, 1.0f);
}

RQ_EXPORT float rq_perception_visual(
    RQVec3 eyePos,
    RQVec3 eyeForward,
    RQVec3 targetPos,
    float maxRangeMeters,
    float halfFovDegrees,
    float lightExposure,
    int32_t hasLineOfSight)
{
    if (!hasLineOfSight || maxRangeMeters <= 0.1f) return 0.0f;
    const float dx = targetPos.x - eyePos.x;
    const float dy = targetPos.y - eyePos.y;
    const float dz = targetPos.z - eyePos.z;
    const float dist = std::sqrt(dx * dx + dy * dy + dz * dz);
    if (dist > maxRangeMeters || dist < 0.001f) return 0.0f;

    const float fLen = std::sqrt(eyeForward.x * eyeForward.x + eyeForward.y * eyeForward.y + eyeForward.z * eyeForward.z);
    if (fLen < 1e-5f) return 0.0f;

    const float cosAngle = std::clamp(
        (dx * eyeForward.x + dy * eyeForward.y + dz * eyeForward.z) / (dist * fLen),
        -1.0f, 1.0f);
    const float angleDeg = std::acos(cosAngle) * (180.0f / 3.1415926535f);
    if (angleDeg > halfFovDegrees) return 0.0f;

    const float distFalloff = 1.0f - std::clamp(dist / maxRangeMeters, 0.0f, 1.0f);
    const float angleFalloff = 1.0f - std::clamp(angleDeg / std::max(1.0f, halfFovDegrees), 0.0f, 1.0f) * 0.45f;
    const float lightFactor = std::clamp(lightExposure, 0.15f, 1.25f);
    return std::clamp(distFalloff * angleFalloff * lightFactor, 0.0f, 1.0f);
}

RQ_EXPORT void rq_sintya_init(RQSintyaMemory* mem) {
    if (!mem) return;
    *mem = RQSintyaMemory{};
    mem->currentState = Dormant;
    mem->stability = 0.72f;
    mem->agitation = 0.18f;
}

RQ_EXPORT RQSintyaDecision rq_sintya_tick(RQSintyaMemory* mem, const RQSintyaInput* input) {
    RQSintyaDecision out{};
    if (!mem || !input) return out;

    const float dt = std::max(0.0f, input->deltaTime);
    mem->stateTimer += dt;
    mem->attackCooldown = std::max(0.0f, mem->attackCooldown - dt);
    mem->relocationCooldown = std::max(0.0f, mem->relocationCooldown - dt);
    mem->laughCooldown = std::max(0.0f, mem->laughCooldown - dt);

    const float visConf = rq_perception_visual(
        input->sintyaPos, input->sintyaForward, input->playerPos,
        22.0f, 58.0f, input->targetLightExposure, input->hasLineOfSight);
    const bool canSee = visConf >= 0.14f;
    const float distToPlayer = vec3_dist(input->sintyaPos, input->playerPos);

    if (canSee) {
        mem->suspicion = std::clamp(mem->suspicion + (0.45f + visConf * 0.65f) * dt, 0.0f, 1.0f);
        mem->lastConfirmedPos = input->playerPos;
        mem->investigationPoint = input->playerPos;
        mem->hasPendingInvestigation = 1;
    } else if (input->heardIntensity > 0.12f) {
        mem->suspicion = std::clamp(mem->suspicion + input->heardIntensity * 0.35f * dt, 0.0f, 1.0f);
        mem->investigationPoint = input->lastHeardPos;
        mem->hasPendingInvestigation = 1;
    } else {
        const float decay = mem->stability > 0.65f ? 0.14f : 0.06f;
        mem->suspicion = std::max(0.0f, mem->suspicion - decay * dt);
    }

    const int32_t prev = mem->currentState;
    int32_t next = prev;
    const bool hostile = mem->agitation >= 0.68f || mem->stability <= 0.32f;

    if (mem->stability >= 0.90f && mem->agitation <= 0.15f) {
        next = Stabilized;
    } else if (prev == Stabilized && mem->stability >= 0.78f && mem->agitation < 0.30f) {
        next = Stabilized;
    } else if (canSee && distToPlayer <= kAttackRange && (hostile || mem->suspicion >= 0.75f)) {
        next = Attacking;
    } else if (prev == Attacking) {
        next = (mem->stateTimer < 1.1f) ? Attacking : Pursuing;
    } else {
        switch (prev) {
            case Dormant:
                if (mem->suspicion >= 0.22f || mem->agitation >= 0.32f || distToPlayer < 4.5f) next = Resting;
                break;
            case Resting:
                if (mem->suspicion >= 0.35f || mem->agitation >= 0.45f) next = Awakening;
                else if (mem->stability > 0.80f && mem->stateTimer > 12.0f) next = Dormant;
                break;
            case Awakening:
                if (mem->stateTimer >= 2.2f) {
                    if (hostile && canSee) next = Pursuing;
                    else if (mem->hasPendingInvestigation) next = Investigating;
                    else next = Wandering;
                }
                break;
            case Wandering:
                if (hostile && canSee) next = Aggressive;
                else if (mem->hasPendingInvestigation && mem->suspicion >= 0.30f) next = Investigating;
                else if (mem->stability < 0.60f && mem->stateTimer > 18.0f) next = Following;
                break;
            case Investigating:
                if (hostile && canSee) next = Pursuing;
                else if (canSee && mem->suspicion >= 0.50f) next = Following;
                else if (mem->stateTimer > 10.0f && mem->suspicion < 0.15f) {
                    mem->hasPendingInvestigation = 0;
                    next = Wandering;
                }
                break;
            case Following:
                if (hostile && (canSee || mem->suspicion >= 0.65f)) next = Aggressive;
                else if (!canSee && mem->suspicion < 0.18f && mem->stateTimer > 12.0f) next = Wandering;
                break;
            case Aggressive:
                if (mem->stateTimer >= 1.6f) next = Pursuing;
                break;
            case Pursuing:
                if (canSee && distToPlayer <= kAttackRange) next = Attacking;
                else if (!canSee && mem->suspicion < 0.20f && mem->stateTimer > 14.0f) next = Investigating;
                break;
            case Stabilized:
                next = Resting;
                break;
            default:
                next = Wandering;
                break;
        }
    }

    if (next != prev) {
        mem->currentState = next;
        mem->stateTimer = 0.0f;
        out.stateChanged = 1;
    }

    if (next == Attacking && mem->attackCooldown <= 0.0f && distToPlayer <= kAttackRange) {
        out.triggerAttack = 1;
        mem->attackCooldown = kAttackCooldown;
    }

    if (next == Wandering && !input->isObservedByCamera && !canSee &&
        mem->relocationCooldown <= 0.0f && mem->stability < 0.65f && mem->stateTimer > 9.0f) {
        out.triggerUnobservedRelocation = 1;
        mem->relocationCooldown = kRelocationCooldown;
    }

    if ((next == Awakening || next == Wandering || next == Following) &&
        mem->agitation > 0.35f && mem->laughCooldown <= 0.0f) {
        out.isLaughing = 1;
        mem->laughCooldown = kLaughCooldown;
    }

    out.nextState = next;
    out.shouldMove = should_move(next) ? 1 : 0;
    out.desiredSpeed = resolve_speed(next);
    out.visualConfidence = visConf;

    if (next == Pursuing || next == Following) {
        out.destination = canSee ? input->playerPos : mem->lastConfirmedPos;
    } else if (next == Investigating) {
        out.destination = mem->investigationPoint;
    }

    return out;
}

} // extern "C"
