using System.Collections.Generic;
using UnityEngine;
using RedQueen.Systems.Camera;
using RedQueen.Systems.Core;
using RedQueen.Systems.Events;
using RedQueen.Systems.Save;

namespace RedQueen.Gameplay.Player
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class FirstPersonPlayerController : MonoBehaviour, IPlayerLockController, IDamageable, ISaveParticipant
    {
        [Header("References")]
        [SerializeField] private FirstPersonCameraController cameraController;
        [SerializeField] private Light flashlight;
        [SerializeField] private LocomotionConfig config = LocomotionConfig.Default;

        [Header("Physics & Dimensions")]
        [SerializeField] private float gravity = -19.62f;
        [SerializeField] private float standHeight = 1.80f;
        [SerializeField] private float crouchHeight = 1.15f;
        [SerializeField] private float stepDistanceWalk = 1.75f;
        [SerializeField] private float stepDistanceSprint = 1.45f;
        [SerializeField] private LayerMask ceilingCheckMask = ~0;

        [Header("Audio")]
        [SerializeField] private AudioClip[] concreteFootsteps;
        [SerializeField] private AudioClip[] tileFootsteps;
        [SerializeField] private AudioClip[] metalFootsteps;
        [SerializeField] private AudioClip flashlightToggleClip;

        private CharacterController _controller;
        private IInputStateSource _input;
        private IAudioService _audio;
        private readonly HashSet<string> _movementLocks = new HashSet<string>();
        private readonly HashSet<string> _cameraLocks = new HashSet<string>();

        private Vector3 _planarVelocity;
        private float _verticalVelocity;
        private float _currentStamina;
        private float _stepAccumulatedDistance;
        private bool _isExhausted;
        private bool _wantsCrouch;
        private float _health = 100f;

        public string ParticipantId => "PlayerController";
        public bool IsMovementLocked => _movementLocks.Count > 0;
        public bool IsCameraLocked => _cameraLocks.Count > 0;
        public Transform PlayerTransform => transform;
        public PlayerStance CurrentStance { get; private set; }
        public float NormalizedStamina => config.maxStamina > 0f ? _currentStamina / config.maxStamina : 0f;
        public float CurrentHealth => _health;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _currentStamina = config.maxStamina;
            ServiceRegistry.Instance.Register<IPlayerLockController>(this);
        }

        private void Start()
        {
            ServiceRegistry.Instance.TryResolve(out _input);
            ServiceRegistry.Instance.TryResolve(out _audio);
            if (ServiceRegistry.Instance.TryResolve<AtomicJsonSaveService>(out var saveService))
            {
                saveService.RegisterParticipant(this);
            }
        }

        private void OnDestroy()
        {
            ServiceRegistry.Instance.Unregister<IPlayerLockController>();
            if (ServiceRegistry.Instance.TryResolve<AtomicJsonSaveService>(out var saveService))
            {
                saveService.UnregisterParticipant(this);
            }
        }

        private void Update()
        {
            if (_input == null)
            {
                ServiceRegistry.Instance.TryResolve(out _input);
            }

            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            HandleFlashlightToggle();
            UpdateMovement(dt);
        }

        public void SetMovementLocked(bool locked, string sourceId)
        {
            if (string.IsNullOrEmpty(sourceId)) return;
            if (locked) _movementLocks.Add(sourceId);
            else _movementLocks.Remove(sourceId);
        }

        public void SetCameraLocked(bool locked, string sourceId)
        {
            if (string.IsNullOrEmpty(sourceId)) return;
            if (locked) _cameraLocks.Add(sourceId);
            else _cameraLocks.Remove(sourceId);
            cameraController?.SetLookLocked(IsCameraLocked);
        }

        public void ApplyDamage(float amount, string attackerId)
        {
            if (amount <= 0f || _health <= 0f) return;
            _health = Mathf.Max(0f, _health - amount);
            EventBus.Global.Publish(new PlayerInjuredEvent(amount, _health, attackerId));

            if (_health <= 0f && ServiceRegistry.Instance.TryResolve<IGameStateService>(out var gameState))
            {
                gameState.TriggerGameOver($"Killed by {attackerId}");
            }
        }

        public void WriteToSave(GameSaveData data)
        {
            data.playerHealth = _health;
            data.playerPosX = transform.position.x;
            data.playerPosY = transform.position.y;
            data.playerPosZ = transform.position.z;
            data.playerYaw = transform.eulerAngles.y;
            data.isFlashlightOn = flashlight != null && flashlight.enabled;
        }

        public void ReadFromSave(GameSaveData data)
        {
            _health = data.playerHealth;
            _controller.enabled = false;
            transform.position = new Vector3(data.playerPosX, data.playerPosY, data.playerPosZ);
            transform.rotation = Quaternion.Euler(0f, data.playerYaw, 0f);
            _controller.enabled = true;

            if (flashlight != null)
            {
                flashlight.enabled = data.isFlashlightOn;
            }
        }

        private void HandleFlashlightToggle()
        {
            if (_input != null && _input.IsGameplayInputEnabled && _input.FlashlightPressedThisFrame && flashlight != null)
            {
                flashlight.enabled = !flashlight.enabled;
                _audio?.PlayOneShot3D(flashlightToggleClip, transform.position, AudioBus.SFX_Player, 0.65f);
            }
        }

        private void UpdateMovement(float dt)
        {
            bool inputActive = !IsMovementLocked && _input != null && _input.IsGameplayInputEnabled;

            if (inputActive && _input.CrouchPressedThisFrame)
            {
                if (!_wantsCrouch || CanStandUp())
                {
                    _wantsCrouch = !_wantsCrouch;
                }
            }

            Vector2 moveInput = inputActive ? _input.MoveAxis : Vector2.zero;
            bool hasMove = moveInput.sqrMagnitude > 0.01f;
            bool wantsSprint = inputActive && _input.SprintHeld;

            CurrentStance = PlayerLocomotionMath.ResolveStance(_wantsCrouch, wantsSprint, hasMove, _currentStamina, ref _isExhausted, in config);
            _currentStamina = PlayerLocomotionMath.UpdateStamina(_currentStamina, CurrentStance, hasMove, dt, in config);

            UpdateCharacterHeight(dt);

            Vector3 desiredDir = transform.right * moveInput.x + transform.forward * moveInput.y;
            if (desiredDir.sqrMagnitude > 1f)
            {
                desiredDir.Normalize();
            }

            float targetSpeed = PlayerLocomotionMath.GetTargetSpeed(CurrentStance, in config);
            Vector3 targetVelocity = desiredDir * targetSpeed;
            float rate = hasMove ? config.acceleration : config.deceleration;
            _planarVelocity = Vector3.MoveTowards(_planarVelocity, targetVelocity, rate * dt);

            if (_controller.isGrounded && _verticalVelocity < 0f)
            {
                _verticalVelocity = -2f;
            }
            else
            {
                _verticalVelocity += gravity * dt;
            }

            Vector3 motion = (_planarVelocity + Vector3.up * _verticalVelocity) * dt;
            _controller.Move(motion);

            float planarSpeed = _planarVelocity.magnitude;
            UpdateFootsteps(planarSpeed, dt);

            if (cameraController != null)
            {
                float normSpeed = config.sprintSpeed > 0f ? planarSpeed / config.walkSpeed : 0f;
                cameraController.UpdateCamera(dt, normSpeed, CurrentStance == PlayerStance.Sprinting, CurrentStance == PlayerStance.Crouching, _controller.isGrounded);
            }
        }

        private void UpdateCharacterHeight(float dt)
        {
            float targetHeight = CurrentStance == PlayerStance.Crouching ? crouchHeight : standHeight;
            _controller.height = Mathf.Lerp(_controller.height, targetHeight, 1f - Mathf.Exp(-12f * dt));
            _controller.center = new Vector3(0f, _controller.height * 0.5f, 0f);
        }

        private bool CanStandUp()
        {
            float radius = Mathf.Max(0.15f, _controller.radius * 0.9f);
            Vector3 start = transform.position + Vector3.up * crouchHeight;
            float clearanceNeeded = Mathf.Max(0.05f, standHeight - crouchHeight);
            return !Physics.SphereCast(start, radius, Vector3.up, out _, clearanceNeeded, ceilingCheckMask, QueryTriggerInteraction.Ignore);
        }

        private void UpdateFootsteps(float planarSpeed, float dt)
        {
            if (!_controller.isGrounded || planarSpeed < 0.35f)
            {
                return;
            }

            _stepAccumulatedDistance += planarSpeed * dt;
            float stepThreshold = CurrentStance == PlayerStance.Sprinting ? stepDistanceSprint : stepDistanceWalk;
            if (_stepAccumulatedDistance < stepThreshold)
            {
                return;
            }

            _stepAccumulatedDistance = 0f;
            SurfaceType surface = DetectSurfaceUnderfoot();
            AudioClip clip = SelectFootstepClip(surface);
            float volume = CurrentStance == PlayerStance.Crouching ? 0.3f : (CurrentStance == PlayerStance.Sprinting ? 0.9f : 0.55f);
            _audio?.PlayOneShot3D(clip, transform.position, AudioBus.SFX_Player, volume, Random.Range(0.94f, 1.06f));

            float db = PlayerLocomotionMath.ComputeNoiseLoudnessDb(CurrentStance, planarSpeed);
            float radius = PlayerLocomotionMath.ComputeNoiseRadiusMeters(db);
            if (radius > 0f)
            {
                EventBus.Global.Publish(new AcousticImpulseEvent("PlayerFootstep", transform.position, db, radius, isPlayerCaused: true));
            }
        }

        private SurfaceType DetectSurfaceUnderfoot()
        {
            if (Physics.Raycast(transform.position + Vector3.up * 0.2f, Vector3.down, out RaycastHit hit, 0.8f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.CompareTag("SurfaceMetal")) return SurfaceType.Metal;
                if (hit.collider.CompareTag("SurfaceTile")) return SurfaceType.Tile;
            }
            return SurfaceType.Concrete;
        }

        private AudioClip SelectFootstepClip(SurfaceType surface)
        {
            AudioClip[] pool = surface switch
            {
                SurfaceType.Metal => metalFootsteps,
                SurfaceType.Tile => tileFootsteps,
                _ => concreteFootsteps
            };

            if (pool == null || pool.Length == 0)
            {
                return null;
            }

            return pool[Random.Range(0, pool.Length)];
        }
    }
}
