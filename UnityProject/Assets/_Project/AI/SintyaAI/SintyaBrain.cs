using System;
using UnityEngine;
using RedQueen.Systems.Core;

namespace RedQueen.AI.SintyaAI
{
    public struct SintyaBrainInput
    {
        public float deltaTime;
        public bool canSeePlayer;
        public float visualConfidence;
        public float heardIntensity;
        public Vector3 perceivedPosition;
        public float distanceToPlayer;
        public bool isObservedByPlayerCamera;
    }

    public struct SintyaBrainDecision
    {
        public SintyaBehavioralState state;
        public bool stateChanged;
        public SintyaBehavioralState previousState;
        public bool shouldMove;
        public float desiredMoveSpeed;
        public Vector3 targetDestination;
        public bool triggerAttackSwing;
        public bool triggerUnobservedRelocation;
        public bool isLaughing;
    }

    public sealed class SintyaBrain
    {
        private const float AttackRangeMeters = 1.85f;
        private const float AttackCooldownSeconds = 2.4f;
        private const float RelocationCooldownSeconds = 28f;

        public SintyaBehavioralState CurrentState { get; private set; } = SintyaBehavioralState.Dormant;
        public SintyaMemoryModel Memory { get; } = new SintyaMemoryModel();

        public void ForceState(SintyaBehavioralState state)
        {
            CurrentState = state;
            Memory.StateTimer = 0f;
        }

        public SintyaBrainDecision Tick(in SintyaBrainInput input)
        {
            float dt = Mathf.Max(0f, input.deltaTime);
            Memory.StateTimer += dt;
            Memory.AttackCooldownRemaining = Mathf.Max(0f, Memory.AttackCooldownRemaining - dt);
            Memory.RelocationCooldownRemaining = Mathf.Max(0f, Memory.RelocationCooldownRemaining - dt);
            Memory.LaughCooldownRemaining = Mathf.Max(0f, Memory.LaughCooldownRemaining - dt);

            UpdatePerceptionDrivers(in input, dt);

            SintyaBehavioralState previous = CurrentState;
            SintyaBehavioralState next = EvaluateNextState(in input);

            bool changed = next != previous;
            if (changed)
            {
                CurrentState = next;
                Memory.StateTimer = 0f;
            }

            bool triggerAttack = false;
            if (CurrentState == SintyaBehavioralState.Attacking && Memory.AttackCooldownRemaining <= 0f && input.distanceToPlayer <= AttackRangeMeters)
            {
                triggerAttack = true;
                Memory.AttackCooldownRemaining = AttackCooldownSeconds;
            }

            bool triggerRelocate = false;
            if (CurrentState == SintyaBehavioralState.Wandering &&
                !input.isObservedByPlayerCamera &&
                !input.canSeePlayer &&
                Memory.RelocationCooldownRemaining <= 0f &&
                Memory.Stability < 0.65f &&
                Memory.StateTimer > 9f)
            {
                triggerRelocate = true;
                Memory.RelocationCooldownRemaining = RelocationCooldownSeconds;
            }

            bool laughing = false;
            if ((CurrentState == SintyaBehavioralState.Awakening ||
                 CurrentState == SintyaBehavioralState.Wandering ||
                 CurrentState == SintyaBehavioralState.Following) &&
                Memory.Agitation > 0.35f &&
                Memory.LaughCooldownRemaining <= 0f)
            {
                laughing = true;
                Memory.LaughCooldownRemaining = 14f;
            }

            return new SintyaBrainDecision
            {
                state = CurrentState,
                stateChanged = changed,
                previousState = previous,
                shouldMove = ShouldMoveInState(CurrentState),
                desiredMoveSpeed = ResolveSpeedForState(CurrentState),
                targetDestination = ResolveDestination(in input),
                triggerAttackSwing = triggerAttack,
                triggerUnobservedRelocation = triggerRelocate,
                isLaughing = laughing
            };
        }

        private void UpdatePerceptionDrivers(in SintyaBrainInput input, float dt)
        {
            if (input.canSeePlayer)
            {
                Memory.Suspicion = Mathf.Clamp01(Memory.Suspicion + (0.45f + input.visualConfidence * 0.65f) * dt);
                Memory.LastConfirmedTargetPosition = input.perceivedPosition;
                Memory.CurrentInvestigationPoint = input.perceivedPosition;
                Memory.HasPendingInvestigation = true;
            }
            else if (input.heardIntensity > 0.12f)
            {
                Memory.Suspicion = Mathf.Clamp01(Memory.Suspicion + input.heardIntensity * 0.35f * dt);
                Memory.CurrentInvestigationPoint = input.perceivedPosition;
                Memory.HasPendingInvestigation = true;
            }
            else
            {
                float decayRate = Memory.Stability > 0.65f ? 0.14f : 0.06f;
                Memory.Suspicion = Mathf.Max(0f, Memory.Suspicion - decayRate * dt);
            }
        }

