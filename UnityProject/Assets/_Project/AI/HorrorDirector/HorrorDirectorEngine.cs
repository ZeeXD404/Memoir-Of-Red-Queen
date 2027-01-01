using System;
using System.Collections.Generic;
using UnityEngine;

namespace RedQueen.AI.HorrorDirector
{
    public struct HorrorContextSnapshot
    {
        public float elapsedTimeSeconds;
        public float sintyaStability;
        public float sintyaAgitation;
        public float distanceToSintya;
        public float zoneLuminance;
        public bool isPowerStable;
        public int storyStage;
    }

    public sealed class HorrorDirectorEngine
    {
        private const float GlobalCooldownSeconds = 18f;
        private readonly Dictionary<string, float> _lastTriggeredAt = new Dictionary<string, float>();
        private readonly Dictionary<string, Queue<float>> _hourlyTimestamps = new Dictionary<string, Queue<float>>();
        private readonly List<string> _recentOrder = new List<string>(8);
        private float _lastGlobalEventAt = -999f;

        public float LastGlobalEventAt => _lastGlobalEventAt;

        public string SelectBestAnomaly(IReadOnlyList<AnomalyRuleSpec> rules, in HorrorContextSnapshot ctx, out float winningScore)
        {
            winningScore = 0f;
            if (rules == null || rules.Count == 0)
            {
                return null;
            }

            if (ctx.elapsedTimeSeconds - _lastGlobalEventAt < GlobalCooldownSeconds)
            {
                return null;
            }

            string bestId = null;
            float bestScore = 0f;

            for (int i = 0; i < rules.Count; i++)
            {
                AnomalyRuleSpec rule = rules[i];
                if (rule == null || string.IsNullOrEmpty(rule.eventId)) continue;
                if (!IsEligible(rule, in ctx)) continue;

                float score = ComputePriorityScore(rule, in ctx);
                if (score > bestScore)
                {
                    bestScore = score;
                    bestId = rule.eventId;
                }
            }

            if (!string.IsNullOrEmpty(bestId))
            {
                winningScore = bestScore;
                RecordTrigger(bestId, ctx.elapsedTimeSeconds);
            }

            return bestId;
        }

        public bool IsEligible(AnomalyRuleSpec rule, in HorrorContextSnapshot ctx)
        {
            if (ctx.storyStage < rule.minStoryStage) return false;
            if (ctx.sintyaStability > rule.maxSintyaStabilityAllowed) return false;
            if (ctx.distanceToSintya < rule.minDistanceMeters || ctx.distanceToSintya > rule.maxDistanceMeters) return false;
            if (rule.requiresUnlitOrLowPower && ctx.zoneLuminance > 0.45f && ctx.isPowerStable) return false;

            if (_lastTriggeredAt.TryGetValue(rule.eventId, out float lastAt))
            {
                if (ctx.elapsedTimeSeconds - lastAt < rule.cooldownSeconds)
                {
                    return false;
                }
            }

            if (_hourlyTimestamps.TryGetValue(rule.eventId, out Queue<float> history))
            {
                PruneOlderThanHour(history, ctx.elapsedTimeSeconds);
                if (history.Count >= rule.maxHourlyOccurrences)
                {
                    return false;
                }
            }

            // Anti-repetition: forbid triggering the exact same event twice in a row when other rules exist
            if (_recentOrder.Count > 0 && _recentOrder[_recentOrder.Count - 1] == rule.eventId)
            {
                return false;
            }

            return true;
        }

        private float ComputePriorityScore(AnomalyRuleSpec rule, in HorrorContextSnapshot ctx)
        {
            float instabilityDrive = 0.5f + (1f - ctx.sintyaStability) * 0.85f + ctx.sintyaAgitation * 0.65f;
            float repetitionPenalty = 1.0f;
            for (int i = 0; i < _recentOrder.Count; i++)
            {
                if (_recentOrder[i] == rule.eventId)
                {
                    repetitionPenalty *= 0.55f;
                }
            }
            return rule.basePriority * instabilityDrive * repetitionPenalty;
        }

        private void RecordTrigger(string eventId, float now)
        {
            _lastGlobalEventAt = now;
            _lastTriggeredAt[eventId] = now;

            if (!_hourlyTimestamps.TryGetValue(eventId, out Queue<float> history))
            {
                history = new Queue<float>(8);
                _hourlyTimestamps[eventId] = history;
            }
            PruneOlderThanHour(history, now);
            history.Enqueue(now);

            _recentOrder.Add(eventId);
            if (_recentOrder.Count > 5)
            {
                _recentOrder.RemoveAt(0);
            }
        }

        private static void PruneOlderThanHour(Queue<float> queue, float now)
        {
            while (queue.Count > 0 && now - queue.Peek() > 3600f)
            {
                queue.Dequeue();
            }
        }
    }
}
