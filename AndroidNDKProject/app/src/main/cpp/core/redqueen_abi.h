#ifndef REDQUEEN_ABI_H
#define REDQUEEN_ABI_H

#include <stdint.h>

#ifdef _WIN32
  #define RQ_EXPORT __declspec(dllexport)
#else
  #define RQ_EXPORT __attribute__((visibility("default")))
#endif

#ifdef __cplusplus
extern "C" {
#endif

typedef struct RQVec3 {
    float x;
    float y;
    float z;
} RQVec3;

typedef struct RQNeuralState {
    float activations[16];
    float temperatureCelsius;
    float coherence;
    float signalNoiseFloor;
    int32_t iterationCount;
} RQNeuralState;

typedef struct RQNeuralStepResult {
    float coherence;
    float normalizedThermalLoad;
    float signalToNoiseRatio;
    float stabilityDelta;
    float agitationDelta;
    int32_t overloadOccurred;
} RQNeuralStepResult;

typedef struct RQCompoundRequest {
    int32_t neuroSedativeUnits;
    int32_t cryoBufferUnits;
    int32_t synapticCatalystUnits;
    float chamberTempCelsius;
    int32_t isPowerStable;
} RQCompoundRequest;

typedef struct RQCompoundResult {
    int32_t outcomeCode; /* 0=Missing, 1=NoPower, 2=Optimal, 3=Suboptimal, 4=ExothermicFail */
    float ratioError;
    float peakTempCelsius;
    float yieldFraction;
    float stabilityDelta;
    float agitationDelta;
} RQCompoundResult;

typedef struct RQSintyaInput {
    float deltaTime;
    RQVec3 sintyaPos;
    RQVec3 sintyaForward;
    RQVec3 playerPos;
    RQVec3 lastHeardPos;
    float heardIntensity;
    float targetLightExposure;
    int32_t hasLineOfSight;
    int32_t isObservedByCamera;
} RQSintyaInput;

typedef struct RQSintyaMemory {
    int32_t currentState;
    float stability;
    float agitation;
    float suspicion;
    RQVec3 lastConfirmedPos;
    RQVec3 investigationPoint;
    int32_t hasPendingInvestigation;
    float stateTimer;
    float attackCooldown;
    float relocationCooldown;
    float laughCooldown;
} RQSintyaMemory;

typedef struct RQSintyaDecision {
    int32_t nextState;
    int32_t stateChanged;
    int32_t shouldMove;
    float desiredSpeed;
    RQVec3 destination;
    int32_t triggerAttack;
    int32_t triggerUnobservedRelocation;
    int32_t isLaughing;
    float visualConfidence;
} RQSintyaDecision;

typedef struct RQLocomotionStep {
    float walkSpeed;
    float sprintSpeed;
    float crouchSpeed;
    float maxStamina;
    float drainPerSec;
    float recoverPerSec;
    float resumeThreshold;
} RQLocomotionStep;

RQ_EXPORT void rq_neural_init(RQNeuralState* state);
RQ_EXPORT RQNeuralStepResult rq_neural_step(
    RQNeuralState* state,
    float targetSyncRate,
    float dampingFilter,
    int32_t isGridStable,
    float dtSeconds);

RQ_EXPORT RQCompoundResult rq_compound_evaluate(const RQCompoundRequest* req);

RQ_EXPORT float rq_perception_acoustic(
    RQVec3 origin,
    RQVec3 listener,
    float loudnessDb,
    float radiusMeters);

RQ_EXPORT float rq_perception_visual(
    RQVec3 eyePos,
    RQVec3 eyeForward,
    RQVec3 targetPos,
    float maxRangeMeters,
    float halfFovDegrees,
    float lightExposure,
    int32_t hasLineOfSight);

RQ_EXPORT void rq_sintya_init(RQSintyaMemory* mem);
RQ_EXPORT RQSintyaDecision rq_sintya_tick(RQSintyaMemory* mem, const RQSintyaInput* input);

RQ_EXPORT float rq_locomotion_noise_db(int32_t stance, float speedMetersPerSec);

typedef struct RQDirectorRule {
    int32_t ruleId;
    float basePriority;
    float cooldownSeconds;
    int32_t maxHourlyOccurrences;
    float minDistanceMeters;
    float maxDistanceMeters;
    float maxStabilityAllowed;
    float lastTriggeredAt;
    int32_t hourlyCount;
} RQDirectorRule;

typedef struct RQDirectorContext {
    float elapsedSeconds;
    float lastGlobalEventAt;
    int32_t lastChosenRuleId;
    float sintyaStability;
    float sintyaAgitation;
    float distanceToSintya;
} RQDirectorContext;

RQ_EXPORT int32_t rq_director_select(
    RQDirectorRule* rules,
    int32_t ruleCount,
    RQDirectorContext* ctx,
    float* outScore);

RQ_EXPORT int32_t rq_evaluate_ending(
    float sintyaStability,
    float redQueenCoherence,
    int32_t docsCount,
    int32_t traumaFailures,
    int32_t basementUnlocked);

#ifdef __cplusplus
}
#endif

#endif
