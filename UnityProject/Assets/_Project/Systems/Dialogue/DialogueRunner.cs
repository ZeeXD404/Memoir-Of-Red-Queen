using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using RedQueen.Systems.Core;
using RedQueen.Systems.Events;

namespace RedQueen.Systems.Dialogue
{
    [Serializable]
    public sealed class DialogueLine
    {
        public string speaker;
        [TextArea(2, 5)] public string text;
        public float durationSeconds = 4.0f;
        public AudioClip voiceClip;
    }

    public sealed class DialogueRunner : MonoBehaviour
    {
        private IAudioService _audio;
        private Coroutine _activeRoutine;

        private void Awake()
        {
            ServiceRegistry.Instance.Register(this);
        }

        private void Start()
        {
            ServiceRegistry.Instance.TryResolve(out _audio);
        }

        private void OnDestroy()
        {
            ServiceRegistry.Instance.Unregister<DialogueRunner>();
        }

        public void PlaySequence(IReadOnlyList<DialogueLine> lines, Action onComplete = null)
        {
            if (lines == null || lines.Count == 0)
            {
                onComplete?.Invoke();
                return;
            }

            if (_activeRoutine != null)
            {
                StopCoroutine(_activeRoutine);
            }
            _activeRoutine = StartCoroutine(PlayRoutine(lines, onComplete));
        }

        private IEnumerator PlayRoutine(IReadOnlyList<DialogueLine> lines, Action onComplete)
        {
            for (int i = 0; i < lines.Count; i++)
            {
                DialogueLine line = lines[i];
                if (line.voiceClip != null)
                {
                    _audio?.PlayOneShot3D(line.voiceClip, transform.position, AudioBus.Voice, 1.0f);
                }

                EventBus.Global.Publish(new DialogueLineEvent(line.speaker, line.text, line.durationSeconds));
                yield return new WaitForSeconds(Mathf.Max(0.8f, line.durationSeconds));
            }

            _activeRoutine = null;
            onComplete?.Invoke();
        }
    }
}
