using System;
using System.Collections.Generic;

namespace RedQueen.Gameplay.Objectives
{
    public enum EndingOutcome
    {
        Ending_TrueStabilization = 0,
        Ending_FragmentedAwakening = 1,
        Ending_ObsessionConsumed = 2
    }

    public struct EndingEvaluationInput
    {
        public float sintyaStability;
        public float redQueenCoherence;
        public int discoveredDocumentsCount;
        public int traumaFailuresCount;
        public bool basementBackupUnlocked;
    }

    public struct EndingEvaluationResult
    {
        public EndingOutcome outcome;
        public string endingId;
        public string title;
        public string summary;
    }

    public sealed class ObjectiveGraph
    {
        public static readonly string[] OrderedStages =
        {
            "obj_prologue_threat",
            "obj_restore_lab_power",
            "obj_inspect_research_note",
            "obj_tune_red_queen",
            "obj_synthesize_rq4",
            "obj_stabilize_sintya",
            "obj_basement_core_truth"
        };

        private readonly HashSet<string> _completed = new HashSet<string>();

        public string CurrentObjectiveId { get; private set; } = OrderedStages[0];
        public int CompletedCount => _completed.Count;

        public IReadOnlyCollection<string> CompletedIds => _completed;

        public bool IsCompleted(string objectiveId) => _completed.Contains(objectiveId);

        public bool CompleteObjective(string objectiveId)
        {
            if (string.IsNullOrEmpty(objectiveId) || _completed.Contains(objectiveId))
            {
                return false;
            }

            _completed.Add(objectiveId);
            CurrentObjectiveId = ResolveNextActiveObjective();
            return true;
        }

        public void RestoreCompleted(IEnumerable<string> completedIds)
        {
            _completed.Clear();
            if (completedIds != null)
            {
                foreach (string id in completedIds)
                {
                    if (!string.IsNullOrEmpty(id)) _completed.Add(id);
                }
            }
            CurrentObjectiveId = ResolveNextActiveObjective();
        }

        public static string GetDescription(string objectiveId)
        {
            switch (objectiveId)
            {
                case "obj_prologue_threat": return "Answer the warning call and face the crash aftermath.";
                case "obj_restore_lab_power": return "Verify MainLabGrid circuit power in the Research Hall.";
                case "obj_inspect_research_note": return "Recover Jee Miko's RQ-4 Calibration Note.";
                case "obj_tune_red_queen": return "Calibrate Red Queen neural coherence at the Server Core terminal.";
                case "obj_synthesize_rq4": return "Compound Stabilizer RQ-4 at the Experiment Bench.";
                case "obj_stabilize_sintya": return "Stabilize Sintya and prevent fatal neural breakdown.";
                case "obj_basement_core_truth": return "Descend to the Basement Backup Core to resolve Red Queen.";
                default: return "Confront the final outcome of Memoir of Red Queen.";
            }
        }

        private string ResolveNextActiveObjective()
        {
            for (int i = 0; i < OrderedStages.Length; i++)
            {
                if (!_completed.Contains(OrderedStages[i]))
                {
                    return OrderedStages[i];
                }
            }
            return "obj_complete";
        }
    }

    public static class EndingEvaluator
    {
        public static EndingEvaluationResult Evaluate(in EndingEvaluationInput input)
        {
            if (input.sintyaStability >= 0.85f &&
                input.redQueenCoherence >= 0.70f &&
                input.basementBackupUnlocked &&
                input.discoveredDocumentsCount >= 1)
            {
                return new EndingEvaluationResult
                {
                    outcome = EndingOutcome.Ending_TrueStabilization,
                    endingId = "ending_true_stabilization",
                    title = "Ending I — Silent Containment",
                    summary = "Stabilizer RQ-4 and coherent neural damping quieted the anomaly. " +
                              "Jee Miko uncovered the conspiracy behind Sintya's crash and sealed the Red Queen core."
                };
            }

            if (input.sintyaStability <= 0.35f || input.traumaFailuresCount >= 3)
            {
                return new EndingEvaluationResult
                {
                    outcome = EndingOutcome.Ending_ObsessionConsumed,
                    endingId = "ending_obsession_consumed",
                    title = "Ending III — Hollow Resonance",
                    summary = "Repeated overloads fractured containment. What awakened inside Sintya's bay " +
                              "was no longer his wife—and the laboratory doors locked from within."
                };
            }

            return new EndingEvaluationResult
            {
                outcome = EndingOutcome.Ending_FragmentedAwakening,
                endingId = "ending_fragmented_awakening",
                title = "Ending II — Fragmented Echo",
                summary = "Sintya survived in fragile remission, yet Red Queen's reconstructed memories " +
                          "continue oscillating beyond Jee Miko's understanding."
            };
        }
    }
}
