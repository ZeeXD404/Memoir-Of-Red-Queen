using System.Collections.Generic;
using NUnit.Framework;
using RedQueen.AI.HorrorDirector;
using RedQueen.Gameplay.Objectives;

namespace RedQueen.Tests.EditMode
{
    public sealed class DirectorAndStoryTests
    {
        [Test]
        public void HorrorDirectorEngine_RespectsCooldownsHourlyCapsAndAntiRepetition()
        {
            var engine = new HorrorDirectorEngine();
            var rules = new List<AnomalyRuleSpec>
            {
                new AnomalyRuleSpec { eventId = "flicker", category = AnomalyCategory.LightFlicker, basePriority = 2.0f, cooldownSeconds = 30f, maxHourlyOccurrences = 2 },
                new AnomalyRuleSpec { eventId = "thud", category = AnomalyCategory.DistantAcoustic, basePriority = 1.0f, cooldownSeconds = 20f, maxHourlyOccurrences = 5 }
            };

            var ctx = new HorrorContextSnapshot
            {
                elapsedTimeSeconds = 100f,
                sintyaStability = 0.50f,
                sintyaAgitation = 0.60f,
                distanceToSintya = 10f,
                zoneLuminance = 0.30f,
                isPowerStable = true,
                storyStage = 2
            };

            Assert.AreEqual("flicker", engine.SelectBestAnomaly(rules, in ctx, out _));

            // Global cooldown blocks immediate follow-up
            ctx.elapsedTimeSeconds = 105f;
            Assert.IsNull(engine.SelectBestAnomaly(rules, in ctx, out _));

            // After global cooldown, anti-repetition selects "thud" instead of repeating "flicker"
            ctx.elapsedTimeSeconds = 135f;
            Assert.AreEqual("thud", engine.SelectBestAnomaly(rules, in ctx, out _));
        }

        [Test]
        public void ObjectiveGraph_And_EndingEvaluator_ProduceAllThreeBranches()
        {
            var graph = new ObjectiveGraph();
            Assert.AreEqual("obj_prologue_threat", graph.CurrentObjectiveId);
            Assert.IsTrue(graph.CompleteObjective("obj_prologue_threat"));
            Assert.AreEqual("obj_restore_lab_power", graph.CurrentObjectiveId);

            EndingEvaluationResult trueEnd = EndingEvaluator.Evaluate(new EndingEvaluationInput
            {
                sintyaStability = 0.92f,
                redQueenCoherence = 0.85f,
                discoveredDocumentsCount = 2,
                traumaFailuresCount = 0,
                basementBackupUnlocked = true
            });
            Assert.AreEqual(EndingOutcome.Ending_TrueStabilization, trueEnd.outcome);

            EndingEvaluationResult badEnd = EndingEvaluator.Evaluate(new EndingEvaluationInput
            {
                sintyaStability = 0.25f,
                redQueenCoherence = 0.40f,
                traumaFailuresCount = 3
            });
            Assert.AreEqual(EndingOutcome.Ending_ObsessionConsumed, badEnd.outcome);

            EndingEvaluationResult midEnd = EndingEvaluator.Evaluate(new EndingEvaluationInput
            {
                sintyaStability = 0.62f,
                redQueenCoherence = 0.55f,
                traumaFailuresCount = 1,
                basementBackupUnlocked = false
            });
            Assert.AreEqual(EndingOutcome.Ending_FragmentedAwakening, midEnd.outcome);
        }
    }
}
