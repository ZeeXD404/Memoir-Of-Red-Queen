using System;
using System.Collections.Generic;

namespace RedQueen.Gameplay.Inventory
{
    public enum ItemCategory
    {
        KeyItem = 0,
        Reagent = 1,
        Tool = 2,
        NeuralMedia = 3
    }

    [Serializable]
    public sealed class ItemDefinition
    {
        public string itemId;
        public string displayName;
        public ItemCategory category;
        public float unitWeightKg;
        public int maxStack;
        public string description;
    }

    public static class InventoryItemCatalog
    {
        private static readonly Dictionary<string, ItemDefinition> Definitions = new Dictionary<string, ItemDefinition>
        {
            ["keycard_containment_b"] = new ItemDefinition
            {
                itemId = "keycard_containment_b",
                displayName = "Containment Bay B Keycard",
                category = ItemCategory.KeyItem,
                unitWeightKg = 0.05f,
                maxStack = 1,
                description = "High-clearance RFID card assigned to Prof. Jee Miko."
            },
            ["keycard_basement"] = new ItemDefinition
            {
                itemId = "keycard_basement",
                displayName = "Sub-Level Basement Keycard",
                category = ItemCategory.KeyItem,
                unitWeightKg = 0.05f,
                maxStack = 1,
                description = "Restricted access credential for backup generators and Red Queen cold storage."
            },
            ["industrial_fuse_30a"] = new ItemDefinition
            {
                itemId = "industrial_fuse_30a",
                displayName = "30A Breaker Fuse",
                category = ItemCategory.Tool,
                unitWeightKg = 0.45f,
                maxStack = 4,
                description = "Replacement high-voltage cartridge fuse for laboratory breaker panels."
            },
            ["reagent_neuro_sedative"] = new ItemDefinition
            {
                itemId = "reagent_neuro_sedative",
                displayName = "Neuro-Sedative Alpha",
                category = ItemCategory.Reagent,
                unitWeightKg = 0.35f,
                maxStack = 10,
                description = "Dampens synaptic hyper-oscillation in synthetic neural tissue."
            },
            ["reagent_cryo_buffer"] = new ItemDefinition
            {
                itemId = "reagent_cryo_buffer",
                displayName = "Cryo-Stabilizer Buffer",
                category = ItemCategory.Reagent,
                unitWeightKg = 0.40f,
                maxStack = 10,
                description = "Prevents exothermic denaturation during neural compounding."
            },
            ["reagent_synaptic_catalyst"] = new ItemDefinition
            {
                itemId = "reagent_synaptic_catalyst",
                displayName = "Synaptic Catalyst S-9",
                category = ItemCategory.Reagent,
                unitWeightKg = 0.25f,
                maxStack = 10,
                description = "Accelerates signal alignment between Red Queen weights and host tissue."
            },
            ["compound_stabilizer_rq4"] = new ItemDefinition
            {
                itemId = "compound_stabilizer_rq4",
                displayName = "Stabilizer Vial RQ-4",
                category = ItemCategory.Reagent,
                unitWeightKg = 0.30f,
                maxStack = 3,
                description = "Synthesized stabilizing compound calibrated for Sintya."
            }
        };

        public static bool TryGet(string itemId, out ItemDefinition def)
        {
            if (string.IsNullOrEmpty(itemId))
            {
                def = null;
                return false;
            }
            return Definitions.TryGetValue(itemId, out def);
        }

        public static IReadOnlyDictionary<string, ItemDefinition> All => Definitions;
    }
}
