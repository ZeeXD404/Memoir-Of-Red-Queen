using UnityEngine;

namespace RedQueen.Gameplay.Environment
{
    public enum LabZoneId
    {
        EntryAirlock = 0,
        MainResearchHall = 1,
        ExperimentBay = 2,
        MaterialStorage = 3,
        MedicalContainmentBay = 4,
        ObservationRoom = 5,
        ServerRedQueenCore = 6,
        ControlRoom = 7,
        SintyasSuite = 8,
        Basement = 9
    }

    [CreateAssetMenu(fileName = "LabZoneDefinition", menuName = "RedQueen/Environment/Lab Zone Definition")]
    public sealed class LabZoneDefinition : ScriptableObject
    {
        public LabZoneId zoneId;
        public string displayName;
        public string powerCircuitId = "MainLabGrid";
        [Range(0f, 1f)] public float baselineLuminance = 0.75f;
        public bool isRestrictedArea;
        public Color normalLightColor = new Color(0.84f, 0.90f, 0.96f);
        public Color emergencyLightColor = new Color(0.85f, 0.14f, 0.12f);
    }
}
