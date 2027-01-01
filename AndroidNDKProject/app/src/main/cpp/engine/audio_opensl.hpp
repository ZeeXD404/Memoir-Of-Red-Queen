#pragma once

#include "asset_loader.hpp"
#include <cstdint>
#include <vector>

namespace rq {

enum class SoundId : int32_t {
    AmbienceHvac = 0,
    FootstepConcrete = 1,
    FootstepTile = 2,
    FootstepMetal = 3,
    DoorCreak = 4,
    FlashlightClick = 5,
    SwitchClick = 6,
    BreakerClunk = 7,
    TerminalBeep = 8,
    PhoneRing = 9,
    SintyaLaugh = 10,
    SintyaBreath = 11,
    Count = 12
};

class AudioEngineOpenSL {
public:
    bool init();
    void shutdown();
    void load_clip(SoundId id, WavData wav);
    void start_ambience(float volume = 0.35f);
    void play_sfx(SoundId id, float volume = 0.85f);
    void set_master_volume(float vol);

private:
    struct Impl;
    Impl* impl_ = nullptr;
};

} // namespace rq
