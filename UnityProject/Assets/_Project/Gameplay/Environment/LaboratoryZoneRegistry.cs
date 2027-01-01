using System.Collections.Generic;
using UnityEngine;
using RedQueen.Systems.Events;

namespace RedQueen.Gameplay.Environment
{
    public sealed class LaboratoryZoneRegistry : MonoBehaviour
    {
        [SerializeField] private Transform[] sintyaWaypoints;
        private readonly Dictionary<string, float> _zoneLuminance = new Dictionary<string, float>();

        public IReadOnlyList<Transform> SintyaWaypoints => sintyaWaypoints;

        private void OnEnable()
        {
            EventBus.Global.Subscribe<ZoneLightChangedEvent>(HandleZoneLightChanged);
        }

        private void OnDisable()
        {
            EventBus.Global.Unsubscribe<ZoneLightChangedEvent>(HandleZoneLightChanged);
        }

        public float GetZoneLuminance(string zoneId)
        {
            return _zoneLuminance.TryGetValue(zoneId, out float value) ? value : 0.65f;
        }

        public void SetWaypoints(Transform[] waypoints)
        {
            sintyaWaypoints = waypoints;
        }

        private void HandleZoneLightChanged(ZoneLightChangedEvent evt)
        {
            _zoneLuminance[evt.ZoneId] = evt.NormalizedLuminance;
        }
    }
}
