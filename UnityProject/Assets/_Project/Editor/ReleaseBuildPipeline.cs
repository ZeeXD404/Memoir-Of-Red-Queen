using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace RedQueen.Editor
{
    public static class ReleaseBuildPipeline
    {
        [MenuItem("RedQueen/3. Optimize Android Textures & Audio (ASTC 6x6 / Vorbis)")]
        public static void ApplyMobileOptimizationOverrides()
        {
            string[] textureGuids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/_Project", "Assets/ThirdParty" });
            int updatedTextures = 0;

            foreach (string guid in textureGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;

                TextureImporterPlatformSettings androidSettings = importer.GetPlatformTextureSettings("Android");
                androidSettings.overridden = true;
                androidSettings.maxTextureSize = path.Contains("/Characters/") ? 1024 : 1024;
                androidSettings.format = TextureImporterFormat.ASTC_6x6;
                androidSettings.compressionQuality = (int)TextureCompressionQuality.Normal;
                importer.SetPlatformTextureSettings(androidSettings);
                importer.SaveAndReimport();
                updatedTextures++;
            }

            string[] audioGuids = AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/_Project", "Assets/ThirdParty" });
            int updatedAudio = 0;
            foreach (string guid in audioGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as AudioImporter;
                if (importer == null) continue;

                AudioImporterSampleSettings settings = importer.defaultSampleSettings;
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                settings.quality = 0.70f;
                settings.loadType = path.Contains("Ambience") || path.Contains("Music")
                    ? AudioClipLoadType.Streaming
                    : AudioClipLoadType.CompressedInMemory;
                importer.defaultSampleSettings = settings;
                importer.SaveAndReimport();
                updatedAudio++;
            }

            Debug.Log($"[RedQueen] Optimization pass applied: {updatedTextures} textures (ASTC 6x6), {updatedAudio} audio clips (Vorbis).");
        }

        [MenuItem("RedQueen/4. Build Windows x64 Release")]
        public static void BuildWindows64()
        {
            ConfigurePlayerSettings();
            string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            Directory.CreateDirectory("Builds/Windows");

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = "Builds/Windows/MemoirOfRedQueen.exe",
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            Debug.Log($"[RedQueen] Windows x64 Build: {report.summary.result}, Size={report.summary.totalSize} bytes");
        }

        [MenuItem("RedQueen/5. Build Android ARM64 IL2CPP APK")]
        public static void BuildAndroidArm64()
        {
            ConfigurePlayerSettings();
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;

            string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            Directory.CreateDirectory("Builds/Android");

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = "Builds/Android/MemoirOfRedQueen_arm64.apk",
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            Debug.Log($"[RedQueen] Android ARM64 Build: {report.summary.result}, Size={report.summary.totalSize} bytes");
        }

        private static void ConfigurePlayerSettings()
        {
            PlayerSettings.companyName = "JeeMikoResearch";
            PlayerSettings.productName = "Memoir of Red Queen";
            PlayerSettings.bundleVersion = "0.9.0";
        }
    }
}
