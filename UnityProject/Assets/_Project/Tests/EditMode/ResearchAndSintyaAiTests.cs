using NUnit.Framework;
using UnityEngine;
using RedQueen.AI.Perception;
using RedQueen.AI.SintyaAI;
using RedQueen.Gameplay.Experiments;
using RedQueen.Gameplay.Inventory;
using RedQueen.Gameplay.Research;
using RedQueen.Systems.Core;

namespace RedQueen.Tests.EditMode
{
    public sealed class ResearchAndSintyaAiTests
    {
        [Test]
        public void InventoryService_RespectsWeightAndStackLimits()
        {
            var inv = new InventoryService(maxSlots: 4, maxWeightKg: 1.0f);
            Assert.IsTrue(inv.TryAddItem("reagent_neuro_sedative", 2)); // 0.70 kg
            Assert.IsFalse(inv.TryAddItem("reagent_cryo_buffer", 1));   // 0.70 + 0.40 > 1.00 kg
            Assert.IsTrue(inv.TryConsumeItem("reagent_neuro_sedative", 1));
            Assert.IsTrue(inv.TryAddItem("reagent_cryo_buffer", 1));    // 0.35 + 0.40 = 0.75 kg
        }

        [Test]
        public void RedQueenModelEngine_HighSyncWithoutFilter_CausesThermalOverload()
        {
            var engine = new RedQueenModelEngine();
            RedQueenIterationOutcome safeRun = engine.RunTuningIteration(0.65f, 0.85f, true);
            Assert.IsFalse(safeRun.overloadOccurred);
            Assert.Greater(safeRun.coherence, 0.20f);

            // Push extreme sync with poor noise damping
            engine.RunTuningIteration(0.98f, 0.10f, false);
            RedQueenIterationOutcome spike = engine.RunTuningIteration(0.99f, 0.10f, false);
            Assert.IsTrue(spike.overloadOccurred);
            Assert.Less(spike.stabilityDeltaOnSubject, 0f);
        }

        [Test]
        public void ExperimentCompoundingEngine_ExactRatioYieldsStabilizer_AndBadRatioFails()
        {
            var inv = new InventoryService(maxSlots: 10, maxWeightKg: 20f);
            inv.TryAddItem("reagent_neuro_sedative", 4);
            inv.TryAddItem("reagent_cryo_buffer", 4);
            inv.TryAddItem("reagent_synaptic_catalyst", 2);

            var engine = new ExperimentCompoundingEngine();

            var validReq = new CompoundingRequest
            {
                neuroSedativeUnits = 2,
                cryoBufferUnits = 1,
                synapticCatalystUnits = 1,
                chamberTemperatureCelsius = 8f,
                isPowerStable = true
            };

            CompoundingResult ok = engine.EvaluateAndExecute(in validReq, inv);
            Assert.AreEqual(CompoundOutcomeType.OptimalStabilizer, ok.outcomeType);
            Assert.IsTrue(inv.HasItem("compound_stabilizer_rq4", 1));

            var hotBadReq = new CompoundingRequest
            {
                neuroSedativeUnits = 1,
                cryoBufferUnits = 3,
                synapticCatalystUnits = 0,
                chamberTemperatureCelsius = 32f,
                isPowerStable = true
            };

            CompoundingResult fail = engine.EvaluateAndExecute(in hotBadReq, inv);
            Assert.AreEqual(CompoundOutcomeType.ExothermicFailure, fail.outcomeType);
            Assert.Less(fail.stabilityDelta, 0f);
        }

        [Test]
        public void PerceptionMath_AcousticAndVisualFalloff_RespectRangeAndFov()
        {
            float nearSound = PerceptionMath.EvaluateAcousticSalience(Vector3.zero, new Vector3(2f, 0f, 0f), 74f, 20f);
            float farSound = PerceptionMath.EvaluateAcousticSalience(Vector3.zero, new Vector3(18f, 0f, 0f), 74f, 20f);
            Assert.Greater(nearSound, farSound);
            Assert.AreEqual(0f, PerceptionMath.EvaluateAcousticSalience(Vector3.zero, new Vector3(25f, 0f, 0f), 74f, 20f));

            float seen = PerceptionMath.EvaluateVisualConfidence(Vector3.zero, Vector3.forward, new Vector3(0f, 0f, 6f), 20f, 55f, 0.9f, true);
            float behind = PerceptionMath.EvaluateVisualConfidence(Vector3.zero, Vector3.forward, new Vector3(0f, 0f, -6f), 20f, 55f, 0.9f, true);
            Assert.Greater(seen, 0.3f);
            Assert.AreEqual(0f, behind);
        }

        [Test]
        public void SintyaBrain_EscalatesOnThreat_BlocksObservedTeleport_AndStabilizes()
        {
            var brain = new SintyaBrain();
            Assert.AreEqual(SintyaBehavioralState.Dormant, brain.CurrentState);

            // Loud sound nearby awakens from Dormant -> Resting -> Awakening
            var input = new SintyaBrainInput
            {
                deltaTime = 1.0f,
                canSeePlayer = false,
                heardIntensity = 0.85f,
                perceivedPosition = new Vector3(3f, 0f, 0f),
                distanceToPlayer = 3.5f,
                isObservedByPlayerCamera = true
            };

            brain.Tick(in input);
            Assert.AreEqual(SintyaBehavioralState.Resting, brain.CurrentState);

            brain.Memory.ApplyStabilityDelta(-0.45f, 0.60f);
            input.canSeePlayer = true;
            input.visualConfidence = 0.9f;
            input.distanceToPlayer = 1.4f;

            SintyaBrainDecision attackDecision = brain.Tick(in input);
            Assert.AreEqual(SintyaBehavioralState.Attacking, attackDecision.state);
            Assert.IsTrue(attackDecision.triggerAttackSwing);

            // Observed relocation must never fire when camera sees Sintya
            brain.ForceState(SintyaBehavioralState.Wandering);
            brain.Memory.StateTimer = 15f;
            input.canSeePlayer = false;
            input.isObservedByPlayerCamera = true;
            SintyaBrainDecision observedDecision = brain.Tick(in input);
            Assert.IsFalse(observedDecision.triggerUnobservedRelocation);

            // Stabilizer pushes Sintya into Stabilized
            brain.Memory.Stability = 0.95f;
            brain.Memory.Agitation = 0.10f;
            SintyaBrainDecision calm = brain.Tick(in input);
            Assert.AreEqual(SintyaBehavioralState.Stabilized, calm.state);
        }
    }
}
