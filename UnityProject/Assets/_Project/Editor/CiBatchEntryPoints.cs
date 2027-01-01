using UnityEditor;
using UnityEngine;

namespace RedQueen.Editor
{
    public static class CiBatchEntryPoints
    {
        public static void PrepareProjectAndBuildAndroidApk()
        {
            LaboratorySceneBuilder.CreateUrpProfiles();
            LaboratorySceneBuilder.BuildAllScenes();
            ReleaseBuildPipeline.ApplyMobileOptimizationOverrides();
            ReleaseBuildPipeline.BuildAndroidArm64();
            Debug.Log("[RedQueen CI] Completed Android ARM64 APK pipeline.");
        }

        public static void PrepareProjectAndBuildWindows64()
        {
            LaboratorySceneBuilder.CreateUrpProfiles();
            LaboratorySceneBuilder.BuildAllScenes();
            ReleaseBuildPipeline.BuildWindows64();
            Debug.Log("[RedQueen CI] Completed Windows x64 pipeline.");
        }
    }
}
