using System;
using UnityEngine;
using RedQueen.Systems.Core;
using RedQueen.Systems.Events;

namespace RedQueen.Gameplay.Research
{
    public sealed class WorkstationTerminalInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string terminalId = "terminal_red_queen_core";
        [SerializeField] private string requiredCircuitId = "MainLabGrid";
        [SerializeField] private bool isPowered = true;

        public static event Action<WorkstationTerminalInteractable> OnTerminalOpened;

        public string InteractableId => terminalId;
        public string DisplayPrompt => isPowered ? "Access Red Queen Research Terminal" : "Terminal Offline (No Power)";
        public bool IsPowered => isPowered;

        private void OnEnable()
        {
            EventBus.Global.Subscribe<ZonePowerChangedEvent>(HandlePowerChanged);
        }

        private void OnDisable()
        {
            EventBus.Global.Unsubscribe<ZonePowerChangedEvent>(HandlePowerChanged);
        }

        public bool CanInteract(in InteractionContext context) => isPowered;

        public void Interact(in InteractionContext context)
        {
            if (!isPowered) return;
            OnTerminalOpened?.Invoke(this);
        }

        private void HandlePowerChanged(ZonePowerChangedEvent evt)
        {
            if (evt.CircuitId == requiredCircuitId)
            {
                isPowered = evt.IsPowered;
            }
        }
    }
}
