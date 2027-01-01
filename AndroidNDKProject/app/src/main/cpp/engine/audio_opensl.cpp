#include "audio_opensl.hpp"
#include <algorithm>
#include <cmath>
#include <vector>

#ifdef __ANDROID__
#include <SLES/OpenSLES.h>
#include <SLES/OpenSLES_Android.h>
#include <android/log.h>
#endif

namespace rq {

struct AudioEngineOpenSL::Impl {
    std::vector<WavData> clips{static_cast<size_t>(SoundId::Count)};
    float masterVolume = 0.85f;
    float ambienceVolume = 0.35f;

#ifdef __ANDROID__
    SLObjectItf engineObj = nullptr;
    SLEngineItf engineItf = nullptr;
    SLObjectItf outputMixObj = nullptr;

    struct Voice {
        SLObjectItf playerObj = nullptr;
        SLPlayItf playItf = nullptr;
        SLAndroidSimpleBufferQueueItf bufQ = nullptr;
        SLVolumeItf volItf = nullptr;
        SoundId clipId = SoundId::AmbienceHvac;
        bool looping = false;
    };

    Voice ambienceVoice;
    static constexpr int kSfxVoices = 4;
    Voice sfxVoices[kSfxVoices];
    int nextSfxVoice = 0;

    static SLmillibel linear_to_mb(float gain) {
        gain = std::clamp(gain, 0.001f, 1.0f);
        return static_cast<SLmillibel>(2000.0f * std::log10(gain));
    }

    static void SLAPIENTRY ambience_cb(SLAndroidSimpleBufferQueueItf bq, void* ctx) {
        auto* self = static_cast<Impl*>(ctx);
        const auto& wav = self->clips[static_cast<size_t>(SoundId::AmbienceHvac)];
        if (wav.valid()) {
            (*bq)->Enqueue(bq, wav.samples.data(), static_cast<SLuint32>(wav.samples.size() * sizeof(int16_t)));
        }
    }

