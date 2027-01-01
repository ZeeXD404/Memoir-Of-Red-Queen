using System.IO;
using NUnit.Framework;
using RedQueen.Gameplay.Player;
using RedQueen.Systems.Core;
using RedQueen.Systems.GameManager;
using RedQueen.Systems.Save;

namespace RedQueen.Tests.EditMode
{
    public sealed class CoreAndSaveTests
    {
        [Test]
        public void GameStateMachine_ValidAndInvalidTransitions_EnforceRules()
        {
            var sm = new GameStateMachine();
            Assert.AreEqual(GameState.Initializing, sm.CurrentState);
            Assert.IsFalse(sm.TryTransitionTo(GameState.Paused));
            Assert.IsTrue(sm.TryTransitionTo(GameState.MainMenu));
            Assert.IsTrue(sm.TryTransitionTo(GameState.Playing));
            Assert.IsTrue(sm.TryTransitionTo(GameState.Paused));
            Assert.IsTrue(sm.TryTransitionTo(GameState.Playing));
            Assert.IsTrue(sm.TryTransitionTo(GameState.GameOver));
        }

        [Test]
        public void SaveIntegrity_DetectsTamperedPayload()
        {
            string payload = "{\"saveVersion\":1}";
            var envelope = new SaveEnvelope
            {
                schemaVersion = 1,
                sha256 = SaveIntegrity.ComputeSha256Hex(payload),
                payloadJson = payload
            };

            Assert.IsTrue(SaveIntegrity.ValidateEnvelope(envelope, out _));

            envelope.payloadJson = "{\"saveVersion\":999}";
            Assert.IsFalse(SaveIntegrity.ValidateEnvelope(envelope, out string err));
            Assert.IsNotEmpty(err);
        }

        [Test]
        public void AtomicJsonSaveService_RoundTripsAndRecoversBackup()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), $"rq_save_test_{System.Guid.NewGuid():N}");
            try
            {
                var service = new AtomicJsonSaveService(tempDir);
                var data = new GameSaveData { playerHealth = 87.5f, activeRoute = SceneRoute.Laboratory };
                data.sintya.stability = 0.64f;

                Assert.IsTrue(service.WriteSaveData(0, data));
                data.playerHealth = 52.0f;
                Assert.IsTrue(service.WriteSaveData(0, data));

                // Corrupt primary file; service must recover prior valid .bak (87.5f)
                File.WriteAllText(Path.Combine(tempDir, "slot_0.json"), "{CORRUPT_JSON");
                Assert.IsTrue(service.TryLoadRawData(0, out GameSaveData recovered, out _));
                Assert.AreEqual(87.5f, recovered.playerHealth, 0.01f);
            }
            finally
            {
                if (Directory.Exists(tempDir))
                {
                    Directory.Delete(tempDir, recursive: true);
                }
            }
        }

        [Test]
        public void PlayerLocomotionMath_ExhaustionAndNoise_FollowPhysicsBounds()
        {
            LocomotionConfig cfg = LocomotionConfig.Default;
            bool exhausted = false;
            float stamina = 1.0f;

            PlayerStance s1 = PlayerLocomotionMath.ResolveStance(false, true, true, stamina, ref exhausted, in cfg);
            Assert.AreEqual(PlayerStance.Sprinting, s1);

            stamina = PlayerLocomotionMath.UpdateStamina(stamina, s1, true, 0.2f, in cfg);
            Assert.AreEqual(0f, stamina, 0.001f);

            PlayerStance s2 = PlayerLocomotionMath.ResolveStance(false, true, true, stamina, ref exhausted, in cfg);
            Assert.AreEqual(PlayerStance.Standing, s2);
            Assert.IsTrue(exhausted);

            float crouchDb = PlayerLocomotionMath.ComputeNoiseLoudnessDb(PlayerStance.Crouching, 1.5f);
            float sprintDb = PlayerLocomotionMath.ComputeNoiseLoudnessDb(PlayerStance.Sprinting, 5.4f);
            Assert.Greater(sprintDb, crouchDb);
        }
    }
}
