#include "../include/redqueen_abi.h"
#include <cassert>
#include <cmath>
#include <cstdio>
#include <cstdlib>
#include <vector>

static_assert(sizeof(RQVec3) == 12, "RQVec3 must match Unity C# Vector3 12-byte layout");
static_assert(sizeof(RQNeuralState) == 80, "RQNeuralState ABI layout size check");
static_assert(sizeof(RQCompoundRequest) == 20, "RQCompoundRequest ABI layout size check");

static void check(bool cond, const char* msg) {
    if (!cond) {
        std::fprintf(stderr, "FAIL: %s\n", msg);
        std::abort();
    }
}

static void test_neural_hopfield_convergence_and_thermal_rk4() {
    RQNeuralState state{};
    rq_neural_init(&state);
    float initialCoherence = state.coherence;

    // 1. Optimal tuning: moderate sync + strong damping + stable power
    RQNeuralStepResult r{};
    for (int i = 0; i < 40; ++i) {
        r = rq_neural_step(&state, 0.68f, 0.90f, 1, 0.25f);
        check(std::isfinite(r.coherence) && std::isfinite(r.normalizedThermalLoad), "Neural step outputs must be finite");
        check(r.overloadOccurred == 0, "Optimal damped run must not thermally overload");
    }
    check(r.coherence > initialCoherence + 0.35f, "Hopfield attractor should converge toward target coherence");
    check(state.temperatureCelsius < 80.0f, "RK4 cooling equilibrium should hold below thermal danger threshold");
    std::printf("[PASS] Neural Hopfield Convergence: init=%.3f -> final=%.3f, Temp=%.2f C, SNR=%.2f\n",
                initialCoherence, r.coherence, state.temperatureCelsius, r.signalToNoiseRatio);

    // 2. Unstable grid + aggressive sync + poor damping => thermal runaway & overload
    rq_neural_init(&state);
    bool overloaded = false;
    for (int i = 0; i < 50; ++i) {
        r = rq_neural_step(&state, 0.98f, 0.12f, 0, 0.35f);
        if (r.overloadOccurred) {
            overloaded = true;
            break;
        }
    }
    check(overloaded, "Underdamped high-sync on unstable grid must trigger thermal overload");
    check(r.stabilityDelta < 0.0f && r.agitationDelta > 0.0f, "Overload must penalize Sintya stability");
    std::printf("[PASS] Neural Thermal Runaway Detection: Temp=%.2f C, Overload=%d\n",
                state.temperatureCelsius, r.overloadOccurred);
}

static void test_arrhenius_compounding() {
    RQCompoundRequest optimal{2, 1, 1, 8.5f, 1};
    RQCompoundResult resOk = rq_compound_evaluate(&optimal);
    check(resOk.outcomeCode == 2, "2:1 ratio with catalyst at 8.5C must yield OptimalStabilizer");
    check(resOk.yieldFraction >= 0.85f && resOk.stabilityDelta > 0.0f, "Optimal compound yield/stability check");

    RQCompoundRequest noPower{2, 1, 1, 8.5f, 0};
    check(rq_compound_evaluate(&noPower).outcomeCode == 1, "Unpowered chamber must return NoPower");

    RQCompoundRequest hotBad{1, 3, 0, 34.0f, 1};
    RQCompoundResult resFail = rq_compound_evaluate(&hotBad);
    check(resFail.outcomeCode == 4, "Wrong ratio + high ambient temp without catalyst must cause ExothermicFailure");
    check(resFail.peakTempCelsius > 50.0f && resFail.agitationDelta > 0.30f, "Exothermic spike verified");

    std::printf("[PASS] Arrhenius Compounding: OptimalPeak=%.2f C (yield=%.2f) | FailPeak=%.2f C (code=%d)\n",
                resOk.peakTempCelsius, resOk.yieldFraction, resFail.peakTempCelsius, resFail.outcomeCode);
}

