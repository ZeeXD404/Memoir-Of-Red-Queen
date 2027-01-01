#include "../include/redqueen_abi.h"
#include <algorithm>

extern "C" {

RQ_EXPORT float rq_locomotion_noise_db(int32_t stance, float speedMetersPerSec) {
    if (speedMetersPerSec < 0.15f) return 0.0f;
    switch (stance) {
        case 1: return 28.0f; // Crouch
        case 2: return 74.0f; // Sprint
        default: return 50.0f; // Walk
    }
}

} // extern "C"
