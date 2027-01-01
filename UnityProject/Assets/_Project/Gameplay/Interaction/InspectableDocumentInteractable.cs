using UnityEngine;
using RedQueen.Systems.Core;
using RedQueen.Systems.Events;

namespace RedQueen.Gameplay.Interaction
{
    public sealed class InspectableDocumentInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string documentId = "doc_jee_001";
        [SerializeField] private string documentTitle = "Project Red Queen — Initial Calibration Note";
        [TextArea(4, 12)]
        [SerializeField] private string documentBody =
            "Neural telemetry remains unstable after transfer to Containment Bay B. " +
            "Stabilization Formula RQ-4 requires exact 2:1 Neuro-Sedative to Cryo-Buffer ratio at nominal grid voltage.";

        public string InteractableId => documentId;
        public string DisplayPrompt => $"Read: {documentTitle}";

        public bool CanInteract(in InteractionContext context) => true;

        public void Interact(in InteractionContext context)
        {
            EventBus.Global.Publish(new DocumentDiscoveredEvent(documentId, documentTitle, documentBody));
        }
    }
}
