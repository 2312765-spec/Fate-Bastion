#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.IO;
using Unity.Profiling;
using UnityEngine;
using FateBastion.Enemies;

namespace FateBastion.UI.World
{
    /// <summary>
    /// C-15 measuring tool (Editor and Development builds only): records frame time, render counters, GC Alloc and
    /// memory with ProfilerRecorder for a set real-time duration, then appends one row to a CSV file.
    /// Render counters (draw calls, batches…) only exist in the Editor and Development builds, like this class.
    /// </summary>
    public sealed class PerfProbe : MonoBehaviour
    {
        // Technical: 30 s at up to 300 FPS; frames beyond this are ignored (the capture ends on time first).
        private const int MaxFrames = 9000;
        private const string FileName = "perf_c15.csv";

        private readonly PerfStats _stats = new PerfStats(MaxFrames);
        private ProfilerRecorder _gcAlloc, _drawCalls, _batches, _setPass, _triangles, _totalUsed, _gcUsed;
        private EnemyManager _enemies;
        private string _label;
        private float _remaining;

        public bool IsCapturing { get; private set; }

        /// <summary>Raised once per capture with the finished report (already written to the CSV).</summary>
        public event Action<PerfReport> Finished;

        /// <summary>CSV location: TestResults/ next to Assets in the Editor (git-ignored), persistentDataPath in builds.</summary>
        public static string OutputPath
        {
            get
            {
#if UNITY_EDITOR
                string dir = Path.Combine(Path.GetDirectoryName(Application.dataPath) ?? ".", "TestResults", "Perf");
#else
                string dir = Path.Combine(Application.persistentDataPath, "Perf");
#endif
                return Path.Combine(dir, FileName);
            }
        }

        private void OnEnable()
        {
            _gcAlloc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            _drawCalls = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            _batches = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count");
            _setPass = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            _triangles = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
            _totalUsed = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Total Used Memory");
            _gcUsed = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Used Memory");
        }

        private void OnDisable()
        {
            _gcAlloc.Dispose();
            _drawCalls.Dispose();
            _batches.Dispose();
            _setPass.Dispose();
            _triangles.Dispose();
            _totalUsed.Dispose();
            _gcUsed.Dispose();
            IsCapturing = false;
        }

        /// <summary>Starts a capture of <paramref name="seconds"/> real seconds; enemies are counted when a manager is given.</summary>
        public void Begin(string label, float seconds, EnemyManager enemies)
        {
            _label = label;
            _remaining = Mathf.Max(0.1f, seconds);
            _enemies = enemies;
            _stats.Clear();
            IsCapturing = true;
        }

        /// <summary>Memory only (soak checkpoints): no frame stats, written as a row with 0 frames.</summary>
        public PerfReport SampleMemory(string label)
        {
            var report = new PerfStats(1).Build(label, LastValue(_totalUsed), LastValue(_gcUsed));
            Write(report);
            return report;
        }

        private void Update()
        {
            if (!IsCapturing) return;

            int alive = _enemies != null ? _enemies.ActiveEnemies.Count : 0;
            _stats.AddFrame(Time.unscaledDeltaTime * 1000f, LastValue(_gcAlloc), LastValue(_drawCalls), LastValue(_batches),
                LastValue(_setPass), LastValue(_triangles), alive);

            _remaining -= Time.unscaledDeltaTime;
            if (_remaining > 0f && !_stats.IsFull) return;

            IsCapturing = false;
            PerfReport report = _stats.Build(_label, LastValue(_totalUsed), LastValue(_gcUsed));
            Write(report);
            Finished?.Invoke(report);
        }

        private static long LastValue(ProfilerRecorder r) => r.Valid ? r.LastValue : 0;

        private static void Write(PerfReport report)
        {
            string path = OutputPath;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path) ?? ".");
                bool newFile = !File.Exists(path);
                using (var w = new StreamWriter(path, append: true))
                {
                    if (newFile) w.WriteLine(PerfReport.CsvHeader);
                    w.WriteLine(report.ToCsvRow());
                }

                Debug.Log($"[Perf] {report.Label}: {report.AvgFps:0.0} FPS (1% {report.Low1PctFps:0.0}), " +
                          $"{report.AvgDrawCalls:0} draw calls, {report.AvgGcAllocBytes:0} B GC/frame, " +
                          $"{report.AvgEnemies:0} enemies → {path}");
            }
            catch (IOException e)
            {
                Debug.LogError($"[Perf] Cannot write {path}: {e.Message}");
            }
        }
    }
}
#endif
