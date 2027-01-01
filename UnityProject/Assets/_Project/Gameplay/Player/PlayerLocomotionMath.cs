using System;
using RedQueen.Systems.Core;

namespace RedQueen.Gameplay.Player
{
    [Serializable]
    public struct LocomotionConfig
    {
        public float walkSpeed;
        public float sprintSpeed;
        public float crouchSpeed;
        public float acceleration;
        public float deceleration;
        public float maxStamina;
        public float staminaDrainPerSecond;
        public float staminaRecoveryPerSecond;
        public float sprintResumeThreshold;

        public static LocomotionConfig Default => new LocomotionConfig
        {
            walkSpeed = 3.2f,
            sprintSpeed = 5.4f,
            crouchSpeed = 1.75f,
            acceleration = 14f,
            deceleration = 18f,
            maxStamina = 100f,
            staminaDrainPerSecond = 22f,
            staminaRecoveryPerSecond = 14f,
            sprintResumeThreshold = 20f
        };
    }

    public static class PlayerLocomotionMath
    {
        public static PlayerStance ResolveStance(bool crouchActive, bool wantsSprint, bool hasMoveInput, float stamina, ref bool isExhausted, in LocomotionConfig cfg)
        {
            if (crouchActive)
            {
                return PlayerStance.Crouching;
            }

            if (stamina <= 0.01f)
            {
                isExhausted = true;
            }
            else if (isExhausted && stamina >= cfg.sprintResumeThreshold)
            {
                isExhausted = false;
            }

            if (wantsSprint && hasMoveInput && !isExhausted && stamina > 0.01f)
            {
                return PlayerStance.Sprinting;
            }

            return PlayerStance.Standing;
        }

        public static float UpdateStamina(float currentStamina, PlayerStance stance, bool isMoving, float deltaTime, in LocomotionConfig cfg)
        {
            if (stance == PlayerStance.Sprinting && isMoving)
            {
                return Math.Max(0f, currentStamina - cfg.staminaDrainPerSecond * deltaTime);
            }

            float recoveryMultiplier = stance == PlayerStance.Crouching ? 1.15f : 1f;
            return Math.Min(cfg.maxStamina, currentStamina + cfg.staminaRecoveryPerSecond * recoveryMultiplier * deltaTime);
        }

        public static float GetTargetSpeed(PlayerStance stance, in LocomotionConfig cfg)
        {
            switch (stance)
            {
                case PlayerStance.Crouching: return cfg.crouchSpeed;
                case PlayerStance.Sprinting: return cfg.sprintSpeed;
                default: return cfg.walkSpeed;
            }
        }

        public static float ComputeNoiseLoudnessDb(PlayerStance stance, float speedMetersPerSec)
        {
            if (speedMetersPerSec < 0.15f)
            {
                return 0f;
            }

            switch (stance)
            {
                case PlayerStance.Crouching: return 28f;
                case PlayerStance.Sprinting: return 74f;
                default: return 50f;
            }
        }

        public static float ComputeNoiseRadiusMeters(float loudnessDb)
        {
            if (loudnessDb <= 10f)
            {
                return 0f;
            }

            return Math.Max(2f, (loudnessDb - 15f) * 0.35f);
        }
    }
}
