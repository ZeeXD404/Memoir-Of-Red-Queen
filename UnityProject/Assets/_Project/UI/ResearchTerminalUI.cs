using UnityEngine;
using UnityEngine.UI;
using RedQueen.Gameplay.Research;
using RedQueen.Systems.Core;
using RedQueen.Systems.Events;

namespace RedQueen.UI
{
    public sealed class ResearchTerminalUI : MonoBehaviour
    {
        [Header("Panel & Controls")]
        [SerializeField] private GameObject terminalRoot;
        [SerializeField] private Slider neuralSyncSlider;
        [SerializeField] private Slider dampingFilterSlider;
        [SerializeField] private Button runIterationButton;
        [SerializeField] private Button injectStabilizerButton;
        [SerializeField] private Button closeButton;

        [Header("Readouts")]
        [SerializeField] private Text telemetryOutputText;
        [SerializeField] private Text subjectStatusText;

        private readonly RedQueenModelEngine _redQueen = new RedQueenModelEngine();
        private IGameStateService _gameState;
        private IPlayerLockController _playerLock;
        private IInventoryService _inventory;
        private IStabilitySink _stabilitySink;
        private WorkstationTerminalInteractable _activeTerminal;

        private void OnEnable()
        {
            WorkstationTerminalInteractable.OnTerminalOpened += OpenTerminal;
            EventBus.Global.Subscribe<SintyaStateChangedEvent>(HandleSintyaChanged);
        }

        private void OnDisable()
        {
            WorkstationTerminalInteractable.OnTerminalOpened -= OpenTerminal;
            EventBus.Global.Unsubscribe<SintyaStateChangedEvent>(HandleSintyaChanged);
        }

        private void Start()
        {
            ServiceRegistry.Instance.TryResolve(out _gameState);
            ServiceRegistry.Instance.TryResolve(out _playerLock);
            ServiceRegistry.Instance.TryResolve(out _inventory);
            ServiceRegistry.Instance.TryResolve(out _stabilitySink);

            runIterationButton?.onClick.AddListener(OnRunIteration);
            injectStabilizerButton?.onClick.AddListener(OnAdministerStabilizer);
            closeButton?.onClick.AddListener(CloseTerminal);

            if (terminalRoot != null)
            {
                terminalRoot.SetActive(false);
            }
        }

        private void Update()
        {
            _redQueen.CoolDownStep(Time.deltaTime);
        }

        public void OpenTerminal(WorkstationTerminalInteractable terminal)
        {
            _activeTerminal = terminal;
            if (terminalRoot != null) terminalRoot.SetActive(true);
            _playerLock?.SetMovementLocked(true, "ResearchTerminal");
            _playerLock?.SetCameraLocked(true, "ResearchTerminal");
            _gameState?.TryTransitionTo(GameState.Inspecting);
            RefreshSubjectReadout();
        }

        public void CloseTerminal()
        {
            if (terminalRoot != null) terminalRoot.SetActive(false);
            _playerLock?.SetMovementLocked(false, "ResearchTerminal");
            _playerLock?.SetCameraLocked(false, "ResearchTerminal");
            _gameState?.TryTransitionTo(GameState.Playing);
        }

        private void OnRunIteration()
        {
            float sync = neuralSyncSlider != null ? neuralSyncSlider.value : 0.65f;
            float filter = dampingFilterSlider != null ? dampingFilterSlider.value : 0.70f;
            bool powered = _activeTerminal == null || _activeTerminal.IsPowered;

            RedQueenIterationOutcome outcome = _redQueen.RunTuningIteration(sync, filter, powered);
            _stabilitySink?.ApplyStabilityDelta(outcome.stabilityDeltaOnSubject, outcome.agitationDeltaOnSubject, "RedQueenTuning");

            if (telemetryOutputText != null)
            {
                telemetryOutputText.text = outcome.diagnosticLog;
            }
        }

        private void OnAdministerStabilizer()
        {
            if (_inventory == null) ServiceRegistry.Instance.TryResolve(out _inventory);
            if (_stabilitySink == null) ServiceRegistry.Instance.TryResolve(out _stabilitySink);

            if (_inventory != null && _inventory.TryConsumeItem("compound_stabilizer_rq4", 1))
            {
                _stabilitySink?.ApplyStabilityDelta(0.35f, -0.45f, "AdministeredRQ4");
                if (telemetryOutputText != null)
                {
                    telemetryOutputText.text = "RQ-4 Stabilizer routed to Containment Bay. Subject neural coherence stabilizing.";
                }
            }
            else if (telemetryOutputText != null)
            {
                telemetryOutputText.text = "No Compound Stabilizer RQ-4 in inventory. Synthesize at Experiment Bench first.";
            }
        }

        private void HandleSintyaChanged(SintyaStateChangedEvent evt)
        {
            RefreshSubjectReadout();
        }

        private void RefreshSubjectReadout()
        {
            if (subjectStatusText == null) return;
            if (ServiceRegistry.Instance.TryResolve<ISintyaStateProvider>(out var sintya))
            {
                subjectStatusText.text =
                    $"SUBJECT: SINTYA | STATE: {sintya.CurrentState} | STABILITY: {sintya.Stability:P0} | SUSPICION: {sintya.Suspicion:P0}";
            }
        }
    }
}
