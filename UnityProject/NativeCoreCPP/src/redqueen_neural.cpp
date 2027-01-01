#include "../include/redqueen_abi.h"
#include <algorithm>
#include <array>
#include <cmath>

namespace {

constexpr int kDim = 16;
constexpr float kAmbientTempC = 20.0f;
constexpr float kThermalSafeMaxC = 82.0f;
constexpr float kThermalNormalizeMaxC = 110.0f;

// Target neural signature xi* representing Sintya's baseline coherent neural attractor
constexpr std::array<float, kDim> kTargetPattern = {
     1.0f, -1.0f,  1.0f,  1.0f, -1.0f,  1.0f, -1.0f, -1.0f,
     1.0f,  1.0f, -1.0f,  1.0f, -1.0f, -1.0f,  1.0f, -1.0f
};

float dot_pattern(const float* v) {
    float acc = 0.0f;
    for (int i = 0; i < kDim; ++i) {
        acc += v[i] * kTargetPattern[i];
    }
    return acc / static_cast<float>(kDim);
}

float rk4_temp_step(float tempC, float heatPower, float coolingCoeff, float dt) {
    auto dT = [heatPower, coolingCoeff](float T) -> float {
        return heatPower - coolingCoeff * (T - kAmbientTempC);
    };
    float k1 = dT(tempC);
    float k2 = dT(tempC + 0.5f * dt * k1);
    float k3 = dT(tempC + 0.5f * dt * k2);
    float k4 = dT(tempC + dt * k3);
    float next = tempC + (dt / 6.0f) * (k1 + 2.0f * k2 + 2.0f * k3 + k4);
    return std::clamp(next, kAmbientTempC, 140.0f);
}

} // namespace

extern "C" {

RQ_EXPORT void rq_neural_init(RQNeuralState* state) {
    if (!state) return;
    // Start with partially degraded neural activations (mixed noise + baseline)
    for (int i = 0; i < kDim; ++i) {
        state->activations[i] = (i % 3 == 0) ? -kTargetPattern[i] * 0.4f : kTargetPattern[i] * 0.35f;
    }
    state->temperatureCelsius = 28.0f;
    state->coherence = 0.22f;
    state->signalNoiseFloor = 0.30f;
    state->iterationCount = 0;
}

RQ_EXPORT RQNeuralStepResult rq_neural_step(
    RQNeuralState* state,
    float targetSyncRate,
    float dampingFilter,
    int32_t isGridStable,
    float dtSeconds)
{
    RQNeuralStepResult out{};
    if (!state) return out;

    const float sync = std::clamp(targetSyncRate, 0.10f, 1.00f);
    const float filter = std::clamp(dampingFilter, 0.05f, 1.00f);
    const float dt = std::clamp(dtSeconds, 0.001f, 0.5f);
    const float gridFactor = isGridStable ? 1.0f : 0.62f;

    // Noise floor scales super-linearly with aggressive sync, damped by filter
    const float baseNoise = 0.10f + 0.60f * std::pow(sync, 1.65f);
    const float noiseFloor = std::clamp(baseNoise * (1.0f - 0.72f * filter) / gridFactor, 0.04f, 0.98f);
    state->signalNoiseFloor = noiseFloor;

    // Thermal ODE integration using RK4: dT/dt = P_gen - k_cool * (T - T_amb)
    const float heatPower = (34.0f * sync * sync + 3.5f * filter) / gridFactor;
    const float coolingCoeff = 0.58f;
    state->temperatureCelsius = rk4_temp_step(state->temperatureCelsius, heatPower, coolingCoeff, dt);

    // Continuous Hopfield recurrent attractor update: dx/dt = -x + tanh(beta * overlap * xi* - noise)
    const float beta = (1.35f + 2.4f * sync) * gridFactor;
    const int substeps = 4;
    const float h = dt / static_cast<float>(substeps);
    for (int s = 0; s < substeps; ++s) {
        const float overlap = dot_pattern(state->activations);
        for (int i = 0; i < kDim; ++i) {
            // Deterministic pseudo-chaotic synaptic perturbation proportional to noiseFloor
            const float phase = static_cast<float>((state->iterationCount + 1) * (i + 3));
            const float perturb = std::sin(phase * 1.731f) * noiseFloor * 0.85f;
            const float drive = beta * overlap * kTargetPattern[i] + perturb;
            const float dxdt = -state->activations[i] + std::tanh(drive);
            state->activations[i] = std::clamp(state->activations[i] + h * dxdt, -1.0f, 1.0f);
        }
    }

    // Cosine similarity with target pattern xi* normalized to [0, 1]
    float dot = 0.0f;
    float normSq = 0.0f;
    for (int i = 0; i < kDim; ++i) {
        dot += state->activations[i] * kTargetPattern[i];
        normSq += state->activations[i] * state->activations[i];
    }
    const float denom = std::sqrt(std::max(1e-5f, normSq)) * std::sqrt(static_cast<float>(kDim));
    const float cosine = std::clamp(dot / denom, -1.0f, 1.0f);
    state->coherence = std::clamp(0.5f * (cosine + 1.0f), 0.0f, 1.0f);
    state->iterationCount++;

    const float snr = std::clamp(sync / std::max(0.05f, noiseFloor), 0.1f, 12.0f);
    const float normTemp = std::clamp((state->temperatureCelsius - kAmbientTempC) / (kThermalNormalizeMaxC - kAmbientTempC), 0.0f, 1.0f);
    const bool overload = (state->temperatureCelsius > kThermalSafeMaxC) || (sync > 0.88f && filter < 0.45f);

    out.coherence = state->coherence;
    out.normalizedThermalLoad = normTemp;
    out.signalToNoiseRatio = snr;
    out.overloadOccurred = overload ? 1 : 0;

    if (overload) {
        out.stabilityDelta = -0.18f;
        out.agitationDelta = 0.32f;
    } else if (snr >= 2.2f && state->coherence > 0.60f) {
        out.stabilityDelta = 0.06f;
        out.agitationDelta = -0.05f;
    } else {
        out.stabilityDelta = -0.02f;
        out.agitationDelta = noiseFloor > 0.45f ? 0.10f : 0.0f;
    }

    return out;
}

} // extern "C"