static void test_perception_and_sintya_10_state_fsm_soak() {
    // Acoustic attenuation monotonicity
    float nearDb = rq_perception_acoustic({0, 0, 0}, {2, 0, 0}, 74.0f, 20.0f);
    float farDb = rq_perception_acoustic({0, 0, 0}, {17, 0, 0}, 74.0f, 20.0f);
    float outDb = rq_perception_acoustic({0, 0, 0}, {22, 0, 0}, 74.0f, 20.0f);
    check(nearDb > farDb && farDb > 0.0f && outDb == 0.0f, "Acoustic inverse-power falloff verified");

    // Visual cone check
    float frontLit = rq_perception_visual({0, 0, 0}, {0, 0, 1}, {0, 0, 6}, 22.0f, 58.0f, 0.9f, 1);
    float behind = rq_perception_visual({0, 0, 0}, {0, 0, 1}, {0, 0, -6}, 22.0f, 58.0f, 0.9f, 1);
    check(frontLit > 0.4f && behind == 0.0f, "Visual FOV cone verified");

    // 10,000-tick stress & invariant soak across FSM states
    RQSintyaMemory mem{};
    rq_sintya_init(&mem);
    RQSintyaInput in{};
    in.deltaTime = 0.05f;
    in.sintyaForward = {0, 0, 1};
    in.targetLightExposure = 0.85f;

    int transitions = 0;
    int attacks = 0;
    for (int tick = 0; tick < 10000; ++tick) {
        float t = static_cast<float>(tick) * 0.05f;
        in.sintyaPos = {std::sin(t * 0.2f) * 3.0f, 0.0f, std::cos(t * 0.2f) * 3.0f};
        in.playerPos = {0.0f, 0.0f, (tick % 400 < 200) ? 4.2f : 14.0f};
        in.hasLineOfSight = (tick % 3 == 0) ? 1 : 0;
        in.heardIntensity = (tick % 120 == 0) ? 0.85f : 0.0f;
        in.lastHeardPos = in.playerPos;
        in.isObservedByCamera = 1; // Player watches Sintya during entire soak

        if (tick == 4000) {
            mem.stability = 0.25f;
            mem.agitation = 0.80f;
        }
        if (tick == 8000) {
            mem.stability = 0.95f;
            mem.agitation = 0.10f;
        }

        RQSintyaDecision dec = rq_sintya_tick(&mem, &in);
        check(dec.nextState >= 0 && dec.nextState <= 9, "FSM state out of [0..9] bounds");
        check(dec.triggerUnobservedRelocation == 0, "Invariant violated: relocated while observed by camera!");
        check(std::isfinite(dec.desiredSpeed) && std::isfinite(mem.suspicion), "NaN/Inf in Sintya AI");
        if (dec.stateChanged) transitions++;
        if (dec.triggerAttack) attacks++;
    }
    check(mem.currentState == 9, "High stability + low agitation must settle into Stabilized (state 9)");
    check(transitions > 2 && attacks >= 0, "FSM exercised transitions cleanly");

    std::printf("[PASS] Sintya 10,000-Tick AI Soak: transitions=%d, attacks=%d, finalState=%d (Stabilized), 0 observed teleports\n",
                transitions, attacks, mem.currentState);
}

static void test_horror_director_and_endings() {
    RQDirectorRule rules[3] = {
        {101, 2.0f, 30.0f, 3, 2.0f, 30.0f, 0.90f, -999.0f, 0},
        {102, 1.4f, 25.0f, 4, 2.0f, 30.0f, 0.90f, -999.0f, 0},
        {103, 1.1f, 20.0f, 5, 2.0f, 30.0f, 0.80f, -999.0f, 0}
    };
    RQDirectorContext ctx{50.0f, -999.0f, -1, 0.55f, 0.60f, 10.0f};

    float score = 0.0f;
    int32_t first = rq_director_select(rules, 3, &ctx, &score);
    check(first == 101 && score > 1.0f, "Highest priority eligible rule must be selected first");

    // Global cooldown must block immediate event
    ctx.elapsedSeconds = 56.0f;
    check(rq_director_select(rules, 3, &ctx, &score) == -1, "Global cooldown must block event spam");

    // Anti-repetition must pick 102 rather than repeating 101
    ctx.elapsedSeconds = 90.0f;
    int32_t second = rq_director_select(rules, 3, &ctx, &score);
    check(second == 102, "Anti-repetition must forbid repeating rule 101 immediately");

    // Ending evaluator branches
    check(rq_evaluate_ending(0.92f, 0.85f, 2, 0, 1) == 0, "True stabilization ending mismatch");
    check(rq_evaluate_ending(0.60f, 0.55f, 1, 1, 0) == 1, "Fragmented awakening ending mismatch");
    check(rq_evaluate_ending(0.28f, 0.40f, 1, 3, 1) == 2, "Obsession consumed ending mismatch");

    std::printf("[PASS] Phase 6-7 Director & Endings: first=%d second=%d, 3 endings verified\n", first, second);
}

int main() {
    test_neural_hopfield_convergence_and_thermal_rk4();
    test_arrhenius_compounding();
    test_perception_and_sintya_10_state_fsm_soak();
    test_horror_director_and_endings();
    std::printf("ALL NATIVE C++20 RESEARCH & STRESS TESTS PASSED.\n");
    return 0;
}
