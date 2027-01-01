using UnityEngine;
using UnityEngine.AI;
using RedQueen.AI.Perception;
using RedQueen.Characters;
using RedQueen.Systems.Core;
using RedQueen.Systems.Events;
using RedQueen.Systems.Save;

namespace RedQueen.AI.SintyaAI
{
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class SintyaAgentController : MonoBehaviour, ISintyaStateProvider, IStabilitySink, ISaveParticipant
    {
        [Header("Dependencies")]
        [SerializeField] private SintyaPerceptionSystem perception;
        [SerializeField] private SintyaAnimatorBridge animatorBridge;
        [SerializeField] private SintyaFacialExpressionDriver facialDriver;
        [SerializeField] private Transform[] patrolWaypoints;

        [Header("Combat & Audio")]
        [SerializeField] private float attackDamage = 34f;
        [SerializeField] private AudioClip[] laughterClips;
        [SerializeField] private AudioClip[] aggressiveVocalClips;

        private NavMeshAgent _agent;
        private readonly SintyaBrain _brain = new SintyaBrain();
        private IAudioService _audio;
        private IPlayerLockController _playerLock;
        private int _waypointIndex;
        private Vector3 _lastCheckPos;
        private float _stuckTimer;
        private float _laughDisplayTimer;

        public string ParticipantId => "SintyaAgentController";
        public SintyaBehavioralState CurrentState => _brain.CurrentState;
        public float Stability => _brain.Memory.Stability;
        public float Suspicion => _brain.Memory.Suspicion;
        public Vector3 CurrentWorldPosition => transform.position;
        public float CurrentStability => _brain.Memory.Stability;
        public float CurrentAgitation => _brain.Memory.Agitation;

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            if (perception == null) perception = GetComponent<SintyaPerceptionSystem>();
            if (animatorBridge == null) animatorBridge = GetComponent<SintyaAnimatorBridge>();
            if (facialDriver == null) facialDriver = GetComponent<SintyaFacialExpressionDriver>();

            ServiceRegistry.Instance.Register<ISintyaStateProvider>(this);
            ServiceRegistry.Instance.Register<IStabilitySink>(this);
            _lastCheckPos = transform.position;
        }

        private void Start()
        {
            ServiceRegistry.Instance.TryResolve(out _audio);
            ServiceRegistry.Instance.TryResolve(out _playerLock);
            if (ServiceRegistry.Instance.TryResolve<AtomicJsonSaveService>(out var saveService))
            {
                saveService.RegisterParticipant(this);
            }
        }

