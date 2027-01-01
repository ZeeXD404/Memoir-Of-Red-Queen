using UnityEngine;
using RedQueen.Systems.Events;

namespace RedQueen.Gameplay.Environment
{
    public sealed class ZoneLightingController : MonoBehaviour
    {
        [SerializeField] private LabZoneId zoneId = LabZoneId.MainResearchHall;
        [SerializeField] private string powerCircuitId = "MainLabGrid";
        [SerializeField] private Light[] primaryLights;
        [SerializeField] private Light[] emergencyLights;
        [SerializeField] private Renderer[] emissiveFixtures;
        [SerializeField] private Color emergencyColor = new Color(0.85f, 0.14f, 0.12f);

        private bool _isPowerOn = true;
        private bool _isSwitchOn = true;

        public LabZoneId ZoneId => zoneId;
        public float CurrentLuminance => _isPowerOn && _isSwitchOn ? 0.85f : (_isPowerOn ? 0.12f : 0.06f);

        private void OnEnable()
        {
            EventBus.Global.Subscribe<ZonePowerChangedEvent>(HandlePowerChanged);
            EventBus.Global.Subscribe<ZoneLightChangedEvent>(HandleLightChanged);
            RefreshLights();
        }

        private void OnDisable()
        {
            EventBus.Global.Unsubscribe<ZonePowerChangedEvent>(HandlePowerChanged);
            EventBus.Global.Unsubscribe<ZoneLightChangedEvent>(HandleLightChanged);
        }

        private void HandlePowerChanged(ZonePowerChangedEvent evt)
        {
            if (evt.CircuitId == powerCircuitId)
            {
                _isPowerOn = evt.IsPowered;
                RefreshLights();
            }
        }

        private void HandleLightChanged(ZoneLightChangedEvent evt)
        {
            if (evt.ZoneId == zoneId.ToString())
            {
                _isSwitchOn = evt.IsLit;
                RefreshLights();
            }
        }

        private void RefreshLights()
        {
            bool primaryActive = _isPowerOn && _isSwitchOn;
            bool emergencyActive = !_isPowerOn;

            if (primaryLights != null)
            {
                for (int i = 0; i < primaryLights.Length; i++)
                {
                    if (primaryLights[i] != null) primaryLights[i].enabled = primaryActive;
                }
            }

            if (emergencyLights != null)
            {
                for (int i = 0; i < emergencyLights.Length; i++)
                {
                    if (emergencyLights[i] != null)
                    {
                        emergencyLights[i].enabled = emergencyActive;
                        emergencyLights[i].color = emergencyColor;
                    }
                }
            }
        }
    }
}
