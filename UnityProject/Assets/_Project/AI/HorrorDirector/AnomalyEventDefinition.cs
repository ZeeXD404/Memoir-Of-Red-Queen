using System;
using RedQueen.Systems.Core;

namespace RedQueen.AI.HorrorDirector
{
    public enum AnomalyCategory
    {
        DistantAcoustic = 0,
        LightFlicker = 1,
        CctvStaticGlitch = 2,
        PropDisplacement = 3,
        DoorMotion = 4,
        ShadowSilhouette = 5,
        SintyaLaughterEcho = 6
    }

    [Serializable]
    public sealed class AnomalyRuleSpec
    {
        public string eventId;
        public AnomalyCategory category;
        public float basePriority = 1.0f;
        public float cooldownSeconds = 45f;
        public int maxHourlyOccurrences = 6;
        public float minDistanceMeters = 4f;
        public float maxDistanceMeters = 28f;
        public float maxSintyaStabilityAllowed = 0.90f;
        public bool requiresUnlitOrLowPower;
        public int minStoryStage;
    }
}
