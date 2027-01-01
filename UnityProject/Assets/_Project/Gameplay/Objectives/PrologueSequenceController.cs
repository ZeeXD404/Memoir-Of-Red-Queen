using System.Collections.Generic;
using UnityEngine;
using RedQueen.Systems.Core;
using RedQueen.Systems.Dialogue;

namespace RedQueen.Gameplay.Objectives
{
    public sealed class PrologueSequenceController : MonoBehaviour
    {
        [SerializeField] private bool autoStartOnAwake = true;
        private ISceneLoader _sceneLoader;
        private DialogueRunner _dialogueRunner;
        private ObjectiveService _objectives;

        private void Start()
        {
            ServiceRegistry.Instance.TryResolve(out _sceneLoader);
            ServiceRegistry.Instance.TryResolve(out _dialogueRunner);
            ServiceRegistry.Instance.TryResolve(out _objectives);

            if (autoStartOnAwake)
            {
                BeginPrologue();
            }
        }

        public void BeginPrologue()
        {
            var lines = new List<DialogueLine>
            {
                new DialogueLine { speaker = "Mysterious Caller", text = "Professor Jee Miko. Stop the Red Queen architecture before Friday.", durationSeconds = 4.5f },
                new DialogueLine { speaker = "Jee Miko", text = "I built Red Queen from scratch. Nobody dictates my research.", durationSeconds = 4.0f },
                new DialogueLine { speaker = "Mysterious Caller", text = "Then watch carefully who pays the price on the Ashford road tonight.", durationSeconds = 4.5f },
                new DialogueLine { speaker = "Jee Miko (Log)", text = "Sintya... the truck impact took her before I reached the junction. I cannot let this be the end.", durationSeconds = 5.0f }
            };

            if (_dialogueRunner != null)
            {
                _dialogueRunner.PlaySequence(lines, CompletePrologue);
            }
            else
            {
                CompletePrologue();
            }
        }

        private void CompletePrologue()
        {
            _objectives?.MarkPrologueThreatCompleted();
            _sceneLoader?.LoadRoute(SceneRoute.Laboratory);
        }
    }
}
