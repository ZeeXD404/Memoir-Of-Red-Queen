#include "../include/redqueen_abi.h"
#include <algorithm>

extern "C" {

RQ_EXPORT int32_t rq_director_select(
    RQDirectorRule* rules,
    int32_t ruleCount,
    RQDirectorContext* ctx,
    float* outScore)
{
    if (outScore) *outScore = 0.0f;
    if (!rules || ruleCount <= 0 || !ctx) return -1;

    constexpr float kGlobalCooldown = 18.0f;
    if (ctx->elapsedSeconds - ctx->lastGlobalEventAt < kGlobalCooldown) {
        return -1;
    }

    int32_t bestIdx = -1;
    float bestScore = 0.0f;

    for (int32_t i = 0; i < ruleCount; ++i) {
        const RQDirectorRule& r = rules[i];
        if (ctx->sintyaStability > r.maxStabilityAllowed) continue;
        if (ctx->distanceToSintya < r.minDistanceMeters || ctx->distanceToSintya > r.maxDistanceMeters) continue;
        if (r.lastTriggeredAt >= 0.0f && (ctx->elapsedSeconds - r.lastTriggeredAt) < r.cooldownSeconds) continue;
        if (r.hourlyCount >= r.maxHourlyOccurrences) continue;
        if (r.ruleId == ctx->lastChosenRuleId && ruleCount > 1) continue;

        const float drive = 0.5f + (1.0f - ctx->sintyaStability) * 0.85f + ctx->sintyaAgitation * 0.65f;
        const float score = r.basePriority * drive;
        if (score > bestScore) {
            bestScore = score;
            bestIdx = i;
        }
    }

    if (bestIdx >= 0) {
        rules[bestIdx].lastTriggeredAt = ctx->elapsedSeconds;
        rules[bestIdx].hourlyCount++;
        ctx->lastGlobalEventAt = ctx->elapsedSeconds;
        ctx->lastChosenRuleId = rules[bestIdx].ruleId;
        if (outScore) *outScore = bestScore;
        return rules[bestIdx].ruleId;
    }

    return -1;
}

RQ_EXPORT int32_t rq_evaluate_ending(
    float sintyaStability,
    float redQueenCoherence,
    int32_t docsCount,
    int32_t traumaFailures,
    int32_t basementUnlocked)
{
    if (sintyaStability >= 0.85f && redQueenCoherence >= 0.70f && basementUnlocked && docsCount >= 1) {
        return 0; // True Stabilization
    }
    if (sintyaStability <= 0.35f || traumaFailures >= 3) {
        return 2; // Obsession Consumed
    }
    return 1; // Fragmented Awakening
}

} // extern "C"
