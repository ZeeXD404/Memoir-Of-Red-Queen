using System;
using UnityEngine;

namespace RedQueen.AI.Perception
{
    public static class PerceptionMath
    {
        public static float EvaluateAcousticSalience(Vector3 origin, Vector3 listenerPos, float loudnessDb, float radiusMeters)
        {
            if (radiusMeters <= 0.01f || loudnessDb <= 10f)
            {
                return 0f;
            }

            float distance = Vector3.Distance(origin, listenerPos);
            if (distance > radiusMeters)
            {
                return 0f;
            }

            float normalizedDistance = distance / radiusMeters;
            float distanceFactor = Mathf.Pow(1f - normalizedDistance, 1.5f);
            float loudnessFactor = Mathf.Clamp01((loudnessDb - 15f) / 70f);
            return Mathf.Clamp01(distanceFactor * loudnessFactor);
        }

        public static float EvaluateVisualConfidence(
            Vector3 eyePosition,
            Vector3 eyeForward,
            Vector3 targetPosition,
            float maxRangeMeters,
            float halfFovDegrees,
            float targetLightExposure,
            bool hasLineOfSight)
        {
            if (!hasLineOfSight || maxRangeMeters <= 0.1f)
            {
                return 0f;
            }

            Vector3 toTarget = targetPosition - eyePosition;
            float dist = toTarget.magnitude;
            if (dist > maxRangeMeters || dist < 0.001f)
            {
                return 0f;
            }

            Vector3 dir = toTarget / dist;
            float angle = Vector3.Angle(eyeForward, dir);
            if (angle > halfFovDegrees)
            {
                return 0f;
            }

            float distanceFalloff = 1f - Mathf.Clamp01(dist / maxRangeMeters);
            float angleFalloff = 1f - Mathf.Clamp01(angle / Math.Max(1f, halfFovDegrees)) * 0.45f;
            float lightFactor = Mathf.Clamp(targetLightExposure, 0.15f, 1.25f);
            return Mathf.Clamp01(distanceFalloff * angleFalloff * lightFactor);
        }
    }
}
