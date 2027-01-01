using UnityEngine;
using RedQueen.Systems.Core;
using RedQueen.Systems.Events;

namespace RedQueen.AI.Perception
{
    public sealed class SintyaPerceptionSystem : MonoBehaviour, IPerceptionSensor
    {
        [Header("Sight")]
        [SerializeField] private Transform eyeOrigin;
        [SerializeField] private float sightRangeMeters = 22f;
        [SerializeField] private float halfFovDegrees = 58f;
        [SerializeField] private float visionScanInterval = 0.10f;
        [SerializeField] private LayerMask occlusionMask = ~0;

        [Header("Hearing")]
        [SerializeField] private float hearingSensitivityMultiplier = 1.0f;
        [SerializeField] private float acousticMemoryDecayPerSec = 0.25f;

        private Transform _targetPlayer;
        private float _currentTargetLight = 0.65f;
        private float _nextVisionScanTime;

        public bool CanSeeTarget { get; private set; }
        public float LastVisualConfidence { get; private set; }
        public float LastHeardIntensity { get; private set; }
        public Vector3 LastPerceivedPosition { get; private set; }
        public float SecondsSinceLastPerceived { get; private set; } = 999f;

        private void OnEnable()
        {
            EventBus.Global.Subscribe<AcousticImpulseEvent>(HandleAcousticImpulse);
            EventBus.Global.Subscribe<ZoneLightChangedEvent>(HandleZoneLightChanged);
        }

        private void OnDisable()
        {
            EventBus.Global.Unsubscribe<AcousticImpulseEvent>(HandleAcousticImpulse);
            EventBus.Global.Unsubscribe<ZoneLightChangedEvent>(HandleZoneLightChanged);
        }

        private void Start()
        {
            if (eyeOrigin == null) eyeOrigin = transform;
            if (ServiceRegistry.Instance.TryResolve<IPlayerLockController>(out var player))
            {
                _targetPlayer = player.PlayerTransform;
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            LastHeardIntensity = Mathf.Max(0f, LastHeardIntensity - acousticMemoryDecayPerSec * dt);
            SecondsSinceLastPerceived += dt;

            if (_targetPlayer == null && ServiceRegistry.Instance.TryResolve<IPlayerLockController>(out var player))
            {
                _targetPlayer = player.PlayerTransform;
            }

            if (Time.time >= _nextVisionScanTime)
            {
                _nextVisionScanTime = Time.time + Mathf.Max(0.05f, visionScanInterval);
                ScanVision();
            }
        }

        public void SetTargetPlayerOverride(Transform target)
        {
            _targetPlayer = target;
        }

        private void ScanVision()
        {
            if (_targetPlayer == null || eyeOrigin == null)
            {
                CanSeeTarget = false;
                LastVisualConfidence = 0f;
                return;
            }

            Vector3 eyePos = eyeOrigin.position;
            Vector3 targetAim = _targetPlayer.position + Vector3.up * 1.35f;
            Vector3 toTarget = targetAim - eyePos;
            float dist = toTarget.magnitude;

            bool hasLos = false;
            if (dist <= sightRangeMeters && dist > 0.05f)
            {
                hasLos = !Physics.Linecast(eyePos, targetAim, occlusionMask, QueryTriggerInteraction.Ignore);
            }

            LastVisualConfidence = PerceptionMath.EvaluateVisualConfidence(
                eyePos,
                eyeOrigin.forward,
                targetAim,
                sightRangeMeters,
                halfFovDegrees,
                _currentTargetLight,
                hasLos);

            CanSeeTarget = LastVisualConfidence >= 0.14f;
            if (CanSeeTarget)
            {
                LastPerceivedPosition = _targetPlayer.position;
                SecondsSinceLastPerceived = 0f;
            }
        }

        private void HandleAcousticImpulse(AcousticImpulseEvent evt)
        {
            if (!evt.IsPlayerCaused) return;

            float salience = PerceptionMath.EvaluateAcousticSalience(
                evt.Origin,
                transform.position,
                evt.LoudnessDb,
                evt.RadiusMeters * hearingSensitivityMultiplier);

            if (salience > 0.08f && salience >= LastHeardIntensity * 0.75f)
            {
                LastHeardIntensity = salience;
                LastPerceivedPosition = evt.Origin;
                SecondsSinceLastPerceived = 0f;
            }
        }

        private void HandleZoneLightChanged(ZoneLightChangedEvent evt)
        {
            _currentTargetLight = evt.IsLit ? Mathf.Max(0.55f, evt.NormalizedLuminance) : 0.18f;
        }
    }
}
