using UnityEngine;
using RedQueen.Systems.Core;
using RedQueen.Systems.Events;

namespace RedQueen.Gameplay.Interaction
{
    public sealed class PowerPanelInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string panelId = "panel_main_grid";
        [SerializeField] private string circuitId = "MainLabGrid";
        [SerializeField] private bool isPowered = true;
        [SerializeField] private bool requiresRepairFuse;
        [SerializeField] private string requiredFuseItemId = "industrial_fuse_30a";

        public string InteractableId => panelId;
        public string CircuitId => circuitId;
        public bool IsPowered => isPowered;

        public string DisplayPrompt
        {
            get
            {
                if (requiresRepairFuse)
                {
                    return $"Replace Blown Fuse ({requiredFuseItemId})";
                }
                return isPowered ? $"Cut Power ({circuitId})" : $"Restore Power ({circuitId})";
            }
        }

        private void Start()
        {
            EventBus.Global.Publish(new ZonePowerChangedEvent(circuitId, isPowered && !requiresRepairFuse));
        }

        public bool CanInteract(in InteractionContext context)
        {
            if (!requiresRepairFuse) return true;
            return ServiceRegistry.Instance.TryResolve<IInventoryService>(out var inv) && inv.HasItem(requiredFuseItemId);
        }

        public void Interact(in InteractionContext context)
        {
            if (requiresRepairFuse)
            {
                if (ServiceRegistry.Instance.TryResolve<IInventoryService>(out var inv) && inv.TryConsumeItem(requiredFuseItemId))
                {
                    requiresRepairFuse = false;
                    isPowered = true;
                }
                else
                {
                    return;
                }
            }
            else
            {
                isPowered = !isPowered;
            }

            EventBus.Global.Publish(new ZonePowerChangedEvent(circuitId, isPowered));
            EventBus.Global.Publish(new AcousticImpulseEvent(panelId, transform.position, 62f, 15f, isPlayerCaused: true));
        }
    }
}