    bool create_voice(Voice& v, bool isAmbience) {
        SLDataLocator_AndroidSimpleBufferQueue locBufQ = {SL_DATALOCATOR_ANDROIDSIMPLEBUFFERQUEUE, 2};
        SLDataFormat_PCM fmt = {
            SL_DATAFORMAT_PCM,
            1,
            SL_SAMPLINGRATE_44_1,
            SL_PCMSAMPLEFORMAT_FIXED_16,
            SL_PCMSAMPLEFORMAT_FIXED_16,
            SL_SPEAKER_FRONT_CENTER,
            SL_BYTEORDER_LITTLEENDIAN
        };
        SLDataSource src = {&locBufQ, &fmt};
        SLDataLocator_OutputMix locMix = {SL_DATALOCATOR_OUTPUTMIX, outputMixObj};
        SLDataSink sink = {&locMix, nullptr};
        const SLInterfaceID ids[2] = {SL_IID_BUFFERQUEUE, SL_IID_VOLUME};
        const SLboolean req[2] = {SL_BOOLEAN_TRUE, SL_BOOLEAN_TRUE};

        if ((*engineItf)->CreateAudioPlayer(engineItf, &v.playerObj, &src, &sink, 2, ids, req) != SL_RESULT_SUCCESS) {
            return false;
        }
        if ((*v.playerObj)->Realize(v.playerObj, SL_BOOLEAN_FALSE) != SL_RESULT_SUCCESS) return false;
        (*v.playerObj)->GetInterface(v.playerObj, SL_IID_PLAY, &v.playItf);
        (*v.playerObj)->GetInterface(v.playerObj, SL_IID_BUFFERQUEUE, &v.bufQ);
        (*v.playerObj)->GetInterface(v.playerObj, SL_IID_VOLUME, &v.volItf);

        if (isAmbience) {
            v.looping = true;
            (*v.bufQ)->RegisterCallback(v.bufQ, ambience_cb, this);
        }
        (*v.playItf)->SetPlayState(v.playItf, SL_PLAYSTATE_PLAYING);
        return true;
    }
#endif
};

bool AudioEngineOpenSL::init() {
    if (impl_) return true;
    impl_ = new Impl();
#ifdef __ANDROID__
    if (slCreateEngine(&impl_->engineObj, 0, nullptr, 0, nullptr, nullptr) != SL_RESULT_SUCCESS) return false;
    (*impl_->engineObj)->Realize(impl_->engineObj, SL_BOOLEAN_FALSE);
    (*impl_->engineObj)->GetInterface(impl_->engineObj, SL_IID_ENGINE, &impl_->engineItf);
    (*impl_->engineItf)->CreateOutputMix(impl_->engineItf, &impl_->outputMixObj, 0, nullptr, nullptr);
    (*impl_->outputMixObj)->Realize(impl_->outputMixObj, SL_BOOLEAN_FALSE);

    impl_->create_voice(impl_->ambienceVoice, true);
    for (int i = 0; i < Impl::kSfxVoices; ++i) {
        impl_->create_voice(impl_->sfxVoices[i], false);
    }
#endif
    return true;
}

void AudioEngineOpenSL::shutdown() {
    if (!impl_) return;
#ifdef __ANDROID__
    auto destroy_v = [](Impl::Voice& v) {
        if (v.playerObj) {
            (*v.playerObj)->Destroy(v.playerObj);
            v.playerObj = nullptr;
        }
    };
    destroy_v(impl_->ambienceVoice);
    for (auto& v : impl_->sfxVoices) destroy_v(v);
    if (impl_->outputMixObj) (*impl_->outputMixObj)->Destroy(impl_->outputMixObj);
    if (impl_->engineObj) (*impl_->engineObj)->Destroy(impl_->engineObj);
#endif
    delete impl_;
    impl_ = nullptr;
}

void AudioEngineOpenSL::load_clip(SoundId id, WavData wav) {
    if (!impl_) return;
    size_t idx = static_cast<size_t>(id);
    if (idx < impl_->clips.size()) {
        impl_->clips[idx] = std::move(wav);
    }
}

void AudioEngineOpenSL::start_ambience(float volume) {
    if (!impl_) return;
    impl_->ambienceVolume = volume;
#ifdef __ANDROID__
    const auto& wav = impl_->clips[static_cast<size_t>(SoundId::AmbienceHvac)];
    if (!wav.valid() || !impl_->ambienceVoice.bufQ) return;
    (*impl_->ambienceVoice.volItf)->SetVolumeLevel(
        impl_->ambienceVoice.volItf,
        Impl::linear_to_mb(volume * impl_->masterVolume));
    (*impl_->ambienceVoice.bufQ)->Clear(impl_->ambienceVoice.bufQ);
    (*impl_->ambienceVoice.bufQ)->Enqueue(
        impl_->ambienceVoice.bufQ,
        wav.samples.data(),
        static_cast<SLuint32>(wav.samples.size() * sizeof(int16_t)));
#endif
}

void AudioEngineOpenSL::play_sfx(SoundId id, float volume) {
    if (!impl_) return;
    size_t idx = static_cast<size_t>(id);
    if (idx >= impl_->clips.size() || !impl_->clips[idx].valid()) return;
#ifndef __ANDROID__
    (void)volume;
#endif
#ifdef __ANDROID__
    auto& v = impl_->sfxVoices[impl_->nextSfxVoice];
    impl_->nextSfxVoice = (impl_->nextSfxVoice + 1) % Impl::kSfxVoices;
    if (!v.bufQ) return;
    (*v.volItf)->SetVolumeLevel(v.volItf, Impl::linear_to_mb(volume * impl_->masterVolume));
    (*v.bufQ)->Clear(v.bufQ);
    (*v.bufQ)->Enqueue(
        v.bufQ,
        impl_->clips[idx].samples.data(),
        static_cast<SLuint32>(impl_->clips[idx].samples.size() * sizeof(int16_t)));
#endif
}

void AudioEngineOpenSL::set_master_volume(float vol) {
    if (!impl_) return;
    impl_->masterVolume = std::clamp(vol, 0.0f, 1.0f);
#ifdef __ANDROID__
    if (impl_->ambienceVoice.volItf) {
        (*impl_->ambienceVoice.volItf)->SetVolumeLevel(
            impl_->ambienceVoice.volItf,
            Impl::linear_to_mb(impl_->ambienceVolume * impl_->masterVolume));
    }
#endif
}

} // namespace rq
