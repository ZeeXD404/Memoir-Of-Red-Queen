using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace RedQueen.Systems.Core
{
    public static class NativeCoreBridge
    {
        private const string LibraryName = "RedQueenCore";

        [StructLayout(LayoutKind.Sequential)]
        public struct RQVec3
        {
            public float x;
            public float y;
            public float z;

            public static implicit operator RQVec3(Vector3 v) => new RQVec3 { x = v.x, y = v.y, z = v.z };
            public static implicit operator Vector3(RQVec3 v) => new Vector3(v.x, v.y, v.z);
        }

        [StructLayout(LayoutKind.Sequential)]
        public unsafe struct RQNeuralState
        {
            public fixed float activations[16];
            public float temperatureCelsius;
            public float coherence;
            public float signalNoiseFloor;
            public int iterationCount;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct RQNeuralStepResult
        {
            public float coherence;
            public float normalizedThermalLoad;
            public float signalToNoiseRatio;
            public float stabilityDelta;
            public float agitationDelta;
            public int overloadOccurred;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct RQCompoundRequest
        {
            public int neuroSedativeUnits;
            public int cryoBufferUnits;
            public int synapticCatalystUnits;
            public float chamberTempCelsius;
            public int isPowerStable;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct RQCompoundResult
        {
            public int outcomeCode;
            public float ratioError;
            public float peakTempCelsius;
            public float yieldFraction;
            public float stabilityDelta;
            public float agitationDelta;
        }

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        public static extern void rq_neural_init(ref RQNeuralState state);

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        public static extern RQNeuralStepResult rq_neural_step(
            ref RQNeuralState state,
            float targetSyncRate,
            float dampingFilter,
            int isGridStable,
            float dtSeconds);

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        public static extern RQCompoundResult rq_compound_evaluate(ref RQCompoundRequest req);

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        public static extern float rq_perception_acoustic(RQVec3 origin, RQVec3 listener, float loudnessDb, float radiusMeters);

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        public static extern float rq_perception_visual(
            RQVec3 eyePos,
            RQVec3 eyeForward,
            RQVec3 targetPos,
            float maxRangeMeters,
            float halfFovDegrees,
            float lightExposure,
            int hasLineOfSight);

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        public static extern float rq_locomotion_noise_db(int stance, float speedMetersPerSec);
    }
}
