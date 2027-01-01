using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using RedQueen.Systems.Core;

namespace RedQueen.UI
{
    public sealed class MobileControlsOverlay : MonoBehaviour, IDragHandler, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] private RectTransform safeAreaRoot;
        [SerializeField] private RectTransform joystickOuter;
        [SerializeField] private RectTransform joystickHandle;
        [SerializeField] private float joystickRadius = 72f;
        [SerializeField] private Button sprintButton;
        [SerializeField] private Button crouchButton;
        [SerializeField] private Button interactButton;
        [SerializeField] private Button flashlightButton;
        [SerializeField] private Button pauseButton;

        private IMobileInputSink _mobileSink;
        private IInputStateSource _inputSource;
        private bool _sprintToggleActive;
        private Rect _lastSafeArea;

        private void Start()
        {
            ServiceRegistry.Instance.TryResolve(out _mobileSink);
            ServiceRegistry.Instance.TryResolve(out _inputSource);

            bool showMobile = _inputSource != null && _inputSource.IsTouchModeActive;
            gameObject.SetActive(showMobile);

            crouchButton?.onClick.AddListener(() => _mobileSink?.TriggerVirtualCrouch());
            interactButton?.onClick.AddListener(() => _mobileSink?.TriggerVirtualInteract());
            flashlightButton?.onClick.AddListener(() => _mobileSink?.TriggerVirtualFlashlight());
            pauseButton?.onClick.AddListener(() => _mobileSink?.TriggerVirtualPause());
            sprintButton?.onClick.AddListener(() =>
            {
                _sprintToggleActive = !_sprintToggleActive;
                _mobileSink?.SetVirtualSprint(_sprintToggleActive);
            });

            ApplySafeArea();
        }

        private void Update()
        {
            if (Screen.safeArea != _lastSafeArea)
            {
                ApplySafeArea();
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            ProcessPointer(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            ProcessPointer(eventData);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (joystickHandle != null)
            {
                joystickHandle.anchoredPosition = Vector2.zero;
            }
            _mobileSink?.SetVirtualMove(Vector2.zero);
        }

        private void ProcessPointer(PointerEventData eventData)
        {
            if (joystickOuter == null) return;

            if (eventData.position.x > Screen.width * 0.45f)
            {
                _mobileSink?.AddTouchLookDelta(eventData.delta);
                return;
            }

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(joystickOuter, eventData.position, eventData.pressEventCamera, out Vector2 local))
            {
                Vector2 clamped = Vector2.ClampMagnitude(local, joystickRadius);
                if (joystickHandle != null)
                {
                    joystickHandle.anchoredPosition = clamped;
                }
                _mobileSink?.SetVirtualMove(clamped / joystickRadius);
            }
        }

        private void ApplySafeArea()
        {
            if (safeAreaRoot == null || Screen.width <= 0 || Screen.height <= 0) return;
            _lastSafeArea = Screen.safeArea;
            Vector2 anchorMin = _lastSafeArea.position;
            Vector2 anchorMax = _lastSafeArea.position + _lastSafeArea.size;
            anchorMin.x /= Screen.width;
            anchorMin.y /= Screen.height;
            anchorMax.x /= Screen.width;
            anchorMax.y /= Screen.height;
            safeAreaRoot.anchorMin = anchorMin;
            safeAreaRoot.anchorMax = anchorMax;
        }
    }
}
