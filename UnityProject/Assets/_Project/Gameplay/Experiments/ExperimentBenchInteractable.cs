using UnityEngine;
using RedQueen.Systems.Core;
using RedQueen.Systems.Events;

namespace RedQueen.Gameplay.Experiments
{
    public sealed class ExperimentBenchInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string benchId = "bench_compounding_01";
        [SerializeField] private string requiredCircuitId = "MainLabGrid";
        [SerializeField] private float chamberTempCelsius = 8.5f;
        [SerializeField] private bool isPowered = true;

        private readonly ExperimentCompoundingEngine _engine = new ExperimentCompoundingEngine();

        public string InteractableId => benchId;
        public string DisplayPrompt => !isPowered
            ? "Compounding Bench (No Power)"
            : "Synthesize Stabilizer RQ-4 (2 Neuro-Sedative : 1 Cryo-Buffer : 1 Catalyst)";

        private void OnEnable()
        {
            EventBus.Global.Subscribe<ZonePowerChangedEvent>(HandlePowerChanged);
        }

        private void OnDisable()
        {
            EventBus.Global.Unsubscribe<ZonePowerChangedEvent>(HandlePowerChanged);
        }

        public bool CanInteract(in InteractionContext context) => isPowered;

        public void Interact(in InteractionContext context)
        {
            ServiceRegistry.Instance.TryResolve<IInventoryService>(out var inventory);
            ServiceRegistry.Instance.TryResolve<IStabilitySink>(out var stabilitySink);

            var request = new CompoundingRequest
            {
                neuroSedativeUnits = 2,
                cryoBufferUnits = 1,
                synapticCatalystUnits = 1,
                chamberTemperatureCelsius = chamberTempCelsius,
                isPowerStable = isPowered
            };

            CompoundingResult outcome = _engine.EvaluateAndExecute(in request, inventory, stabilitySink);
            if (outcome.outcomeType == CompoundOutcomeType.ExothermicFailure)
            {
                EventBus.Global.Publish(new AcousticImpulseEvent(benchId, transform.position, 82f, 24f, isPlayerCaused: true));
            }
            else if (outcome.outcomeType == CompoundOutcomeType.OptimalStabilizer ||
                     outcome.outcomeType == CompoundOutcomeType.SuboptimalMixture)
            {
                EventBus.Global.Publish(new AcousticImpulseEvent(benchId, transform.position, 48f, 9f, isPlayerCaused: true));
            }
        }

        private void HandlePowerChanged(ZonePowerChangedEvent evt)
        {
            if (evt.CircuitId == requiredCircuitId)
            {
                isPowered = evt.IsPowered;
            }
        }
    }
}
