using UnityEngine;
using RedQueen.Systems.Core;
using RedQueen.Systems.Events;

namespace RedQueen.Gameplay.Interaction
{
    public sealed class LightSwitchInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string switchId = "switch_hall_01";
        [SerializeField] private string zoneId = "MainResearchHall";
        [SerializeField] private string requiredCircuitId = "MainLabGrid";
        [SerializeField] private Light[] controlledLights;
        [SerializeField] private bool isOn = true;
        [SerializeField] private bool circuitPowered = true;

        public string InteractableId => switchId;
        public string DisplayPrompt => !circuitPowered ? "No Circuit Power" : (isOn ? "Turn Off Lights" : "Turn On Lights");
        public bool IsLit => isOn && circuitPowered;

        private void OnEnable()
        {
            EventBus.Global.Subscribe<ZonePowerChangedEvent>(HandlePowerChanged);
            ApplyLighting();
        }

        private void OnDisable()
        {
            EventBus.Global.Unsubscribe<ZonePowerChangedEvent>(HandlePowerChanged);
        }

        public bool CanInteract(in InteractionContext context) => circuitPowered;

        public void Interact(in InteractionContext context)
        {
            if (!circuitPowered) return;
            isOn = !isOn;
            ApplyLighting();
            EventBus.Global.Publish(new AcousticImpulseEvent(switchId, transform.position, 32f, 5f, isPlayerCaused: true));
        }

        public void SetFlickerDisabled(bool disabled)
        {
            if (controlledLights == null) return;
            for (int i = 0; i < controlledLights.Length; i++)
            {
                if (controlledLights[i] != null)
                {
                    controlledLights[i].enabled = !disabled && IsLit;
                }
            }
        }

        private void HandlePowerChanged(ZonePowerChangedEvent evt)
        {
            if (evt.CircuitId == requiredCircuitId)
            {
                circuitPowered = evt.IsPowered;
                ApplyLighting();
            }
        }

        private void ApplyLighting()
        {
            bool active = IsLit;
            if (controlledLights != null)
            {
                for (int i = 0; i < controlledLights.Length; i++)
                {
                    if (controlledLights[i] != null)
                    {
                        controlledLights[i].enabled = active;
                    }
                }
            }

            EventBus.Global.Publish(new ZoneLightChangedEvent(zoneId, active, active ? 1f : 0.08f));
        }
    }
}
