using System;
using UnityEngine;

namespace RedQueen.AI.SintyaAI
{
    [Serializable]
    public sealed class SintyaMemoryModel
    {
        public float Stability { get; set; } = 0.72f;
        public float Agitation { get; set; } = 0.18f;
        public float Suspicion { get; set; } = 0.0f;
        public Vector3 LastConfirmedTargetPosition { get; set; }
        public Vector3 CurrentInvestigationPoint { get; set; }
        public bool HasPendingInvestigation { get; set; }
        public float StateTimer { get; set; }
        public float AttackCooldownRemaining { get; set; }
        public float RelocationCooldownRemaining { get; set; }
        public float LaughCooldownRemaining { get; set; }
        public int FailedExperimentTraumaCount { get; set; }

        public void ApplyStabilityDelta(float stabilityDelta, float agitationDelta)
        {
            Stability = Mathf.Clamp01(Stability + stabilityDelta);
            Agitation = Mathf.Clamp01(Agitation + agitationDelta);
            if (stabilityDelta < -0.05f)
            {
                FailedExperimentTraumaCount++;
            }
        }
    }
}
