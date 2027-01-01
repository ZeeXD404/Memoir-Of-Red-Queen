// Memoir of Red Queen — Pre-Build Validation Script (Unity 6 LTS Editor)
// Usage in CI: -executeMethod MemoirOfRedQueen.Editor.BuildValidation.RunAllFromCli

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace MemoirOfRedQueen.Editor
{
    public static class BuildValidation
    {
        public static readonly string[] RequiredCoreScenes =
        {
            "Assets/_Project/Scenes/Boot/Boot.unity",
            "Assets/_Project/Scenes/MainMenu/MainMenu.unity",
            "Assets/_Project/Scenes/Prologue/Prologue.unity"
        };

        public static bool RunAll(out List<string> errors)
        {
            errors = new List<string>();

            // 1. Validate required scenes exist in project & Build Settings
            var enabledScenes = EditorBuildSettings.scenes
                .Where(s => s.enabled)
                .Select(s => s.path)
                .ToHashSet(StringComparer.Ordinal);

            foreach (var scenePath in RequiredCoreScenes)
            {
                if (!File.Exists(scenePath))
                    errors.Add($"Missing core scene file: {scenePath}");
                else if (!enabledScenes.Contains(scenePath))
                    errors.Add($"Core scene is not enabled in EditorBuildSettings: {scenePath}");
            }

            // 2. Validate Android target settings enforce APK (not AAB), ARM64, IL2CPP
            if (EditorUserBuildSettings.buildAppBundle)
                errors.Add("Android buildAppBundle must be FALSE for GitHub Release APK distribution.");

            var arch = PlayerSettings.Android.targetArchitectures;
            if ((arch & AndroidArchitecture.ARM64) == 0)
                errors.Add("Android target architecture must include ARM64.");

            if (PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android) != ScriptingImplementation.IL2CPP)
                errors.Add("Android scripting backend must be IL2CPP.");

            if (string.IsNullOrWhiteSpace(PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android)))
                errors.Add("Android Application Identifier must not be empty.");

            // 3. Validate no secrets committed inside Assets/
            var suspiciousFiles = Directory.Exists("Assets")
                ? Directory.GetFiles("Assets", "*.*", SearchOption.AllDirectories)
                    .Where(f => f.EndsWith(".keystore", StringComparison.OrdinalIgnoreCase)
                             || f.EndsWith(".ulf", StringComparison.OrdinalIgnoreCase)
                             || f.EndsWith(".env", StringComparison.OrdinalIgnoreCase))
                : Enumerable.Empty<string>();

            foreach (var file in suspiciousFiles)
            {
                errors.Add($"Forbidden credential/secret file detected inside Assets/: {file}");
            }

            foreach (var err in errors)
                Debug.LogError($"[BuildValidation] {err}");

            if (errors.Count == 0)
                Debug.Log("[BuildValidation] All pre-build checks passed.");

            return errors.Count == 0;
        }

        public static void RunAllFromCli()
        {
            if (!RunAll(out var errors))
            {
                EditorApplication.Exit(1);
            }
        }
    }
}
