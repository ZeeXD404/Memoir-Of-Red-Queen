using UnityEngine;
using RedQueen.Systems.Core;
using RedQueen.Systems.Save;

namespace RedQueen.Gameplay.Inventory
{
    public sealed class InventoryHost : MonoBehaviour
    {
        [SerializeField] private int maxSlots = 16;
        [SerializeField] private float maxWeightKg = 14f;

        private InventoryService _inventory;

        private void Awake()
        {
            _inventory = new InventoryService(maxSlots, maxWeightKg);
            ServiceRegistry.Instance.Register<IInventoryService>(_inventory);
        }

        private void Start()
        {
            if (ServiceRegistry.Instance.TryResolve<AtomicJsonSaveService>(out var save))
            {
                save.RegisterParticipant(_inventory);
            }
        }

        private void OnDestroy()
        {
            if (_inventory != null && ServiceRegistry.Instance.TryResolve<AtomicJsonSaveService>(out var save))
            {
                save.UnregisterParticipant(_inventory);
            }
            ServiceRegistry.Instance.Unregister<IInventoryService>();
        }
    }
}
