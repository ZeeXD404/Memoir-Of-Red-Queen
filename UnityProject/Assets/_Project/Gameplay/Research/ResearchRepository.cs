using System.Collections.Generic;
using RedQueen.Systems.Events;
using RedQueen.Systems.Save;

namespace RedQueen.Gameplay.Research
{
    public sealed class ResearchRepository : ISaveParticipant
    {
        private readonly Dictionary<string, (string Title, string Body)> _discoveredDocuments =
            new Dictionary<string, (string Title, string Body)>();

        public string ParticipantId => "ResearchRepository";
        public IReadOnlyDictionary<string, (string Title, string Body)> DiscoveredDocuments => _discoveredDocuments;

        public void AttachToEventBus()
        {
            EventBus.Global.Subscribe<DocumentDiscoveredEvent>(HandleDocumentDiscovered);
        }

        public void DetachFromEventBus()
        {
            EventBus.Global.Unsubscribe<DocumentDiscoveredEvent>(HandleDocumentDiscovered);
        }

        public bool HasDiscovered(string documentId) => _discoveredDocuments.ContainsKey(documentId);

        public void RecordDocument(string documentId, string title, string body)
        {
            if (string.IsNullOrEmpty(documentId)) return;
            _discoveredDocuments[documentId] = (title ?? documentId, body ?? string.Empty);
        }

        public void WriteToSave(GameSaveData data)
        {
            data.discoveredDocumentIds.Clear();
            foreach (string id in _discoveredDocuments.Keys)
            {
                data.discoveredDocumentIds.Add(id);
            }
        }

        public void ReadFromSave(GameSaveData data)
        {
            _discoveredDocuments.Clear();
            if (data?.discoveredDocumentIds == null) return;
            for (int i = 0; i < data.discoveredDocumentIds.Count; i++)
            {
                string id = data.discoveredDocumentIds[i];
                if (!string.IsNullOrEmpty(id))
                {
                    _discoveredDocuments[id] = (id, "Recovered from archive.");
                }
            }
        }

        private void HandleDocumentDiscovered(DocumentDiscoveredEvent evt)
        {
            RecordDocument(evt.DocumentId, evt.Title, evt.BodyText);
        }
    }
}
