using UnityEngine;

namespace RedQueen.Characters
{
    public sealed class JeeMikoAnimatorBridge : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int CrouchHash = Animator.StringToHash("IsCrouching");
        private static readonly int InteractHash = Animator.StringToHash("Interact");

        private void Awake()
        {
            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }
        }

        public void UpdateLocomotion(float planarSpeed, bool isCrouching)
        {
            if (animator == null || animator.runtimeAnimatorController == null) return;
            animator.SetFloat(SpeedHash, planarSpeed, 0.1f, Time.deltaTime);
            animator.SetBool(CrouchHash, isCrouching);
        }

        public void TriggerInteract()
        {
            if (animator == null || animator.runtimeAnimatorController == null) return;
            animator.SetTrigger(InteractHash);
        }
    }
}
