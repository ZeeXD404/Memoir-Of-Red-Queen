using UnityEngine;
using RedQueen.Systems.Core;
using RedQueen.Systems.Events;
using RedQueen.Systems.Save;

namespace RedQueen.Gameplay.Objectives
{
    public sealed class ObjectiveService : MonoBehaviour, ISaveParticipant
    {
        private readonly ObjectiveGraph _graph = new ObjectiveGraph();
        private float _latestCoherence = 0.20f;
        private int _docsCount;
        private int _failuresCount;
        private bool _basementReached;

        public string ParticipantId => "ObjectiveService";
        public string ActiveObjectiveId => _graph.CurrentObjectiveId;
        public int CompletedCount => _graph.CompletedCount;

        private void Awake()
        {
            ServiceRegistry.Instance.Register(this);
        }

        private void Start()
        {
            if (ServiceRegistry.Instance.TryResolve<AtomicJsonSaveService>(out var save))
            {
                save.RegisterParticipant(this);
            }
            PublishCurrentObjective();
        }

        private void OnEnable()
        {
            EventBus.Global.Subscribe<ZonePowerChangedEvent>(HandlePower);
            EventBus.Global.Subscribe<DocumentDiscoveredEvent>(HandleDocument);
            EventBus.Global.Subscribe<RedQueenParametersUpdatedEvent>(HandleRedQueen);
            EventBus.Global.Subscribe<ExperimentExecutedEvent>(HandleExperiment);
            EventBus.Global.Subscribe<SintyaStateChangedEvent>(HandleSintya);
        }

        private void OnDisable()
        {
            EventBus.Global.Unsubscribe<ZonePowerChangedEvent>(HandlePower);
            EventBus.Global.Unsubscribe<DocumentDiscoveredEvent>(HandleDocument);
            EventBus.Global.Unsubscribe<RedQueenParametersUpdatedEvent>(HandleRedQueen);
            EventBus.Global.Unsubscribe<ExperimentExecutedEvent>(HandleExperiment);
            EventBus.Global.Unsubscribe<SintyaStateChangedEvent>(HandleSintya);
        }

        private void OnDestroy()
        {
            if (ServiceRegistry.Instance.TryResolve<AtomicJsonSaveService>(out var save))
            {
                save.UnregisterParticipant(this);
            }
            ServiceRegistry.Instance.Unregister<ObjectiveService>();
        }

        public void MarkBasementReached()
        {
            _basementReached = true;
            TryComplete("obj_basement_core_truth");
        }

        public void MarkPrologueThreatCompleted()
        {
            TryComplete("obj_prologue_threat");
        }

        public EndingEvaluationResult EvaluateCurrentEnding(float sintyaStability)
        {
            var input = new EndingEvaluationInput
            {
                sintyaStability = sintyaStability,
                redQueenCoherence = _latestCoherence,
                discoveredDocumentsCount = _docsCount,
                traumaFailuresCount = _failuresCount,
                basementBackupUnlocked = _basementReached
            };
            EndingEvaluationResult res = EndingEvaluator.Evaluate(in input);
            EventBus.Global.Publish(new EndingTriggeredEvent(res.endingId, res.title, res.summary));
            return res;
        }

        public void WriteToSave(GameSaveData data)
        {
            data.completedExperimentIds.RemoveAll(id => id.StartsWith("obj_"));
            foreach (string id in _graph.CompletedIds)
            {
                data.completedExperimentIds.Add(id);
            }
        }

        public void ReadFromSave(GameSaveData data)
        {
            if (data?.completedExperimentIds == null) return;
            _graph.RestoreCompleted(data.completedExperimentIds.FindAll(id => id.StartsWith("obj_")));
            PublishCurrentObjective();
        }

        private void HandlePower(ZonePowerChangedEvent evt)
        {
            if (evt.IsPowered) TryComplete("obj_restore_lab_power");
        }

        private void HandleDocument(DocumentDiscoveredEvent evt)
        {
            _docsCount++;
            TryComplete("obj_inspect_research_note");
        }

        private void HandleRedQueen(RedQueenParametersUpdatedEvent evt)
        {
            _latestCoherence = evt.ReconstructionCoherence;
            if (evt.ReconstructionCoherence >= 0.45f)
            {
                TryComplete("obj_tune_red_queen");
            }
        }

        private void HandleExperiment(ExperimentExecutedEvent evt)
        {
            if (evt.Succeeded)
            {
                TryComplete("obj_synthesize_rq4");
            }
            else
            {
                _failuresCount++;
            }
        }

        private void HandleSintya(SintyaStateChangedEvent evt)
        {
            if (evt.CurrentState == SintyaBehavioralState.Stabilized)
            {
                TryComplete("obj_stabilize_sintya");
            }
        }

        private void TryComplete(string id)
        {
            if (_graph.CompleteObjective(id))
            {
                PublishCurrentObjective();
            }
        }

        private void PublishCurrentObjective()
        {
            EventBus.Global.Publish(new ObjectiveUpdatedEvent(
                _graph.CurrentObjectiveId,
                ObjectiveGraph.GetDescription(_graph.CurrentObjectiveId),
                _graph.CompletedCount));
        }
    }
}
