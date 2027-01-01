#include "../include/redqueen_abi.h"
#include <algorithm>
#include <cmath>

extern "C" {

RQ_EXPORT RQCompoundResult rq_compound_evaluate(const RQCompoundRequest* req) {
    RQCompoundResult res{};
    if (!req) return res;

    if (!req->isPowerStable) {
        res.outcomeCode = 1; // NoPower
        return res;
    }

    if (req->neuroSedativeUnits <= 0 || req->cryoBufferUnits <= 0) {
        res.outcomeCode = 0; // MissingReagents
        return res;
    }

    // Ideal Formula RQ-4: 2 Neuro-Sedative : 1 Cryo-Buffer + Catalyst S-9
    const float actualRatio = static_cast<float>(req->neuroSedativeUnits) /
                              static_cast<float>(req->cryoBufferUnits);
    const float ratioError = std::fabs(actualRatio - 2.0f);

    // Arrhenius kinetics: k(T) = A * exp(-Ea / (R * T_K))
    const float tempC = std::clamp(req->chamberTempCelsius, -20.0f, 95.0f);
    const float tempK = tempC + 273.15f;
    const float R = 8.314f;
    const float Ea = req->synapticCatalystUnits >= 1 ? 18500.0f : 27500.0f; // Catalyst lowers activation energy
    const float refK = std::exp(-Ea / (R * 281.15f));
    const float kRate = std::exp(-Ea / (R * tempK)) / std::max(1e-12f, refK);

    // Enthalpy spike proportional to excess unbuffered neuro-sedative and high temperature
    const float thermalPenalty = (tempC > 18.0f)
        ? (tempC - 18.0f) * 0.08f
        : ((tempC < 2.0f) ? (2.0f - tempC) * 0.05f : 0.0f);
    const float totalError = ratioError + thermalPenalty;
    const float deltaT = (12.0f * ratioError + 4.0f) * std::clamp(kRate, 0.25f, 4.5f);
    const float peakTemp = tempC + deltaT;

    res.ratioError = totalError;
    res.peakTempCelsius = peakTemp;

    if (totalError <= 0.35f && req->synapticCatalystUnits >= 1 && peakTemp < 30.0f) {
        res.outcomeCode = 2; // OptimalStabilizer
        res.yieldFraction = std::clamp(1.0f - totalError, 0.70f, 1.0f);
        res.stabilityDelta = 0.22f;
        res.agitationDelta = -0.25f;
    } else if (totalError <= 1.15f && peakTemp < 48.0f) {
        res.outcomeCode = 3; // SuboptimalMixture
        res.yieldFraction = std::clamp(0.45f - totalError * 0.25f, 0.0f, 0.45f);
        res.stabilityDelta = -0.06f;
        res.agitationDelta = 0.14f;
    } else {
        res.outcomeCode = 4; // ExothermicFailure
        res.yieldFraction = 0.0f;
        res.stabilityDelta = -0.22f;
        res.agitationDelta = 0.38f;
    }

    return res;
}

} // extern "C"
