using UnityEngine;
using UnityEngine.InputSystem;
using RedQueen.Systems.Core;

namespace RedQueen.Systems.Input
{
    public sealed class PlatformInputService : MonoBehaviour, IInputStateSource, IMobileInputSink
    {
        [SerializeField] private InputActionAsset inputActions;
        [SerializeField] private float pcLookSensitivity = 0.12f;
        [SerializeField] private float touchLookSensitivity = 0.25f;
        [SerializeField] private bool forceTouchModeInEditor;

        private InputAction _moveAction;
        private InputAction _lookAction;
        private InputAction _sprintAction;
        private InputAction _crouchAction;
        private InputAction _interactAction;
        private InputAction _flashlightAction;
        private InputAction _inventoryAction;
        private InputAction _pauseAction;

        private Vector2 _virtualMoveAxis;
        private Vector2 _accumulatedTouchLook;
        private bool _virtualSprintHeld;
        private bool _virtualCrouchQueued;
        private bool _virtualInteractQueued;
        private bool _virtualFlashlightQueued;
        private bool _virtualInventoryQueued;
        private bool _virtualPauseQueued;

        public Vector2 MoveAxis { get; private set; }
        public Vector2 LookDelta { get; private set; }
        public bool SprintHeld { get; private set; }
        public bool CrouchPressedThisFrame { get; private set; }
        public bool InteractPressedThisFrame { get; private set; }
        public bool FlashlightPressedThisFrame { get; private set; }
        public bool InventoryPressedThisFrame { get; private set; }
        public bool PausePressedThisFrame { get; private set; }
        public bool IsGameplayInputEnabled { get; private set; } = true;

        public bool IsTouchModeActive =>
            forceTouchModeInEditor || Application.isMobilePlatform || Touchscreen.current != null && Mouse.current == null;

        private void Awake()
        {
            ServiceRegistry.Instance.Register<IInputStateSource>(this);
            ServiceRegistry.Instance.Register<IMobileInputSink>(this);

            if (inputActions != null)
            {
                InputActionMap playerMap = inputActions.FindActionMap("Player", throwIfNotFound: false);
                if (playerMap != null)
                {
                    _moveAction = playerMap.FindAction("Move");
                    _lookAction = playerMap.FindAction("Look");
                    _sprintAction = playerMap.FindAction("Sprint");
                    _crouchAction = playerMap.FindAction("Crouch");
                    _interactAction = playerMap.FindAction("Interact");
                    _flashlightAction = playerMap.FindAction("Flashlight");
                    _inventoryAction = playerMap.FindAction("Inventory");
                    _pauseAction = playerMap.FindAction("Pause");
                }
            }
        }

        private void OnEnable()
        {
            inputActions?.Enable();
        }

        private void OnDisable()
        {
            inputActions?.Disable();
        }

        private void OnDestroy()
        {
            ServiceRegistry.Instance.Unregister<IInputStateSource>();
            ServiceRegistry.Instance.Unregister<IMobileInputSink>();
        }

        private void Update()
        {
            PausePressedThisFrame = (_pauseAction != null && _pauseAction.WasPressedThisFrame()) || _virtualPauseQueued;
            _virtualPauseQueued = false;

            if (!IsGameplayInputEnabled)
            {
                MoveAxis = Vector2.zero;
                LookDelta = Vector2.zero;
                SprintHeld = false;
                CrouchPressedThisFrame = false;
                InteractPressedThisFrame = false;
                FlashlightPressedThisFrame = false;
                InventoryPressedThisFrame = false;
                ClearQueuedVirtualActions();
                return;
            }

            Vector2 hardwareMove = _moveAction != null ? _moveAction.ReadValue<Vector2>() : Vector2.zero;
            Vector2 combinedMove = hardwareMove.sqrMagnitude > 0.001f ? hardwareMove : _virtualMoveAxis;
            MoveAxis = Vector2.ClampMagnitude(combinedMove, 1f);

            Vector2 hardwareLook = _lookAction != null ? _lookAction.ReadValue<Vector2>() * pcLookSensitivity : Vector2.zero;
            Vector2 touchLook = _accumulatedTouchLook * touchLookSensitivity;
            LookDelta = hardwareLook + touchLook;
            _accumulatedTouchLook = Vector2.zero;

            bool hardwareSprint = _sprintAction != null && _sprintAction.IsPressed();
            SprintHeld = hardwareSprint || _virtualSprintHeld;

            CrouchPressedThisFrame = (_crouchAction != null && _crouchAction.WasPressedThisFrame()) || _virtualCrouchQueued;
            InteractPressedThisFrame = (_interactAction != null && _interactAction.WasPressedThisFrame()) || _virtualInteractQueued;
            FlashlightPressedThisFrame = (_flashlightAction != null && _flashlightAction.WasPressedThisFrame()) || _virtualFlashlightQueued;
            InventoryPressedThisFrame = (_inventoryAction != null && _inventoryAction.WasPressedThisFrame()) || _virtualInventoryQueued;

            ClearQueuedVirtualActions();
        }

        public void SetGameplayInputEnabled(bool enabled)
        {
            IsGameplayInputEnabled = enabled;
            if (!enabled)
            {
                _virtualMoveAxis = Vector2.zero;
                _virtualSprintHeld = false;
                _accumulatedTouchLook = Vector2.zero;
            }
        }

        public void SetSensitivity(float pcSensitivity, float touchSensitivity)
        {
            pcLookSensitivity = Mathf.Clamp(pcSensitivity, 0.02f, 2f);
            touchLookSensitivity = Mathf.Clamp(touchSensitivity, 0.05f, 3f);
        }

        public void SetVirtualMove(Vector2 moveAxis) => _virtualMoveAxis = Vector2.ClampMagnitude(moveAxis, 1f);
        public void AddTouchLookDelta(Vector2 delta) => _accumulatedTouchLook += delta;
        public void SetVirtualSprint(bool held) => _virtualSprintHeld = held;
        public void TriggerVirtualCrouch() => _virtualCrouchQueued = true;
        public void TriggerVirtualInteract() => _virtualInteractQueued = true;
        public void TriggerVirtualFlashlight() => _virtualFlashlightQueued = true;
        public void TriggerVirtualInventory() => _virtualInventoryQueued = true;
        public void TriggerVirtualPause() => _virtualPauseQueued = true;

        private void ClearQueuedVirtualActions()
        {
            _virtualCrouchQueued = false;
            _virtualInteractQueued = false;
            _virtualFlashlightQueued = false;
            _virtualInventoryQueued = false;
        }
    }
}
