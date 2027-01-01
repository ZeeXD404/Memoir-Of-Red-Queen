using UnityEngine;
using RedQueen.Systems.Core;

namespace RedQueen.Characters
{
    public sealed class SintyaAnimatorBridge : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [SerializeField] private Transform headBone;
        [SerializeField] private Transform spineBone;
        [SerializeField] private float maxTwitchAngleDeg = 11f;

        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int StateIndexHash = Animator.StringToHash("StateIndex");
        private static readonly int AggressionHash = Animator.StringToHash("Aggression");
        private static readonly int AwakenTriggerHash = Animator.StringToHash("Awaken");
        private static readonly int AttackTriggerHash = Animator.StringToHash("Attack");

        private float _twitchTimer;
        private float _currentTwitchStrength;

        private void Awake()
        {
            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }
        }

        public void SyncState(SintyaBehavioralState state, float planarSpeed, float agitation, float deltaTime)
        {
            if (animator != null && animator.runtimeAnimatorController != null)
            {
                animator.SetFloat(SpeedHash, planarSpeed, 0.1f, deltaTime);
                animator.SetInteger(StateIndexHash, (int)state);
                animator.SetFloat(AggressionHash, agitation);
            }

            ApplyProceduralAnomalyMotion(state, agitation, deltaTime);
        }

        public void TriggerAwaken()
        {
            if (animator != null && animator.runtimeAnimatorController != null)
            {
                animator.SetTrigger(AwakenTriggerHash);
            }
        }

        public void TriggerAttack()
        {
            if (animator != null && animator.runtimeAnimatorController != null)
            {
                animator.SetTrigger(AttackTriggerHash);
            }
        }

        private void ApplyProceduralAnomalyMotion(SintyaBehavioralState state, float agitation, float dt)
        {
            if (headBone == null) return;

            bool shouldTwitch = state == SintyaBehavioralState.Resting ||
                                state == SintyaBehavioralState.Awakening ||
                                state == SintyaBehavioralState.Aggressive;

            float targetStrength = shouldTwitch ? Mathf.Clamp01(0.25f + agitation * 0.75f) : 0f;
            _currentTwitchStrength = Mathf.MoveTowards(_currentTwitchStrength, targetStrength, dt * 2f);
            if (_currentTwitchStrength <= 0.01f) return;

            _twitchTimer += dt * (4.5f + agitation * 7f);
            float tiltZ = Mathf.Sin(_twitchTimer) * Mathf.Cos(_twitchTimer * 0.37f) * maxTwitchAngleDeg * _currentTwitchStrength;
            float twistY = Mathf.Sin(_twitchTimer * 0.61f) * (maxTwitchAngleDeg * 0.6f) * _currentTwitchStrength;

            headBone.localRotation *= Quaternion.Euler(0f, twistY * dt * 8f, tiltZ * dt * 8f);
        }
    }
}
