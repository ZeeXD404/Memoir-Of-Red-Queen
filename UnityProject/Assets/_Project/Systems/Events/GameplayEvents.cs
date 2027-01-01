using UnityEngine;
using RedQueen.Systems.Core;

namespace RedQueen.Systems.Events
{
    public readonly struct GameStateChangedEvent
    {
        public GameState Previous { get; }
        public GameState Current { get; }

        public GameStateChangedEvent(GameState previous, GameState current)
        {
            Previous = previous;
            Current = current;
        }
    }

    public readonly struct InteractionFocusChangedEvent
    {
        public bool HasTarget { get; }
        public string InteractableId { get; }
        public string DisplayPrompt { get; }
        public bool CanInteract { get; }

        public InteractionFocusChangedEvent(bool hasTarget, string interactableId, string displayPrompt, bool canInteract)
        {
            HasTarget = hasTarget;
            InteractableId = interactableId;
            DisplayPrompt = displayPrompt;
            CanInteract = canInteract;
        }
    }

    public readonly struct AcousticImpulseEvent
    {
        public string SourceId { get; }
        public Vector3 Origin { get; }
        public float LoudnessDb { get; }
        public float RadiusMeters { get; }
        public bool IsPlayerCaused { get; }

        public AcousticImpulseEvent(string sourceId, Vector3 origin, float loudnessDb, float radiusMeters, bool isPlayerCaused)
        {
            SourceId = sourceId;
            Origin = origin;
            LoudnessDb = loudnessDb;
            RadiusMeters = radiusMeters;
            IsPlayerCaused = isPlayerCaused;
        }
    }

    public readonly struct ZoneLightChangedEvent
    {
        public string ZoneId { get; }
        public bool IsLit { get; }
        public float NormalizedLuminance { get; }

        public ZoneLightChangedEvent(string zoneId, bool isLit, float normalizedLuminance)
        {
            ZoneId = zoneId;
            IsLit = isLit;
            NormalizedLuminance = normalizedLuminance;
        }
    }

    public readonly struct ZonePowerChangedEvent
    {
        public string CircuitId { get; }
        public bool IsPowered { get; }

        public ZonePowerChangedEvent(string circuitId, bool isPowered)
        {
            CircuitId = circuitId;
            IsPowered = isPowered;
        }
    }

    public readonly struct InventoryChangedEvent
    {
        public string ItemId { get; }
        public int NewQuantity { get; }
        public float TotalWeightKg { get; }

        public InventoryChangedEvent(string itemId, int newQuantity, float totalWeightKg)
        {
            ItemId = itemId;
            NewQuantity = newQuantity;
            TotalWeightKg = totalWeightKg;
        }
    }

    public readonly struct DocumentDiscoveredEvent
    {
        public string DocumentId { get; }
        public string Title { get; }
        public string BodyText { get; }

        public DocumentDiscoveredEvent(string documentId, string title, string bodyText)
        {
            DocumentId = documentId;
            Title = title;
            BodyText = bodyText;
        }
    }

    public readonly struct RedQueenParametersUpdatedEvent
    {
        public float NeuralSyncRate { get; }
        public float SignalNoiseFloor { get; }
        public float ThermalLoad { get; }
        public float ReconstructionCoherence { get; }

        public RedQueenParametersUpdatedEvent(float neuralSyncRate, float signalNoiseFloor, float thermalLoad, float reconstructionCoherence)
        {
            NeuralSyncRate = neuralSyncRate;
            SignalNoiseFloor = signalNoiseFloor;
            ThermalLoad = thermalLoad;
            ReconstructionCoherence = reconstructionCoherence;
        }
    }

    public readonly struct ExperimentExecutedEvent
    {
        public string RecipeId { get; }
        public bool Succeeded { get; }
        public float StabilityDelta { get; }
        public float AgitationDelta { get; }
        public string OutcomeSummary { get; }

        public ExperimentExecutedEvent(string recipeId, bool succeeded, float stabilityDelta, float agitationDelta, string outcomeSummary)
        {
            RecipeId = recipeId;
            Succeeded = succeeded;
            StabilityDelta = stabilityDelta;
            AgitationDelta = agitationDelta;
            OutcomeSummary = outcomeSummary;
        }
    }

    public readonly struct SintyaStateChangedEvent
    {
        public SintyaBehavioralState PreviousState { get; }
        public SintyaBehavioralState CurrentState { get; }
        public float Stability { get; }
        public float Suspicion { get; }

        public SintyaStateChangedEvent(SintyaBehavioralState previousState, SintyaBehavioralState currentState, float stability, float suspicion)
        {
            PreviousState = previousState;
            CurrentState = currentState;
            Stability = stability;
            Suspicion = suspicion;
        }
    }

    public readonly struct PlayerInjuredEvent
    {
        public float DamageAmount { get; }
        public float RemainingHealth { get; }
        public string AttackerId { get; }

        public PlayerInjuredEvent(float damageAmount, float remainingHealth, string attackerId)
        {
            DamageAmount = damageAmount;
            RemainingHealth = remainingHealth;
            AttackerId = attackerId;
        }
    }

    public readonly struct SaveCompletedEvent
    {
        public int SlotIndex { get; }
        public bool Succeeded { get; }
        public bool WasLoad { get; }
        public string Message { get; }

        public SaveCompletedEvent(int slotIndex, bool succeeded, bool wasLoad, string message)
        {
            SlotIndex = slotIndex;
            Succeeded = succeeded;
            WasLoad = wasLoad;
            Message = message;
        }
    }

    public readonly struct AnomalyTriggeredEvent
    {
        public string EventId { get; }
        public string Category { get; }
        public float PriorityScore { get; }

        public AnomalyTriggeredEvent(string eventId, string category, float priorityScore)
        {
            EventId = eventId;
            Category = category;
            PriorityScore = priorityScore;
        }
    }

    public readonly struct ObjectiveUpdatedEvent
    {
        public string ActiveObjectiveId { get; }
        public string Description { get; }
        public int CompletedCount { get; }

        public ObjectiveUpdatedEvent(string activeObjectiveId, string description, int completedCount)
        {
            ActiveObjectiveId = activeObjectiveId;
            Description = description;
            CompletedCount = completedCount;
        }
    }

    public readonly struct DialogueLineEvent
    {
        public string Speaker { get; }
        public string Text { get; }
        public float DurationSeconds { get; }

        public DialogueLineEvent(string speaker, string text, float durationSeconds)
        {
            Speaker = speaker;
            Text = text;
            DurationSeconds = durationSeconds;
        }
    }

    public readonly struct EndingTriggeredEvent
    {
        public string EndingId { get; }
        public string Title { get; }
        public string Summary { get; }

        public EndingTriggeredEvent(string endingId, string title, string summary)
        {
            EndingId = endingId;
            Title = title;
            Summary = summary;
        }
    }
}
