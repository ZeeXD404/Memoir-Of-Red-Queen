using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using RedQueen.Systems.Core;

namespace RedQueen.UI
{
    public sealed class SettingsController : MonoBehaviour
    {
        [Header("Audio Sliders")]
        [SerializeField] private Slider masterVolumeSlider;
        [SerializeField] private Slider ambienceVolumeSlider;
        [SerializeField] private Slider sfxVolumeSlider;

        [Header("Controls & Graphics")]
        [SerializeField] private Slider sensitivitySlider;
        [SerializeField] private Dropdown qualityDropdown;
        [SerializeField] private Toggle fullscreenToggle;
        [SerializeField] private Dropdown resolutionDropdown;

        private IAudioService _audio;
        private IInputStateSource _input;
        private Resolution[] _availableResolutions;

        private void Start()
        {
            ServiceRegistry.Instance.TryResolve(out _audio);
            ServiceRegistry.Instance.TryResolve(out _input);

            BindAudioSlider(masterVolumeSlider, AudioBus.Master);
            BindAudioSlider(ambienceVolumeSlider, AudioBus.Ambience);
            BindAudioSlider(sfxVolumeSlider, AudioBus.SFX_World);

            if (sensitivitySlider != null)
            {
                float savedSens = PlayerPrefs.GetFloat("LookSensitivity", 1.0f);
                sensitivitySlider.minValue = 0.25f;
                sensitivitySlider.maxValue = 2.5f;
                sensitivitySlider.value = savedSens;
                sensitivitySlider.onValueChanged.AddListener(ApplySensitivity);
                ApplySensitivity(savedSens);
            }

            if (qualityDropdown != null)
            {
                qualityDropdown.ClearOptions();
                qualityDropdown.AddOptions(new List<string>(QualitySettings.names));
                qualityDropdown.value = QualitySettings.GetQualityLevel();
                qualityDropdown.onValueChanged.AddListener(idx => QualitySettings.SetQualityLevel(idx, true));
            }

            if (fullscreenToggle != null)
            {
                fullscreenToggle.gameObject.SetActive(!Application.isMobilePlatform);
                fullscreenToggle.isOn = Screen.fullScreen;
                fullscreenToggle.onValueChanged.AddListener(v => Screen.fullScreen = v);
            }

            if (resolutionDropdown != null)
            {
                resolutionDropdown.gameObject.SetActive(!Application.isMobilePlatform);
                _availableResolutions = Screen.resolutions;
                var labels = new List<string>(_availableResolutions.Length);
                int currentIdx = 0;
                for (int i = 0; i < _availableResolutions.Length; i++)
                {
                    Resolution r = _availableResolutions[i];
                    labels.Add($"{r.width} x {r.height}");
                    if (r.width == Screen.currentResolution.width && r.height == Screen.currentResolution.height)
                    {
                        currentIdx = i;
                    }
                }
                resolutionDropdown.ClearOptions();
                resolutionDropdown.AddOptions(labels);
                resolutionDropdown.value = currentIdx;
                resolutionDropdown.onValueChanged.AddListener(ApplyResolutionIndex);
            }
        }

        private void BindAudioSlider(Slider slider, AudioBus bus)
        {
            if (slider == null || _audio == null) return;
            slider.value = _audio.GetBusVolumeNormalized(bus);
            slider.onValueChanged.AddListener(val => _audio.SetBusVolumeNormalized(bus, val));
        }

        private void ApplySensitivity(float multiplier)
        {
            PlayerPrefs.SetFloat("LookSensitivity", multiplier);
            _input?.SetSensitivity(0.12f * multiplier, 0.25f * multiplier);
        }

        private void ApplyResolutionIndex(int idx)
        {
            if (_availableResolutions == null || idx < 0 || idx >= _availableResolutions.Length) return;
            Resolution r = _availableResolutions[idx];
            Screen.SetResolution(r.width, r.height, Screen.fullScreen);
        }
    }
}
