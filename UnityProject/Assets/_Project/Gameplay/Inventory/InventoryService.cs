using System;
using System.Collections.Generic;
using RedQueen.Systems.Core;
using RedQueen.Systems.Events;
using RedQueen.Systems.Save;

namespace RedQueen.Gameplay.Inventory
{
    public sealed class InventoryService : IInventoryService, ISaveParticipant
    {
        private readonly Dictionary<string, int> _items = new Dictionary<string, int>();

        public string ParticipantId => "InventoryService";
        public int MaxSlots { get; }
        public float MaxWeightKg { get; }
        public float CurrentWeightKg { get; private set; }

        public InventoryService(int maxSlots = 16, float maxWeightKg = 14f)
        {
            MaxSlots = maxSlots;
            MaxWeightKg = maxWeightKg;
        }

        public IReadOnlyDictionary<string, int> Items => _items;

        public bool HasItem(string itemId, int quantity = 1)
        {
            return quantity > 0 && _items.TryGetValue(itemId, out int held) && held >= quantity;
        }

        public int GetQuantity(string itemId)
        {
            return _items.TryGetValue(itemId, out int held) ? held : 0;
        }

        public bool TryAddItem(string itemId, int quantity = 1)
        {
            if (quantity <= 0 || !InventoryItemCatalog.TryGet(itemId, out ItemDefinition def))
            {
                return false;
            }

            int currentQty = GetQuantity(itemId);
            if (currentQty == 0 && _items.Count >= MaxSlots)
            {
                return false;
            }

            if (currentQty + quantity > def.maxStack)
            {
                return false;
            }

            float addedWeight = def.unitWeightKg * quantity;
            if (CurrentWeightKg + addedWeight > MaxWeightKg + 0.0001f)
            {
                return false;
            }

            _items[itemId] = currentQty + quantity;
            RecalculateWeight();
            EventBus.Global.Publish(new InventoryChangedEvent(itemId, _items[itemId], CurrentWeightKg));
            return true;
        }

        public bool TryConsumeItem(string itemId, int quantity = 1)
        {
            if (quantity <= 0 || !HasItem(itemId, quantity))
            {
                return false;
            }

            int remaining = _items[itemId] - quantity;
            if (remaining <= 0)
            {
                _items.Remove(itemId);
            }
            else
            {
                _items[itemId] = remaining;
            }

            RecalculateWeight();
            EventBus.Global.Publish(new InventoryChangedEvent(itemId, remaining, CurrentWeightKg));
            return true;
        }

        public void WriteToSave(GameSaveData data)
        {
            data.inventory.Clear();
            foreach (KeyValuePair<string, int> kvp in _items)
            {
                data.inventory.Add(new InventoryItemSaveEntry { itemId = kvp.Key, quantity = kvp.Value });
            }
        }

        public void ReadFromSave(GameSaveData data)
        {
            _items.Clear();
            if (data?.inventory != null)
            {
                for (int i = 0; i < data.inventory.Count; i++)
                {
                    InventoryItemSaveEntry entry = data.inventory[i];
                    if (!string.IsNullOrEmpty(entry.itemId) && entry.quantity > 0)
                    {
                        _items[entry.itemId] = entry.quantity;
                    }
                }
            }
            RecalculateWeight();
        }

        private void RecalculateWeight()
        {
            float sum = 0f;
            foreach (KeyValuePair<string, int> kvp in _items)
            {
                if (InventoryItemCatalog.TryGet(kvp.Key, out ItemDefinition def))
                {
                    sum += def.unitWeightKg * kvp.Value;
                }
            }
            CurrentWeightKg = sum;
        }
    }
}
