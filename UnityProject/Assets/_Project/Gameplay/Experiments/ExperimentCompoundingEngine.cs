using System;
using RedQueen.Systems.Core;
using RedQueen.Systems.Events;

namespace RedQueen.Gameplay.Experiments
{
    public enum CompoundOutcomeType
    {
        MissingReagents = 0,
        PowerOffline = 1,
        OptimalStabilizer = 2,
        SuboptimalMixture = 3,
        ExothermicFailure = 4
    }

    [Serializable]
    public struct CompoundingRequest
    {
        public int neuroSedativeUnits;
        public int cryoBufferUnits;
        public int synapticCatalystUnits;
        public float chamberTemperatureCelsius;
        public bool isPowerStable;
    }

    [Serializable]
    public struct CompoundingResult
    {
        public CompoundOutcomeType outcomeType;
        public string producedItemId;
        public float ratioError;
        public float stabilityDelta;
        public float agitationDelta;
        public string summary;
    }

    public sealed class ExperimentCompoundingEngine
    {
        private const string SedativeId = "reagent_neuro_sedative";
        private const string CryoId = "reagent_cryo_buffer";
        private const string CatalystId = "reagent_synaptic_catalyst";
        private const string StabilizerOutputId = "compound_stabilizer_rq4";

        public CompoundingResult EvaluateAndExecute(
            in CompoundingRequest request,
            IInventoryService inventory,
            IStabilitySink stabilitySink = null)
        {
            if (!request.isPowerStable)
            {
                return new CompoundingResult
                {
                    outcomeType = CompoundOutcomeType.PowerOffline,
                    summary = "Compounding chamber unpowered. Restore MainLabGrid circuit first."
                };
            }

            if (request.neuroSedativeUnits <= 0 || request.cryoBufferUnits <= 0)
            {
                return new CompoundingResult
                {
                    outcomeType = CompoundOutcomeType.MissingReagents,
                    summary = "Requires Neuro-Sedative Alpha and Cryo-Stabilizer Buffer."
                };
            }

            if (inventory == null ||
                !inventory.HasItem(SedativeId, request.neuroSedativeUnits) ||
                !inventory.HasItem(CryoId, request.cryoBufferUnits) ||
                (request.synapticCatalystUnits > 0 && !inventory.HasItem(CatalystId, request.synapticCatalystUnits)))
            {
                return new CompoundingResult
                {
                    outcomeType = CompoundOutcomeType.MissingReagents,
                    summary = "Insufficient reagents in inventory for selected dosage."
                };
            }

            inventory.TryConsumeItem(SedativeId, request.neuroSedativeUnits);
            inventory.TryConsumeItem(CryoId, request.cryoBufferUnits);
            if (request.synapticCatalystUnits > 0)
            {
                inventory.TryConsumeItem(CatalystId, request.synapticCatalystUnits);
            }

            // Target Formula RQ-4: 2 parts Neuro-Sedative : 1 part Cryo-Buffer, optional 1 Catalyst, at 4..14 C
            float actualRatio = request.neuroSedativeUnits / (float)request.cryoBufferUnits;
            float ratioError = Math.Abs(actualRatio - 2.0f);
            float tempPenalty = request.chamberTemperatureCelsius > 18f
                ? (request.chamberTemperatureCelsius - 18f) * 0.08f
                : (request.chamberTemperatureCelsius < 2f ? (2f - request.chamberTemperatureCelsius) * 0.05f : 0f);

            float totalError = ratioError + tempPenalty;

            CompoundingResult result;
            if (totalError <= 0.35f && request.synapticCatalystUnits >= 1)
            {
                inventory.TryAddItem(StabilizerOutputId, 1);
                result = new CompoundingResult
                {
                    outcomeType = CompoundOutcomeType.OptimalStabilizer,
                    producedItemId = StabilizerOutputId,
                    ratioError = totalError,
                    stabilityDelta = 0.22f,
                    agitationDelta = -0.25f,
                    summary = "RQ-4 Stabilizer synthesized cleanly. Subject neural resonance calming."
                };
            }
            else if (totalError <= 1.15f)
            {
                result = new CompoundingResult
                {
                    outcomeType = CompoundOutcomeType.SuboptimalMixture,
                    producedItemId = string.Empty,
                    ratioError = totalError,
                    stabilityDelta = -0.06f,
                    agitationDelta = 0.14f,
                    summary = $"Unstable ratio/temperature (error {totalError:F2}). Compound denatured; containment agitation increased."
                };
            }
            else
            {
                result = new CompoundingResult
                {
                    outcomeType = CompoundOutcomeType.ExothermicFailure,
                    producedItemId = string.Empty,
                    ratioError = totalError,
                    stabilityDelta = -0.22f,
                    agitationDelta = 0.38f,
                    summary = $"Exothermic chamber rupture (error {totalError:F2})! Acoustic shock and neural spike triggered."
                };
            }

            stabilitySink?.ApplyStabilityDelta(result.stabilityDelta, result.agitationDelta, "ExperimentCompounding");
            EventBus.Global.Publish(new ExperimentExecutedEvent(
                "rq4_stabilizer",
                result.outcomeType == CompoundOutcomeType.OptimalStabilizer,
                result.stabilityDelta,
                result.agitationDelta,
                result.summary));

            return result;
        }
    }
}
