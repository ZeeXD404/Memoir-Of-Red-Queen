using UnityEngine;
using RedQueen.Systems.Core;

namespace RedQueen.Gameplay.Inventory
{
    public sealed class CollectibleItemInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string itemId = "reagent_neuro_sedative";
        [SerializeField] private int quantity = 1;
        [SerializeField] private bool destroyOnPickup = true;

        public string InteractableId => $"pickup_{itemId}";

        public string DisplayPrompt
        {
            get
            {
                string label = InventoryItemCatalog.TryGet(itemId, out var def) ? def.displayName : itemId;
                return quantity > 1 ? $"Take {label} (x{quantity})" : $"Take {label}";
            }
        }

        public bool CanInteract(in InteractionContext context)
        {
            return ServiceRegistry.Instance.TryResolve<IInventoryService>(out _);
        }

        public void Interact(in InteractionContext context)
        {
            if (ServiceRegistry.Instance.TryResolve<IInventoryService>(out var inventory) &&
                inventory.TryAddItem(itemId, quantity))
            {
                if (destroyOnPickup)
                {
                    gameObject.SetActive(false);
                }
            }
        }
    }
}
