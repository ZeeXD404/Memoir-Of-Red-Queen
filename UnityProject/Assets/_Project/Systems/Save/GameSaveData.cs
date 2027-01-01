using System;
using System.Collections.Generic;
using RedQueen.Systems.Core;

namespace RedQueen.Systems.Save
{
    [Serializable]
    public sealed class InventoryItemSaveEntry
    {
        public string itemId;
        public int quantity;
    }

    [Serializable]
    public sealed class WorldToggleSaveEntry
    {
        public string objectId;
        public bool state;
    }

    [Serializable]
    public sealed class RedQueenSaveState
    {
        public float neuralSyncRate = 0.45f;
        public float signalNoiseFloor = 0.30f;
        public float thermalLoad = 0.25f;
        public float reconstructionCoherence = 0.20f;
        public int completedIterations;
    }

    [Serializable]
    public sealed class SintyaSaveState
    {
        public SintyaBehavioralState currentState = SintyaBehavioralState.Dormant;
        public float stability = 0.72f;
        public float suspicion = 0.0f;
        public float posX;
        public float posY;
        public float posZ;
        public float rotY;
    }

    [Serializable]
    public sealed class GameSaveData
    {
        public int saveVersion = 1;
        public string savedAtUtc = string.Empty;
        public SceneRoute activeRoute = SceneRoute.Laboratory;
        public float playerHealth = 100f;
        public float playerPosX;
        public float playerPosY = 1.0f;
        public float playerPosZ;
        public float playerYaw;
        public bool isFlashlightOn;
        public List<InventoryItemSaveEntry> inventory = new List<InventoryItemSaveEntry>();
        public List<string> discoveredDocumentIds = new List<string>();
        public List<string> completedExperimentIds = new List<string>();
        public List<WorldToggleSaveEntry> worldStates = new List<WorldToggleSaveEntry>();
        public RedQueenSaveState redQueen = new RedQueenSaveState();
        public SintyaSaveState sintya = new SintyaSaveState();
    }

    [Serializable]
    public sealed class SaveEnvelope
    {
        public int schemaVersion = 1;
        public string sha256 = string.Empty;
        public string payloadJson = string.Empty;
    }
}
