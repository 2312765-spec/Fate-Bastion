using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace FateBastion.Editor.UI
{
    /// <summary>
    /// Windows x64 player builds (C-16): Release IL2CPP (the submitted build) and Development IL2CPP (profiler, debug
    /// panel). The project stays on Mono for daily work (CLAUDE.md 3); the backend is switched for the build only and put
    /// back afterwards, so ProjectSettings is left as it was. Output goes to Builds/ (git-ignored).
    /// </summary>
    public static class ReleaseBuilder
    {
        public const string ReleaseFolder = "Builds/Release";
        public const string DevelopmentFolder = "Builds/Development";
        public const string ExeName = "FateBastion.exe";

        [MenuItem("Tools/Build/Release IL2CPP (Windows x64)")]
        public static void BuildReleaseFromMenu() => Build(development: false);

        [MenuItem("Tools/Build/Development IL2CPP (Windows x64)")]
        public static void BuildDevelopmentFromMenu() => Build(development: true);

        /// <summary>Command line: -executeMethod FateBastion.Editor.UI.ReleaseBuilder.BuildReleaseCli -quit (exit 1 on failure).</summary>
        public static void BuildReleaseCli() => Exit(Build(development: false));

        /// <summary>Command line: -executeMethod FateBastion.Editor.UI.ReleaseBuilder.BuildDevelopmentCli -quit.</summary>
        public static void BuildDevelopmentCli() => Exit(Build(development: true));

        /// <summary>Enabled scenes of the Build Settings list, in order (Boot first).</summary>
        public static string[] GetScenes() =>
            EditorBuildSettings.scenes.Where(scene => scene.enabled && !string.IsNullOrEmpty(scene.path))
                .Select(scene => scene.path).ToArray();

        /// <summary>Builds the player; true on success. Logs a one-line summary with size, time and error count.</summary>
        public static bool Build(bool development)
        {
            string[] scenes = GetScenes();
            if (scenes.Length == 0)
            {
                Debug.LogError("[Build] No enabled scene in Build Settings.");
                return false;
            }

            string folder = development ? DevelopmentFolder : ReleaseFolder;
            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = Path.Combine(folder, ExeName),
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                // Release has no Development flag, so the F1 debug panel (#if DEVELOPMENT_BUILD) is compiled out.
                options = development ? BuildOptions.Development : BuildOptions.None
            };

            NamedBuildTarget standalone = NamedBuildTarget.Standalone;
            ScriptingImplementation previous = PlayerSettings.GetScriptingBackend(standalone);
            try
            {
                if (previous != ScriptingImplementation.IL2CPP)
                    PlayerSettings.SetScriptingBackend(standalone, ScriptingImplementation.IL2CPP);

                BuildReport report = BuildPipeline.BuildPlayer(options);
                BuildSummary summary = report.summary;
                bool ok = summary.result == BuildResult.Succeeded;
                string line = $"[Build] {(development ? "Development" : "Release")} IL2CPP: {summary.result}, " +
                              $"{summary.totalSize / (1024f * 1024f):0.0} MB, {summary.totalTime.TotalMinutes:0.0} min, " +
                              $"{summary.totalErrors} error(s), {summary.totalWarnings} warning(s) -> {options.locationPathName}";
                if (ok) Debug.Log(line);
                else Debug.LogError(line);
                return ok;
            }
            catch (Exception exception)
            {
                Debug.LogError($"[Build] Failed: {exception}");
                return false;
            }
            finally
            {
                if (PlayerSettings.GetScriptingBackend(standalone) != previous)
                    PlayerSettings.SetScriptingBackend(standalone, previous);
            }
        }

        private static void Exit(bool ok)
        {
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }
    }
}
