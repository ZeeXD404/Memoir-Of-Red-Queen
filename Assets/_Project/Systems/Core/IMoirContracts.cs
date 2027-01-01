// Memoir of Red Queen — Phase 0 Core Architecture Contracts
// NOTE: Blueprint contracts only. Zero Phase 1 gameplay implementation.
// Compilation pending Unity 6 LTS Editor environment.

using System;
using System.Collections.Generic;
using UnityEngine;

namespace MemoirOfRedQueen.Core
{
    public enum PlatformProfile
    {
        WindowsPC,
        AndroidBalanced,
        AndroidPerformance
    }

    public enum SintyaState
    {
        Dormant,
        Resting,
        Awakening,
        Wandering,
        Investigating,
        Following,
        Aggressive,
        Pursuing,
        Attacking,
        Stabilized
    }

    public enum StabilityBand
    {
        Critical,
        Unstable,
        Transitional,
        Stable
    }

    public interface IPlayerInputProvider
    {
        Vector2 MoveAxis { get; }
        Vector2 LookDelta { get; }
        bool IsSprinting { get; }
        bool IsCrouching { get; }
        bool InteractPressed { get; }
        PlatformProfile ActiveProfile { get; }
    }

    public interface IInteractable
    {
        string InteractableId { get; }
        string DisplayPromptKey { get; }
        bool CanInteract(object context);
        void Interact(object context);
    }

    public interface IInventoryService
    {
        int Capacity { get; }
        int UsedSlots { get; }
        bool TryAddItem(string itemId, int quantity);
        bool TryRemoveItem(string itemId, int quantity);
        bool ContainsItem(string itemId, int minQuantity = 1);
    }

    public interface ISintyaStabilityProvider
    {
        float NormalizedStability { get; }
        StabilityBand CurrentBand { get; }
        SintyaState CurrentState { get; }
        event Action<float, StabilityBand> OnStabilityChanged;
        void ApplyStabilityDelta(float delta, string reasonCode);
    }

    [Serializable]
    public sealed class SaveEnvelope
    {
        public int schemaVersion = 1;
        public string appVersion = "0.1.0";
        public string timestampUtc = string.Empty;
        public string sha256Payload = string.Empty;
        public string payloadJson = string.Empty;
    }

    public interface ISaveService
    {
        bool TrySaveSlot(string slotId, SaveEnvelope envelope, out string errorMessage);
        bool TryLoadSlot(string slotId, out SaveEnvelope envelope, out string errorMessage);
        bool HasValidSlot(string slotId);
    }

    public interface IAnomalyEventDefinition
    {
        string EventId { get; }
        int Priority { get; }
        float CooldownSeconds { get; }
        float MaxFrequencyPerHour { get; }
        float MinDistanceMeters { get; }
        IReadOnlyList<string> CompatibleObjectiveIds { get; }
    }
}
