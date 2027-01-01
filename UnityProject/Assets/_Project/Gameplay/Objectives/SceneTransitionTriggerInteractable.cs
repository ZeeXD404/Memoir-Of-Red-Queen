using UnityEngine;
using RedQueen.Systems.Core;

namespace RedQueen.Gameplay.Objectives
{
    public sealed class SceneTransitionTriggerInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string triggerId = "transition_basement";
        [SerializeField] private SceneRoute targetRoute = SceneRoute.Basement;
        [SerializeField] private string requiredKeyItemId = string.Empty;
        [SerializeField] private bool saveBeforeTransition = true;
        [SerializeField] private bool evaluateEndingOnUse;

        public string InteractableId => triggerId;

        public string DisplayPrompt
        {
            get
            {
                if (!string.IsNullOrEmpty(requiredKeyItemId))
                {
                    return $"Enter {targetRoute} (Requires {requiredKeyItemId})";
                }
                return evaluateEndingOnUse ? "Seal Red Queen Core & Conclude" : $"Proceed to {targetRoute}";
            }
        }

        public bool CanInteract(in InteractionContext context)
        {
            if (string.IsNullOrEmpty(requiredKeyItemId)) return true;
            return ServiceRegistry.Instance.TryResolve<IInventoryService>(out var inv) && inv.HasItem(requiredKeyItemId);
        }

        public void Interact(in InteractionContext context)
        {
            if (!CanInteract(in context)) return;

            if (targetRoute == SceneRoute.Basement && ServiceRegistry.Instance.TryResolve<ObjectiveService>(out var obj))
            {
                obj.MarkBasementReached();
            }

            if (evaluateEndingOnUse && ServiceRegistry.Instance.TryResolve<ObjectiveService>(out var objEval))
            {
                float stab = ServiceRegistry.Instance.TryResolve<ISintyaStateProvider>(out var sintya) ? sintya.Stability : 0.72f;
                objEval.EvaluateCurrentEnding(stab);
            }

            if (saveBeforeTransition && ServiceRegistry.Instance.TryResolve<ISaveService>(out var save))
            {
                save.SaveSlot(0);
            }

            if (ServiceRegistry.Instance.TryResolve<ISceneLoader>(out var loader))
            {
                loader.LoadRoute(targetRoute);
            }
        }
    }
}
