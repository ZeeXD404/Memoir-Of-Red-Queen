// Memoir of Red Queen — Android APK Build Script (Unity 6 LTS Editor)
// Produces a single ARM64 IL2CPP APK (NOT AAB) for GitHub Releases.

using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace MemoirOfRedQueen.Editor
{
    public static class BuildAndroid
    {
        private const string OutputDir = "build/Android";

        public static void BuildReleaseApk()
        {
            string version = GetArg("-appVersion", PlayerSettings.bundleVersion);
            int versionCode = int.TryParse(GetArg("-versionCode", "1"), out var code) ? code : 1;

            PlayerSettings.bundleVersion = version;
            PlayerSettings.Android.bundleVersionCode = versionCode;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.androidCreateSymbols = AndroidCreateSymbols.Disabled;

            if (!BuildValidation.RunAll(out var errors))
            {
                throw new InvalidOperationException($"Android build validation failed ({errors.Count} errors).");
            }

            Directory.CreateDirectory(OutputDir);
            string apkName = $"MemoirOfRedQueen-v{version}-arm64.apk";
            string apkPath = Path.Combine(OutputDir, apkName);

            var scenes = EditorBuildSettings.scenes
                .Where(s => s.enabled)
                .Select(s => s.path)
                .ToArray();

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = apkPath,
                target = BuildTarget.Android,
                options = BuildOptions.StrictMode
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new Exception($"Android APK build failed: {report.summary.result} (errors: {report.summary.totalErrors})");
            }

            var generatedApks = Directory.GetFiles(OutputDir, "*.apk", SearchOption.TopDirectoryOnly);
            if (generatedApks.Length != 1)
            {
                throw new Exception($"Expected exactly 1 APK in {OutputDir}, found {generatedApks.Length}.");
            }

            long sizeBytes = new FileInfo(generatedApks[0]).Length;
            Debug.Log($"[BuildAndroid] SUCCESS: {generatedApks[0]} ({sizeBytes / (1024f * 1024f):0.00} MB)");
        }

        private static string GetArg(string name, string fallback)
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], name, StringComparison.Ordinal))
                    return args[i + 1];
            }
            return fallback;
        }
    }
}
