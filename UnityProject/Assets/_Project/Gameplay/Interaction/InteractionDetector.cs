using UnityEngine;
using RedQueen.Systems.Core;
using RedQueen.Systems.Events;

namespace RedQueen.Gameplay.Interaction
{
    public sealed class InteractionDetector : MonoBehaviour
    {
        [SerializeField] private UnityEngine.Camera viewCamera;
        [SerializeField] private float maxDistance = 2.8f;
        [SerializeField] private float raycastIntervalSeconds = 0.05f;
        [SerializeField] private LayerMask interactableMask = ~0;

        private IInputStateSource _input;
        private IInteractable _currentTarget;
        private InteractionContext _currentContext;
        private float _nextScanTime;
        private string _lastPublishedId = string.Empty;
        private bool _lastCanInteract;

        private void Start()
        {
            if (viewCamera == null)
            {
                viewCamera = UnityEngine.Camera.main;
            }

            ServiceRegistry.Instance.TryResolve(out _input);
        }

        private void Update()
        {
            if (_input == null)
            {
                ServiceRegistry.Instance.TryResolve(out _input);
            }

            if (_input == null || !_input.IsGameplayInputEnabled)
            {
                ClearFocusIfNeeded();
                return;
            }

            if (Time.time >= _nextScanTime)
            {
                _nextScanTime = Time.time + Mathf.Max(0.02f, raycastIntervalSeconds);
                ScanTarget();
            }

            if (_currentTarget != null && _input.InteractPressedThisFrame)
            {
                if (_currentTarget.CanInteract(in _currentContext))
                {
                    _currentTarget.Interact(in _currentContext);
                    ScanTarget();
                }
            }
        }

        private void ScanTarget()
        {
            if (viewCamera == null)
            {
                ClearFocusIfNeeded();
                return;
            }

            Ray ray = viewCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            if (Physics.Raycast(ray, out RaycastHit hit, maxDistance, interactableMask, QueryTriggerInteraction.Collide))
            {
                IInteractable interactable = hit.collider.GetComponentInParent<IInteractable>();
                if (interactable != null)
                {
                    var context = new InteractionContext(gameObject, hit.point, hit.distance);
                    bool canInteract = interactable.CanInteract(in context);
                    _currentTarget = interactable;
                    _currentContext = context;

                    if (_lastPublishedId != interactable.InteractableId || _lastCanInteract != canInteract)
                    {
                        _lastPublishedId = interactable.InteractableId;
                        _lastCanInteract = canInteract;
                        EventBus.Global.Publish(new InteractionFocusChangedEvent(true, interactable.InteractableId, interactable.DisplayPrompt, canInteract));
                    }
                    return;
                }
            }

            ClearFocusIfNeeded();
        }

        private void ClearFocusIfNeeded()
        {
            if (_currentTarget != null || !string.IsNullOrEmpty(_lastPublishedId))
            {
                _currentTarget = null;
                _lastPublishedId = string.Empty;
                _lastCanInteract = false;
                EventBus.Global.Publish(new InteractionFocusChangedEvent(false, string.Empty, string.Empty, false));
            }
        }
    }
}
