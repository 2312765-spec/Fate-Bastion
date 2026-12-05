using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using FateBastion.UI.World;

namespace FateBastion.Editor.UI
{
    /// <summary>
    /// Tools > Perf (C-15): runs the fixed benchmark of PerfBenchmarkRunner in Play mode from Game.unity. The scene is
    /// only opened to play, never saved. Editor numbers are for before/after comparison; report numbers come from a
    /// Development build started with -perfBenchmark.
    /// </summary>
    public static class PerfBenchmarkMenu
    {
        public const string GameScenePath = "Assets/_Project/Scenes/Game.unity";

        [MenuItem("Tools/Perf/Run FPS Benchmark (wave 50, x2, 30 s)")]
        public static void RunFps() => Run("-perfLabel editor");

        [MenuItem("Tools/Perf/Run Soak Benchmark (50 waves, x2)")]
        public static void RunSoak() => Run("-perfMode soak -perfLabel editor");

        /// <summary>Development build used for the report numbers (render counters only exist in Development builds).</summary>
        public const string PlayerPath = "Builds/Perf/FateBastion.exe";

        [MenuItem("Tools/Perf/Build Perf Player (Development)")]
        public static void BuildPlayer()
        {
            // Same scenes and settings as a normal build; only Development is added. Builds/ is git-ignored.
            var options = new BuildPlayerOptions
            {
                scenes = EditorBuildSettingsScene.GetActiveSceneList(EditorBuildSettings.scenes),
                locationPathName = PlayerPath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.Development
            };
            UnityEditor.Build.Reporting.BuildReport report = BuildPipeline.BuildPlayer(options);
            UnityEngine.Debug.Log($"[Perf] Build {report.summary.result} → {PlayerPath} ({report.summary.totalTime.TotalSeconds:0} s)");
            if (UnityEngine.Application.isBatchMode) EditorApplication.Exit(report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? 0 : 1);
        }

        [MenuItem("Tools/Perf/Open Results Folder")]
        public static void OpenResults() =>
            EditorUtility.RevealInFinder(System.IO.Path.GetDirectoryName(PerfProbe.OutputPath));

        /// <summary>Starts Play mode from Game.unity with the benchmark tokens (also usable from script eval).</summary>
        public static void Run(string tokens)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            // Process-level, so it survives the domain reload of entering Play mode; the runner clears it once read.
            Environment.SetEnvironmentVariable(PerfBenchmarkArgs.EnvVar, string.IsNullOrWhiteSpace(tokens) ? "-perfLabel editor" : tokens);
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(GameScenePath);
            EditorApplication.playModeStateChanged += ResetStartScene;
            EditorApplication.EnterPlaymode();
        }

        private static void ResetStartScene(PlayModeStateChange change)
        {
            if (change != PlayModeStateChange.EnteredEditMode) return;
            EditorSceneManager.playModeStartScene = null;
            Environment.SetEnvironmentVariable(PerfBenchmarkArgs.EnvVar, null);
            EditorApplication.playModeStateChanged -= ResetStartScene;
        }
    }
}
