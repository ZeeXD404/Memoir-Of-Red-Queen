using System;
using UnityEngine;

namespace RedQueen.Systems.Core
{
    public readonly struct InteractionContext
    {
        public GameObject Interactor { get; }
        public Vector3 HitPoint { get; }
        public float Distance { get; }

        public InteractionContext(GameObject interactor, Vector3 hitPoint, float distance)
        {
            Interactor = interactor;
            HitPoint = hitPoint;
            Distance = distance;
        }
    }

    public interface IInteractable
    {
        string InteractableId { get; }
        string DisplayPrompt { get; }
        bool CanInteract(in InteractionContext context);
        void Interact(in InteractionContext context);
    }

    public interface IGameStateService
    {
        GameState CurrentState { get; }
        bool TryTransitionTo(GameState targetState);
        void PauseGame();
        void ResumeGame();
        void TriggerGameOver(string reason);
    }

    public interface ISceneLoader
    {
        SceneRoute ActiveRoute { get; }
        void LoadRoute(SceneRoute route, Action onComplete = null);
    }

    public interface IInputStateSource
    {
        Vector2 MoveAxis { get; }
        Vector2 LookDelta { get; }
        bool SprintHeld { get; }
        bool CrouchPressedThisFrame { get; }
        bool InteractPressedThisFrame { get; }
        bool FlashlightPressedThisFrame { get; }
        bool InventoryPressedThisFrame { get; }
        bool PausePressedThisFrame { get; }
        bool IsGameplayInputEnabled { get; }
        bool IsTouchModeActive { get; }
        void SetGameplayInputEnabled(bool enabled);
        void SetSensitivity(float pcSensitivity, float touchSensitivity);
    }

    public interface IMobileInputSink
    {
        void SetVirtualMove(Vector2 moveAxis);
        void AddTouchLookDelta(Vector2 delta);
        void SetVirtualSprint(bool held);
        void TriggerVirtualCrouch();
        void TriggerVirtualInteract();
        void TriggerVirtualFlashlight();
        void TriggerVirtualInventory();
        void TriggerVirtualPause();
    }

    public interface IPlayerLockController
    {
        bool IsMovementLocked { get; }
        bool IsCameraLocked { get; }
        void SetMovementLocked(bool locked, string sourceId);
        void SetCameraLocked(bool locked, string sourceId);
        Transform PlayerTransform { get; }
    }

    public interface IInventoryService
    {
        int MaxSlots { get; }
        float MaxWeightKg { get; }
        float CurrentWeightKg { get; }
        bool HasItem(string itemId, int quantity = 1);
        int GetQuantity(string itemId);
        bool TryAddItem(string itemId, int quantity = 1);
        bool TryConsumeItem(string itemId, int quantity = 1);
    }

    public interface IStabilitySink
    {
        float CurrentStability { get; }
        float CurrentAgitation { get; }
        void ApplyStabilityDelta(float stabilityDelta, float agitationDelta, string causeId);
    }

    public interface IAudioService
    {
        void SetBusVolumeNormalized(AudioBus bus, float normalizedVolume);
        float GetBusVolumeNormalized(AudioBus bus);
        void PlayOneShot3D(AudioClip clip, Vector3 position, AudioBus bus, float volume = 1f, float pitch = 1f, float maxDistance = 24f);
        void PlayOneShotUI(AudioClip clip, float volume = 1f);
        void PlayAmbience(AudioClip clip, float fadeSeconds = 1.5f);
    }

    public interface ISaveService
    {
        bool HasSaveSlot(int slotIndex);
        bool SaveSlot(int slotIndex);
        bool LoadSlot(int slotIndex);
        void DeleteSlot(int slotIndex);
    }

    public interface ISintyaStateProvider
    {
        SintyaBehavioralState CurrentState { get; }
        float Stability { get; }
        float Suspicion { get; }
        Vector3 CurrentWorldPosition { get; }
    }

    public interface IPerceptionSensor
    {
        bool CanSeeTarget { get; }
        float LastVisualConfidence { get; }
        float LastHeardIntensity { get; }
        Vector3 LastPerceivedPosition { get; }
    }

    public interface IDamageable
    {
        void ApplyDamage(float amount, string attackerId);
    }
}
