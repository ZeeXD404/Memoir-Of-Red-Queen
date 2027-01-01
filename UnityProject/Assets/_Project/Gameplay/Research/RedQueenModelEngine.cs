using System;
using UnityEngine;
using RedQueen.Systems.Events;
using RedQueen.Systems.Save;

namespace RedQueen.Gameplay.Research
{
    [Serializable]
    public struct RedQueenIterationOutcome
    {
        public float coherence;
        public float thermalLoad;
        public float signalToNoiseRatio;
        public float stabilityDeltaOnSubject;
        public float agitationDeltaOnSubject;
        public bool overloadOccurred;
        public string diagnosticLog;
    }

    public sealed class RedQueenModelEngine : ISaveParticipant
    {
        public string ParticipantId => "RedQueenModelEngine";

        public float NeuralSyncRate { get; private set; } = 0.45f;
        public float SignalNoiseFloor { get; private set; } = 0.30f;
        public float ThermalLoad { get; private set; } = 0.25f;
        public float ReconstructionCoherence { get; private set; } = 0.20f;
        public int CompletedIterations { get; private set; }

        public RedQueenIterationOutcome RunTuningIteration(
            float targetSyncRate,
            float dampingFilterStrength,
            bool isMainPowerStable)
        {
            NeuralSyncRate = Mathf.Clamp(targetSyncRate, 0.10f, 1.00f);
            float filter = Mathf.Clamp(dampingFilterStrength, 0.05f, 1.00f);
            float gridMultiplier = isMainPowerStable ? 1.0f : 0.62f;

            float baseNoise = 0.12f + 0.55f * Mathf.Pow(NeuralSyncRate, 1.6f);
            SignalNoiseFloor = Mathf.Clamp(baseNoise * (1f - 0.68f * filter) / gridMultiplier, 0.04f, 0.98f);

            float powerThermal = (0.35f * NeuralSyncRate * NeuralSyncRate + 0.20f * filter) / gridMultiplier;
            ThermalLoad = Mathf.Clamp(ThermalLoad * 0.40f + powerThermal * 0.75f, 0.08f, 1.0f);

            float snr = Mathf.Clamp(NeuralSyncRate / Mathf.Max(0.08f, SignalNoiseFloor), 0.1f, 6.0f);
            bool overload = ThermalLoad > 0.82f || NeuralSyncRate > 0.88f && filter < 0.45f;

            float coherenceGain = overload
                ? -0.14f
                : Mathf.Clamp((snr - 1.15f) * 0.065f * gridMultiplier, -0.06f, 0.18f);

            ReconstructionCoherence = Mathf.Clamp01(ReconstructionCoherence + coherenceGain);
            CompletedIterations++;

            float stabilityDelta = overload ? -0.18f : (coherenceGain > 0.02f ? 0.05f : -0.03f);
            float agitationDelta = overload ? 0.30f : (SignalNoiseFloor > 0.42f ? 0.12f : -0.04f);

            string log = overload
                ? $"[RQ-OVERLOAD] Thermal={ThermalLoad:P0}, SNR={snr:F2}. Neural feedback surged into Containment Bay."
                : $"[RQ-ITER #{CompletedIterations}] Coherence={ReconstructionCoherence:P0}, SNR={snr:F2}, Thermal={ThermalLoad:P0}.";

            EventBus.Global.Publish(new RedQueenParametersUpdatedEvent(
                NeuralSyncRate, SignalNoiseFloor, ThermalLoad, ReconstructionCoherence));

            return new RedQueenIterationOutcome
            {
                coherence = ReconstructionCoherence,
                thermalLoad = ThermalLoad,
                signalToNoiseRatio = snr,
                stabilityDeltaOnSubject = stabilityDelta,
                agitationDeltaOnSubject = agitationDelta,
                overloadOccurred = overload,
                diagnosticLog = log
            };
        }

        public void CoolDownStep(float deltaTime)
        {
            ThermalLoad = Mathf.Max(0.12f, ThermalLoad - deltaTime * 0.025f);
        }

        public void WriteToSave(GameSaveData data)
        {
            data.redQueen.neuralSyncRate = NeuralSyncRate;
            data.redQueen.signalNoiseFloor = SignalNoiseFloor;
            data.redQueen.thermalLoad = ThermalLoad;
            data.redQueen.reconstructionCoherence = ReconstructionCoherence;
            data.redQueen.completedIterations = CompletedIterations;
        }

        public void ReadFromSave(GameSaveData data)
        {
            if (data?.redQueen == null) return;
            NeuralSyncRate = data.redQueen.neuralSyncRate;
            SignalNoiseFloor = data.redQueen.signalNoiseFloor;
            ThermalLoad = data.redQueen.thermalLoad;
            ReconstructionCoherence = data.redQueen.reconstructionCoherence;
            CompletedIterations = data.redQueen.completedIterations;
        }
    }
}
