using UnityEngine;
using RedQueen.Systems.Core;

namespace RedQueen.Systems.Camera
{
    public sealed class FirstPersonCameraController : MonoBehaviour
    {
        [Header("Look Limits")]
        [SerializeField] private Transform playerBody;
        [SerializeField] private UnityEngine.Camera playerCamera;
        [SerializeField] private float minPitch = -80f;
        [SerializeField] private float maxPitch = 80f;

        [Header("Head Bob & Breathing")]
        [SerializeField] private float bobFrequency = 9.5f;
        [SerializeField] private float bobAmplitude = 0.032f;
        [SerializeField] private float sprintBobMultiplier = 1.45f;
        [SerializeField] private float crouchEyeHeight = 1.05f;
        [SerializeField] private float standEyeHeight = 1.65f;
        [SerializeField] private float eyeHeightLerpSpeed = 10f;

        [Header("FOV Dynamics")]
        [SerializeField] private float baseFov = 68f;
        [SerializeField] private float sprintFov = 74f;
        [SerializeField] private float fovLerpSpeed = 8f;

        private IInputStateSource _input;
        private float _pitch;
        private float _bobTimer;
        private float _currentEyeHeight;
        private bool _isLookLocked;

        public float CurrentPitch => _pitch;

        private void Awake()
        {
            _currentEyeHeight = standEyeHeight;
            if (playerCamera == null)
            {
                playerCamera = GetComponentInChildren<UnityEngine.Camera>();
            }
        }

        private void Start()
        {
            ServiceRegistry.Instance.TryResolve(out _input);
        }

        public void SetLookLocked(bool locked)
        {
            _isLookLocked = locked;
        }

        public void SetImmediateYawPitch(float yaw, float pitch)
        {
            if (playerBody != null)
            {
                playerBody.rotation = Quaternion.Euler(0f, yaw, 0f);
            }

            _pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
            transform.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
        }

        public void UpdateCamera(float deltaTime, float normalizedPlanarSpeed, bool isSprinting, bool isCrouching, bool isGrounded)
        {
            if (_input == null)
            {
                ServiceRegistry.Instance.TryResolve(out _input);
            }

            if (!_isLookLocked && _input != null && _input.IsGameplayInputEnabled)
            {
                Vector2 lookDelta = _input.LookDelta;
                if (playerBody != null && Mathf.Abs(lookDelta.x) > 0.0001f)
                {
                    playerBody.Rotate(Vector3.up, lookDelta.x, Space.World);
                }

                _pitch = Mathf.Clamp(_pitch - lookDelta.y, minPitch, maxPitch);
                transform.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
            }

            float targetEyeHeight = isCrouching ? crouchEyeHeight : standEyeHeight;
            _currentEyeHeight = Mathf.Lerp(_currentEyeHeight, targetEyeHeight, 1f - Mathf.Exp(-eyeHeightLerpSpeed * deltaTime));

            float bobOffset = 0f;
            if (isGrounded && normalizedPlanarSpeed > 0.1f)
            {
                float speedFactor = isSprinting ? sprintBobMultiplier : 1f;
                _bobTimer += deltaTime * bobFrequency * speedFactor * Mathf.Clamp01(normalizedPlanarSpeed);
                bobOffset = Mathf.Sin(_bobTimer) * bobAmplitude * (isSprinting ? 1.25f : 1f);
            }
            else
            {
                _bobTimer = 0f;
            }

            Vector3 localPos = transform.localPosition;
            localPos.y = _currentEyeHeight + bobOffset;
            transform.localPosition = localPos;

            if (playerCamera != null)
            {
                float targetFov = isSprinting && normalizedPlanarSpeed > 0.25f ? sprintFov : baseFov;
                playerCamera.fieldOfView = Mathf.Lerp(playerCamera.fieldOfView, targetFov, 1f - Mathf.Exp(-fovLerpSpeed * deltaTime));
            }
        }
    }
}