        private void OnDestroy()
        {
            ServiceRegistry.Instance.Unregister<ISintyaStateProvider>();
            ServiceRegistry.Instance.Unregister<IStabilitySink>();
            if (ServiceRegistry.Instance.TryResolve<AtomicJsonSaveService>(out var saveService))
            {
                saveService.UnregisterParticipant(this);
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            Transform playerTransform = _playerLock != null ? _playerLock.PlayerTransform : null;
            float distToPlayer = playerTransform != null ? Vector3.Distance(transform.position, playerTransform.position) : 999f;
            bool observedByPlayer = IsObservedByCamera(playerTransform);

            var input = new SintyaBrainInput
            {
                deltaTime = dt,
                canSeePlayer = perception != null && perception.CanSeeTarget,
                visualConfidence = perception != null ? perception.LastVisualConfidence : 0f,
                heardIntensity = perception != null ? perception.LastHeardIntensity : 0f,
                perceivedPosition = perception != null ? perception.LastPerceivedPosition : transform.position,
                distanceToPlayer = distToPlayer,
                isObservedByPlayerCamera = observedByPlayer
            };

            SintyaBrainDecision decision = _brain.Tick(in input);

            if (decision.stateChanged)
            {
                HandleStateTransitionEffects(decision.state);
                EventBus.Global.Publish(new SintyaStateChangedEvent(
                    decision.previousState, decision.state, Stability, Suspicion));
            }

            if (decision.isLaughing)
            {
                _laughDisplayTimer = 2.6f;
                PlayRandomClip(laughterClips, 0.7f);
            }

            if (decision.triggerAttackSwing)
            {
                animatorBridge?.TriggerAttack();
                ExecuteAttackOnPlayer(playerTransform);
            }

            if (decision.triggerUnobservedRelocation)
            {
                TryUnobservedWaypointRelocation(playerTransform);
            }

            DriveNavigation(in decision, dt);
            animatorBridge?.SyncState(decision.state, _agent.velocity.magnitude, _brain.Memory.Agitation, dt);

            _laughDisplayTimer = Mathf.Max(0f, _laughDisplayTimer - dt);
            facialDriver?.UpdateExpression(_laughDisplayTimer > 0f, _brain.Memory.Agitation, dt);
        }

        public void ApplyStabilityDelta(float stabilityDelta, float agitationDelta, string causeId)
        {
            _brain.Memory.ApplyStabilityDelta(stabilityDelta, agitationDelta);
            EventBus.Global.Publish(new SintyaStateChangedEvent(
                CurrentState, CurrentState, Stability, Suspicion));
        }

        public void WriteToSave(GameSaveData data)
        {
            data.sintya.currentState = CurrentState;
            data.sintya.stability = Stability;
            data.sintya.suspicion = Suspicion;
            data.sintya.posX = transform.position.x;
            data.sintya.posY = transform.position.y;
            data.sintya.posZ = transform.position.z;
            data.sintya.rotY = transform.eulerAngles.y;
        }

        public void ReadFromSave(GameSaveData data)
        {
            if (data?.sintya == null) return;
            _brain.ForceState(data.sintya.currentState);
            _brain.Memory.Stability = data.sintya.stability;
            _brain.Memory.Suspicion = data.sintya.suspicion;

            if (_agent != null && _agent.isOnNavMesh)
            {
                _agent.Warp(new Vector3(data.sintya.posX, data.sintya.posY, data.sintya.posZ));
            }
            else
            {
                transform.position = new Vector3(data.sintya.posX, data.sintya.posY, data.sintya.posZ);
            }
            transform.rotation = Quaternion.Euler(0f, data.sintya.rotY, 0f);
        }

        private void DriveNavigation(in SintyaBrainDecision decision, float dt)
        {
            if (_agent == null || !_agent.isOnNavMesh) return;

            if (!decision.shouldMove)
            {
                _agent.isStopped = true;
                _stuckTimer = 0f;
                return;
            }

            _agent.isStopped = false;
            _agent.speed = decision.desiredMoveSpeed;

            if (decision.state == SintyaBehavioralState.Wandering)
            {
                if (!_agent.pathPending && _agent.remainingDistance <= 0.75f && patrolWaypoints != null && patrolWaypoints.Length > 0)
                {
                    _waypointIndex = (_waypointIndex + 1) % patrolWaypoints.Length;
                    _agent.SetDestination(patrolWaypoints[_waypointIndex].position);
                }
            }
            else if (decision.targetDestination != Vector3.zero)
            {
                _agent.SetDestination(decision.targetDestination);
            }

            MonitorAntiStuck(dt);
        }

        private void MonitorAntiStuck(float dt)
        {
            float moved = Vector3.Distance(transform.position, _lastCheckPos);
            if (moved < 0.08f)
            {
                _stuckTimer += dt;
                if (_stuckTimer >= 2.5f)
                {
                    _stuckTimer = 0f;
                    if (NavMesh.SamplePosition(transform.position + transform.right * 1.5f, out NavMeshHit hit, 2.5f, NavMesh.AllAreas))
                    {
                        _agent.SetDestination(hit.position);
                    }
                }
            }
            else
            {
                _stuckTimer = 0f;
                _lastCheckPos = transform.position;
            }
        }

        private void TryUnobservedWaypointRelocation(Transform playerTransform)
        {
            if (patrolWaypoints == null || patrolWaypoints.Length < 2 || _agent == null || !_agent.isOnNavMesh) return;

            for (int i = 0; i < patrolWaypoints.Length; i++)
            {
                Transform candidate = patrolWaypoints[(_waypointIndex + 1 + i) % patrolWaypoints.Length];
                if (playerTransform == null || Vector3.Distance(candidate.position, playerTransform.position) > 9f)
                {
                    _agent.Warp(candidate.position);
                    return;
                }
            }
        }

        private void HandleStateTransitionEffects(SintyaBehavioralState next)
        {
            if (next == SintyaBehavioralState.Awakening)
            {
                animatorBridge?.TriggerAwaken();
            }
            else if (next == SintyaBehavioralState.Aggressive || next == SintyaBehavioralState.Pursuing)
            {
                PlayRandomClip(aggressiveVocalClips, 0.85f);
            }
        }

        private void ExecuteAttackOnPlayer(Transform playerTransform)
        {
            if (playerTransform == null) return;
            IDamageable damageable = playerTransform.GetComponent<IDamageable>();
            damageable?.ApplyDamage(attackDamage, "Sintya");
        }

        private bool IsObservedByCamera(Transform playerTransform)
        {
            if (playerTransform == null) return false;
            Vector3 toSintya = (transform.position + Vector3.up * 1.3f) - (playerTransform.position + Vector3.up * 1.5f);
            return Vector3.Angle(playerTransform.forward, toSintya) < 62f && toSintya.magnitude < 25f;
        }

        private void PlayRandomClip(AudioClip[] clips, float volume)
        {
            if (clips == null || clips.Length == 0) return;
            AudioClip chosen = clips[Random.Range(0, clips.Length)];
            _audio?.PlayOneShot3D(chosen, transform.position, AudioBus.SFX_Sintya, volume);
        }
    }
}
