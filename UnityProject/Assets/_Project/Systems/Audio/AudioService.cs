using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using RedQueen.Systems.Core;

namespace RedQueen.Systems.Audio
{
    public sealed class AudioService : MonoBehaviour, IAudioService
    {
        [Header("Mixer Routing")]
        [SerializeField] private AudioMixer masterMixer;
        [SerializeField] private AudioMixerGroup ambienceGroup;
        [SerializeField] private AudioMixerGroup musicGroup;
        [SerializeField] private AudioMixerGroup worldSfxGroup;
        [SerializeField] private AudioMixerGroup playerSfxGroup;
        [SerializeField] private AudioMixerGroup sintyaSfxGroup;
        [SerializeField] private AudioMixerGroup voiceGroup;
        [SerializeField] private AudioMixerGroup uiGroup;

        [Header("Pooling")]
        [SerializeField] private int spatialPoolSize = 16;

        private readonly Dictionary<AudioBus, float> _busVolumes = new Dictionary<AudioBus, float>();
        private readonly Queue<AudioSource> _spatialPool = new Queue<AudioSource>();
        private AudioSource _ambiencePrimary;
        private AudioSource _ambienceSecondary;
        private AudioSource _uiSource;
        private bool _usingPrimaryAmbience = true;

        private void Awake()
        {
            ServiceRegistry.Instance.Register<IAudioService>(this);

            foreach (AudioBus bus in Enum.GetValues(typeof(AudioBus)))
            {
                _busVolumes[bus] = PlayerPrefs.GetFloat($"Audio_{bus}", 0.85f);
            }

            _ambiencePrimary = CreateChildSource("Ambience_A", ambienceGroup, spatialBlend: 0f, loop: true);
            _ambienceSecondary = CreateChildSource("Ambience_B", ambienceGroup, spatialBlend: 0f, loop: true);
            _uiSource = CreateChildSource("UI_OneShot", uiGroup, spatialBlend: 0f, loop: false);

            for (int i = 0; i < spatialPoolSize; i++)
            {
                AudioSource src = CreateChildSource($"SpatialPool_{i}", worldSfxGroup, spatialBlend: 1f, loop: false);
                src.rolloffMode = AudioRolloffMode.Logarithmic;
                src.minDistance = 1.2f;
                _spatialPool.Enqueue(src);
            }

            ApplyAllBusVolumes();
        }

        private void OnDestroy()
        {
            ServiceRegistry.Instance.Unregister<IAudioService>();
        }

        public void SetBusVolumeNormalized(AudioBus bus, float normalizedVolume)
        {
            float clamped = Mathf.Clamp01(normalizedVolume);
            _busVolumes[bus] = clamped;
            PlayerPrefs.SetFloat($"Audio_{bus}", clamped);
            ApplyMixerParameter(bus, clamped);
        }

        public float GetBusVolumeNormalized(AudioBus bus)
        {
            return _busVolumes.TryGetValue(bus, out float val) ? val : 0.85f;
        }

        public void PlayOneShot3D(AudioClip clip, Vector3 position, AudioBus bus, float volume = 1f, float pitch = 1f, float maxDistance = 24f)
        {
            if (clip == null || _spatialPool.Count == 0)
            {
                return;
            }

            AudioSource source = _spatialPool.Dequeue();
            source.transform.position = position;
            source.outputAudioMixerGroup = ResolveGroup(bus);
            source.pitch = Mathf.Clamp(pitch, 0.5f, 2f);
            source.maxDistance = Mathf.Max(2f, maxDistance);
            source.volume = Mathf.Clamp01(volume) * GetBusVolumeNormalized(bus);
            source.clip = clip;
            source.Play();
            _spatialPool.Enqueue(source);
        }

        public void PlayOneShotUI(AudioClip clip, float volume = 1f)
        {
            if (clip == null || _uiSource == null)
            {
                return;
            }

            _uiSource.PlayOneShot(clip, Mathf.Clamp01(volume) * GetBusVolumeNormalized(AudioBus.UI));
        }

        public void PlayAmbience(AudioClip clip, float fadeSeconds = 1.5f)
        {
            if (clip == null)
            {
                return;
            }

            AudioSource incoming = _usingPrimaryAmbience ? _ambienceSecondary : _ambiencePrimary;
            AudioSource outgoing = _usingPrimaryAmbience ? _ambiencePrimary : _ambienceSecondary;
            _usingPrimaryAmbience = !_usingPrimaryAmbience;

            incoming.clip = clip;
            incoming.volume = GetBusVolumeNormalized(AudioBus.Ambience);
            incoming.Play();
            if (outgoing != null && outgoing.isPlaying)
            {
                outgoing.Stop();
            }
        }

        private AudioSource CreateChildSource(string objectName, AudioMixerGroup group, float spatialBlend, bool loop)
        {
            var go = new GameObject(objectName);
            go.transform.SetParent(transform, false);
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.outputAudioMixerGroup = group;
            source.spatialBlend = spatialBlend;
            source.loop = loop;
            return source;
        }

        private AudioMixerGroup ResolveGroup(AudioBus bus)
        {
            switch (bus)
            {
                case AudioBus.Ambience: return ambienceGroup;
                case AudioBus.Music: return musicGroup;
                case AudioBus.SFX_Player: return playerSfxGroup;
                case AudioBus.SFX_Sintya: return sintyaSfxGroup;
                case AudioBus.Voice: return voiceGroup;
                case AudioBus.UI: return uiGroup;
                default: return worldSfxGroup;
            }
        }

        private void ApplyAllBusVolumes()
        {
            foreach (KeyValuePair<AudioBus, float> kvp in _busVolumes)
            {
                ApplyMixerParameter(kvp.Key, kvp.Value);
            }
        }

        private void ApplyMixerParameter(AudioBus bus, float normalized)
        {
            if (masterMixer == null)
            {
                return;
            }

            float db = normalized <= 0.0001f ? -80f : Mathf.Log10(normalized) * 20f;
            masterMixer.SetFloat($"{bus}Volume", db);
        }
    }
}
