using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using RedQueen.Gameplay.Interaction;
using RedQueen.Systems.Core;
using RedQueen.Systems.Events;

namespace RedQueen.AI.HorrorDirector
{
    public sealed class HorrorDirectorController : MonoBehaviour
    {
        [SerializeField] private float evaluateIntervalSeconds = 4.0f;
        [SerializeField] private LightSwitchInteractable[] flickerTargets;
        [SerializeField] private DoorInteractable[] creakDoorTargets;
        [SerializeField] private Transform[] displacedPropTargets;
        [SerializeField] private AudioClip[] distantAnomalyClips;
        [SerializeField] private AudioClip[] laughterEchoClips;
        [SerializeField] private List<AnomalyRuleSpec> rules = new List<AnomalyRuleSpec>();

        private readonly HorrorDirectorEngine _engine = new HorrorDirectorEngine();
        private IAudioService _audio;
        private ISintyaStateProvider _sintya;
        private IPlayerLockController _player;
        private float _nextEvalAt;
        private int _storyStage;

        private void Awake()
        {
            if (rules.Count == 0)
            {
                rules.Add(new AnomalyRuleSpec { eventId = "anom_distant_thud", category = AnomalyCategory.DistantAcoustic, basePriority = 1.1f, cooldownSeconds = 35f, maxHourlyOccurrences = 10 });
                rules.Add(new AnomalyRuleSpec { eventId = "anom_light_flicker", category = AnomalyCategory.LightFlicker, basePriority = 1.3f, cooldownSeconds = 45f, maxHourlyOccurrences = 8 });
                rules.Add(new AnomalyRuleSpec { eventId = "anom_door_creak", category = AnomalyCategory.DoorMotion, basePriority = 1.2f, cooldownSeconds = 60f, maxHourlyOccurrences = 5 });
                rules.Add(new AnomalyRuleSpec { eventId = "anom_prop_shift", category = AnomalyCategory.PropDisplacement, basePriority = 0.95f, cooldownSeconds = 75f, maxHourlyOccurrences = 4 });
                rules.Add(new AnomalyRuleSpec { eventId = "anom_sintya_laugh", category = AnomalyCategory.SintyaLaughterEcho, basePriority = 1.4f, cooldownSeconds = 55f, maxHourlyOccurrences = 6, maxSintyaStabilityAllowed = 0.78f });
            }
        }

        private void Start()
        {
            ServiceRegistry.Instance.TryResolve(out _audio);
            ServiceRegistry.Instance.TryResolve(out _sintya);
            ServiceRegistry.Instance.TryResolve(out _player);
        }

        private void OnEnable()
        {
            EventBus.Global.Subscribe<ObjectiveUpdatedEvent>(HandleObjectiveUpdated);
        }

        private void OnDisable()
        {
            EventBus.Global.Unsubscribe<ObjectiveUpdatedEvent>(HandleObjectiveUpdated);
        }

        private void Update()
        {
            if (Time.time < _nextEvalAt) return;
            _nextEvalAt = Time.time + Mathf.Max(1f, evaluateIntervalSeconds);

            float distToSintya = (_sintya != null && _player != null && _player.PlayerTransform != null)
                ? Vector3.Distance(_sintya.CurrentWorldPosition, _player.PlayerTransform.position)
                : 12f;

            var ctx = new HorrorContextSnapshot
            {
                elapsedTimeSeconds = Time.time,
                sintyaStability = _sintya != null ? _sintya.Stability : 0.72f,
                sintyaAgitation = _sintya != null ? _sintya.Suspicion : 0.15f,
                distanceToSintya = distToSintya,
                zoneLuminance = 0.40f,
                isPowerStable = true,
                storyStage = _storyStage
            };

            string chosenId = _engine.SelectBestAnomaly(rules, in ctx, out float score);
            if (!string.IsNullOrEmpty(chosenId))
            {
                ExecuteAnomaly(chosenId, score);
            }
        }

        private void HandleObjectiveUpdated(ObjectiveUpdatedEvent evt)
        {
            _storyStage = Mathf.Max(_storyStage, evt.CompletedCount);
        }

        private void ExecuteAnomaly(string eventId, float score)
        {
            AnomalyRuleSpec rule = rules.Find(r => r.eventId == eventId);
            if (rule == null) return;

            switch (rule.category)
            {
                case AnomalyCategory.LightFlicker:
                    StartCoroutine(FlickerRandomLightRoutine());
                    break;
                case AnomalyCategory.DoorMotion:
                    if (creakDoorTargets != null && creakDoorTargets.Length > 0)
                    {
                        creakDoorTargets[Random.Range(0, creakDoorTargets.Length)]?.ForceOpenByAI();
                    }
                    break;
                case AnomalyCategory.PropDisplacement:
                    if (displacedPropTargets != null && displacedPropTargets.Length > 0)
                    {
                        Transform t = displacedPropTargets[Random.Range(0, displacedPropTargets.Length)];
                        if (t != null) t.Rotate(Vector3.up, Random.Range(14f, 38f));
                    }
                    break;
                case AnomalyCategory.SintyaLaughterEcho:
                    PlayClipAwayFromPlayer(laughterEchoClips, AudioBus.SFX_Sintya, 0.72f);
                    break;
                default:
                    PlayClipAwayFromPlayer(distantAnomalyClips, AudioBus.SFX_World, 0.65f);
                    break;
            }

            EventBus.Global.Publish(new AnomalyTriggeredEvent(eventId, rule.category.ToString(), score));
        }

        private IEnumerator FlickerRandomLightRoutine()
        {
            if (flickerTargets == null || flickerTargets.Length == 0) yield break;
            LightSwitchInteractable sw = flickerTargets[Random.Range(0, flickerTargets.Length)];
            if (sw == null) yield break;

            for (int i = 0; i < 4; i++)
            {
                sw.SetFlickerDisabled(true);
                yield return new WaitForSeconds(0.08f);
                sw.SetFlickerDisabled(false);
                yield return new WaitForSeconds(0.11f);
            }
        }

        private void PlayClipAwayFromPlayer(AudioClip[] clips, AudioBus bus, float vol)
        {
            if (clips == null || clips.Length == 0 || _audio == null) return;
            Vector3 origin = _player != null && _player.PlayerTransform != null
                ? _player.PlayerTransform.position - _player.PlayerTransform.forward * 8f
                : transform.position;
            _audio.PlayOneShot3D(clips[Random.Range(0, clips.Length)], origin, bus, vol);
        }
    }
}
