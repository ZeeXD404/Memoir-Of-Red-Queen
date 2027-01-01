using UnityEngine;
using RedQueen.Systems.Core;
using RedQueen.Systems.Events;

namespace RedQueen.Gameplay.Interaction
{
    public sealed class DoorInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string doorId = "door_lab_main";
        [SerializeField] private Transform doorLeaf;
        [SerializeField] private float openAngle = 92f;
        [SerializeField] private float swingSpeed = 160f;
        [SerializeField] private bool isLocked;
        [SerializeField] private string requiredKeyItemId = string.Empty;
        [SerializeField] private bool isOpen;

        private Quaternion _closedRotation;
        private Quaternion _openRotation;

        public string InteractableId => doorId;
        public bool IsOpen => isOpen;
        public bool IsLocked => isLocked;

        public string DisplayPrompt
        {
            get
            {
                if (isLocked)
                {
                    return string.IsNullOrEmpty(requiredKeyItemId) ? "Locked" : $"Locked (Requires {requiredKeyItemId})";
                }
                return isOpen ? "Close Door" : "Open Door";
            }
        }

        private void Awake()
        {
            if (doorLeaf == null)
            {
                doorLeaf = transform;
            }

            _closedRotation = doorLeaf.localRotation;
            _openRotation = _closedRotation * Quaternion.Euler(0f, openAngle, 0f);
        }

        private void Update()
        {
            Quaternion target = isOpen ? _openRotation : _closedRotation;
            if (Quaternion.Angle(doorLeaf.localRotation, target) > 0.1f)
            {
                doorLeaf.localRotation = Quaternion.RotateTowards(doorLeaf.localRotation, target, swingSpeed * Time.deltaTime);
            }
        }

        public bool CanInteract(in InteractionContext context)
        {
            if (!isLocked)
            {
                return true;
            }

            if (!string.IsNullOrEmpty(requiredKeyItemId) &&
                ServiceRegistry.Instance.TryResolve<IInventoryService>(out var inventory) &&
                inventory.HasItem(requiredKeyItemId))
            {
                return true;
            }

            return false;
        }

        public void Interact(in InteractionContext context)
        {
            if (isLocked)
            {
                if (!string.IsNullOrEmpty(requiredKeyItemId) &&
                    ServiceRegistry.Instance.TryResolve<IInventoryService>(out var inventory) &&
                    inventory.HasItem(requiredKeyItemId))
                {
                    isLocked = false;
                }
                else
                {
                    return;
                }
            }

            ToggleDoor(isPlayerCaused: true);
        }

        public void ForceOpenByAI()
        {
            if (!isLocked && !isOpen)
            {
                ToggleDoor(isPlayerCaused: false);
            }
        }

        public void SetDoorState(bool open, bool locked)
        {
            isOpen = open;
            isLocked = locked;
            if (doorLeaf != null)
            {
                doorLeaf.localRotation = isOpen ? _openRotation : _closedRotation;
            }
        }

        private void ToggleDoor(bool isPlayerCaused)
        {
            isOpen = !isOpen;
            EventBus.Global.Publish(new AcousticImpulseEvent(doorId, transform.position, 54f, 11f, isPlayerCaused));
        }
    }
}