        private SintyaBehavioralState EvaluateNextState(in SintyaBrainInput input)
        {
            if (Memory.Stability >= 0.90f && Memory.Agitation <= 0.15f)
            {
                return SintyaBehavioralState.Stabilized;
            }

            if (CurrentState == SintyaBehavioralState.Stabilized && Memory.Stability >= 0.78f && Memory.Agitation < 0.30f)
            {
                return SintyaBehavioralState.Stabilized;
            }

            // Close-range combat / pursuit priority when unstable or highly suspicious
            bool hostileCondition = Memory.Agitation >= 0.68f || Memory.Stability <= 0.32f;

            if (input.canSeePlayer && input.distanceToPlayer <= AttackRangeMeters && (hostileCondition || Memory.Suspicion >= 0.75f))
            {
                return SintyaBehavioralState.Attacking;
            }

            if (CurrentState == SintyaBehavioralState.Attacking)
            {
                if (Memory.StateTimer < 1.1f)
                {
                    return SintyaBehavioralState.Attacking;
                }
                return SintyaBehavioralState.Pursuing;
            }

            switch (CurrentState)
            {
                case SintyaBehavioralState.Dormant:
                    if (Memory.Suspicion >= 0.22f || Memory.Agitation >= 0.32f || input.distanceToPlayer < 4.5f)
                    {
                        return SintyaBehavioralState.Resting;
                    }
                    return SintyaBehavioralState.Dormant;

                case SintyaBehavioralState.Resting:
                    if (Memory.Suspicion >= 0.35f || Memory.Agitation >= 0.45f)
                    {
                        return SintyaBehavioralState.Awakening;
                    }
                    if (Memory.Stability > 0.80f && Memory.StateTimer > 12f)
                    {
                        return SintyaBehavioralState.Dormant;
                    }
                    return SintyaBehavioralState.Resting;

                case SintyaBehavioralState.Awakening:
                    if (Memory.StateTimer >= 2.2f)
                    {
                        if (hostileCondition && input.canSeePlayer) return SintyaBehavioralState.Pursuing;
                        if (Memory.HasPendingInvestigation) return SintyaBehavioralState.Investigating;
                        return SintyaBehavioralState.Wandering;
                    }
                    return SintyaBehavioralState.Awakening;

                case SintyaBehavioralState.Wandering:
                    if (hostileCondition && input.canSeePlayer) return SintyaBehavioralState.Aggressive;
                    if (Memory.HasPendingInvestigation && Memory.Suspicion >= 0.30f) return SintyaBehavioralState.Investigating;
                    if (Memory.Stability < 0.60f && Memory.StateTimer > 18f) return SintyaBehavioralState.Following;
                    return SintyaBehavioralState.Wandering;

                case SintyaBehavioralState.Investigating:
                    if (hostileCondition && input.canSeePlayer) return SintyaBehavioralState.Pursuing;
                    if (input.canSeePlayer && Memory.Suspicion >= 0.50f) return SintyaBehavioralState.Following;
                    if (Memory.StateTimer > 10f && Memory.Suspicion < 0.15f)
                    {
                        Memory.HasPendingInvestigation = false;
                        return SintyaBehavioralState.Wandering;
                    }
                    return SintyaBehavioralState.Investigating;

                case SintyaBehavioralState.Following:
                    if (hostileCondition && (input.canSeePlayer || Memory.Suspicion >= 0.65f)) return SintyaBehavioralState.Aggressive;
                    if (!input.canSeePlayer && Memory.Suspicion < 0.18f && Memory.StateTimer > 12f) return SintyaBehavioralState.Wandering;
                    return SintyaBehavioralState.Following;

                case SintyaBehavioralState.Aggressive:
                    if (Memory.StateTimer >= 1.6f)
                    {
                        return SintyaBehavioralState.Pursuing;
                    }
                    return SintyaBehavioralState.Aggressive;

                case SintyaBehavioralState.Pursuing:
                    if (input.canSeePlayer && input.distanceToPlayer <= AttackRangeMeters) return SintyaBehavioralState.Attacking;
                    if (!input.canSeePlayer && Memory.Suspicion < 0.20f && Memory.StateTimer > 14f)
                    {
                        return SintyaBehavioralState.Investigating;
                    }
                    return SintyaBehavioralState.Pursuing;

                case SintyaBehavioralState.Stabilized:
                    return SintyaBehavioralState.Resting;

                default:
                    return SintyaBehavioralState.Wandering;
            }
        }

        private static bool ShouldMoveInState(SintyaBehavioralState state)
        {
            return state == SintyaBehavioralState.Wandering ||
                   state == SintyaBehavioralState.Investigating ||
                   state == SintyaBehavioralState.Following ||
                   state == SintyaBehavioralState.Pursuing;
        }

        private static float ResolveSpeedForState(SintyaBehavioralState state)
        {
            switch (state)
            {
                case SintyaBehavioralState.Wandering: return 1.35f;
                case SintyaBehavioralState.Investigating: return 2.15f;
                case SintyaBehavioralState.Following: return 2.45f;
                case SintyaBehavioralState.Pursuing: return 4.35f;
                default: return 0f;
            }
        }

        private Vector3 ResolveDestination(in SintyaBrainInput input)
        {
            if (CurrentState == SintyaBehavioralState.Pursuing || CurrentState == SintyaBehavioralState.Following)
            {
                return input.canSeePlayer ? input.perceivedPosition : Memory.LastConfirmedTargetPosition;
            }

            if (CurrentState == SintyaBehavioralState.Investigating)
            {
                return Memory.CurrentInvestigationPoint;
            }

            return Vector3.zero;
        }
    }
}
