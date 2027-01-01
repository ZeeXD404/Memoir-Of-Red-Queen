using UnityEngine;
using UnityEngine.UI;
using RedQueen.Systems.Core;
using RedQueen.Systems.Events;

namespace RedQueen.UI
{
    public sealed class HudPresenter : MonoBehaviour
    {
        [Header("Interaction Prompt")]
        [SerializeField] private GameObject promptRoot;
        [SerializeField] private Text promptLabel;

        [Header("Document Reader")]
        [SerializeField] private GameObject documentModalRoot;
        [SerializeField] private Text documentTitleText;
        [SerializeField] private Text documentBodyText;
        [SerializeField] private Button closeDocumentButton;

        [Header("Status Indicators")]
        [SerializeField] private Text notificationText;
        [SerializeField] private Text sintyaTelemetryBadge;

        private IGameStateService _gameState;
        private float _notificationClearAt;

        private void OnEnable()
        {
            EventBus.Global.Subscribe<InteractionFocusChangedEvent>(HandleFocusChanged);
            EventBus.Global.Subscribe<DocumentDiscoveredEvent>(HandleDocumentDiscovered);
            EventBus.Global.Subscribe<ExperimentExecutedEvent>(HandleExperimentExecuted);
            EventBus.Global.Subscribe<SintyaStateChangedEvent>(HandleSintyaStateChanged);
        }

        private void OnDisable()
        {
            EventBus.Global.Unsubscribe<InteractionFocusChangedEvent>(HandleFocusChanged);
            EventBus.Global.Unsubscribe<DocumentDiscoveredEvent>(HandleDocumentDiscovered);
            EventBus.Global.Unsubscribe<ExperimentExecutedEvent>(HandleExperimentExecuted);
            EventBus.Global.Unsubscribe<SintyaStateChangedEvent>(HandleSintyaStateChanged);
        }

        private void Start()
        {
            ServiceRegistry.Instance.TryResolve(out _gameState);
            if (promptRoot != null) promptRoot.SetActive(false);
            if (documentModalRoot != null) documentModalRoot.SetActive(false);
            closeDocumentButton?.onClick.AddListener(CloseDocument);
        }

        private void Update()
        {
            if (notificationText != null && !string.IsNullOrEmpty(notificationText.text) && Time.time >= _notificationClearAt)
            {
                notificationText.text = string.Empty;
            }
        }

        private void HandleFocusChanged(InteractionFocusChangedEvent evt)
        {
            if (promptRoot != null)
            {
                promptRoot.SetActive(evt.HasTarget);
            }

            if (promptLabel != null && evt.HasTarget)
            {
                promptLabel.text = evt.CanInteract ? $"[E] {evt.DisplayPrompt}" : evt.DisplayPrompt;
            }
        }

        private void HandleDocumentDiscovered(DocumentDiscoveredEvent evt)
        {
            if (documentModalRoot == null) return;
            if (documentTitleText != null) documentTitleText.text = evt.Title;
            if (documentBodyText != null) documentBodyText.text = evt.BodyText;
            documentModalRoot.SetActive(true);
            _gameState?.TryTransitionTo(GameState.Inspecting);
        }

        private void CloseDocument()
        {
            if (documentModalRoot != null) documentModalRoot.SetActive(false);
            _gameState?.TryTransitionTo(GameState.Playing);
        }

        private void HandleExperimentExecuted(ExperimentExecutedEvent evt)
        {
            ShowTransientNotification(evt.OutcomeSummary, 5f);
        }

        private void HandleSintyaStateChanged(SintyaStateChangedEvent evt)
        {
            if (sintyaTelemetryBadge != null)
            {
                sintyaTelemetryBadge.text = $"Subject: {evt.CurrentState} | Stability: {evt.Stability:P0}";
            }
        }

        private void ShowTransientNotification(string message, float duration)
        {
            if (notificationText == null) return;
            notificationText.text = message;
            _notificationClearAt = Time.time + duration;
        }
    }
}
