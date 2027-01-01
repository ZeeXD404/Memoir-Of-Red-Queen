using UnityEngine;
using UnityEngine.UI;
using RedQueen.Gameplay.Objectives;
using RedQueen.Systems.Core;
using RedQueen.Systems.Events;

namespace RedQueen.UI
{
    public sealed class DialogueAndEndingPresenter : MonoBehaviour
    {
        [Header("Objectives & Subtitles")]
        [SerializeField] private Text activeObjectiveText;
        [SerializeField] private GameObject subtitleRoot;
        [SerializeField] private Text subtitleSpeakerText;
        [SerializeField] private Text subtitleBodyText;

        [Header("Ending Screen")]
        [SerializeField] private GameObject endingRoot;
        [SerializeField] private Text endingTitleText;
        [SerializeField] private Text endingSummaryText;
        [SerializeField] private Button returnToMenuButton;

        private float _subtitleClearAt;
        private ISceneLoader _sceneLoader;

        private void OnEnable()
        {
            EventBus.Global.Subscribe<ObjectiveUpdatedEvent>(HandleObjectiveUpdated);
            EventBus.Global.Subscribe<DialogueLineEvent>(HandleDialogueLine);
            EventBus.Global.Subscribe<EndingTriggeredEvent>(HandleEndingTriggered);
        }

        private void OnDisable()
        {
            EventBus.Global.Unsubscribe<ObjectiveUpdatedEvent>(HandleObjectiveUpdated);
            EventBus.Global.Unsubscribe<DialogueLineEvent>(HandleDialogueLine);
            EventBus.Global.Unsubscribe<EndingTriggeredEvent>(HandleEndingTriggered);
        }

        private void Start()
        {
            ServiceRegistry.Instance.TryResolve(out _sceneLoader);
            if (subtitleRoot != null) subtitleRoot.SetActive(false);
            if (endingRoot != null) endingRoot.SetActive(false);
            returnToMenuButton?.onClick.AddListener(() => _sceneLoader?.LoadRoute(SceneRoute.MainMenu));
        }

        private void Update()
        {
            if (subtitleRoot != null && subtitleRoot.activeSelf && Time.time >= _subtitleClearAt)
            {
                subtitleRoot.SetActive(false);
            }
        }

        private void HandleObjectiveUpdated(ObjectiveUpdatedEvent evt)
        {
            if (activeObjectiveText != null)
            {
                activeObjectiveText.text = $"OBJECTIVE: {evt.Description}";
            }
        }

        private void HandleDialogueLine(DialogueLineEvent evt)
        {
            if (subtitleRoot == null) return;
            subtitleRoot.SetActive(true);
            if (subtitleSpeakerText != null) subtitleSpeakerText.text = evt.Speaker;
            if (subtitleBodyText != null) subtitleBodyText.text = evt.Text;
            _subtitleClearAt = Time.time + Mathf.Max(1f, evt.DurationSeconds);
        }

        private void HandleEndingTriggered(EndingTriggeredEvent evt)
        {
            if (endingRoot == null) return;
            endingRoot.SetActive(true);
            if (endingTitleText != null) endingTitleText.text = evt.Title;
            if (endingSummaryText != null) endingSummaryText.text = evt.Summary;
        }
    }
}
