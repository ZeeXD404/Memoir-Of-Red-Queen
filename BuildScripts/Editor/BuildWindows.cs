// Memoir of Red Queen — Windows x64 Build Script (Unity 6 LTS Editor)

using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace MemoirOfRedQueen.Editor
{
    public static class BuildWindows
    {
        private const string OutputDir = "build/StandaloneWindows64";

        public static void BuildReleaseWindows64()
        {
            Directory.CreateDirectory(OutputDir);
            string exePath = Path.Combine(OutputDir, "MemoirOfRedQueen.exe");
            string dataDir = Path.Combine(OutputDir, "MemoirOfRedQueen_Data");

            var scenes = EditorBuildSettings.scenes
                .Where(s => s.enabled)
                .Select(s => s.path)
                .ToArray();

            if (scenes.Length == 0)
            {
                throw new InvalidOperationException("No enabled scenes found in EditorBuildSettings.");
            }

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = exePath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.StrictMode
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new Exception($"Windows build failed: {report.summary.result} (errors: {report.summary.totalErrors})");
            }

            if (!File.Exists(exePath) || !Directory.Exists(dataDir))
            {
                throw new Exception($"Windows build output incomplete. Expected {exePath} and {dataDir}.");
            }

            Debug.Log($"[BuildWindows] SUCCESS: {exePath} (Total size: {report.summary.totalSize / (1024f * 1024f):0.00} MB)");
        }
    }
}
