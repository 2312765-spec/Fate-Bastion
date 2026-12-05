using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Profiling;
using UnityEditorInternal;
using UnityEngine;

namespace FateBastion.Editor.UI
{
    /// <summary>
    /// Tools > Perf > Analyze GC In Profile (C-15): loads a Profiler capture (.raw from a build started with
    /// -profiler-log-file, or a saved .data) and lists where GC.Alloc happens on the main thread, by sample path,
    /// averaged over the last frames. Also runs in batch mode through <see cref="RunFromCommandLine"/>.
    /// </summary>
    public static class PerfGcAnalyzer
    {
        // Technical: frames analysed from the end of the capture (the benchmark capture window is the end of the run).
        public const int DefaultFrames = 600;
        private const int MaxRows = 40;

        [MenuItem("Tools/Perf/Analyze GC In Profile...")]
        public static void AnalyzeFromMenu()
        {
            string path = EditorUtility.OpenFilePanel("Profiler capture", "TestResults/Perf", "raw,data");
            if (string.IsNullOrEmpty(path)) return;
            string report = Analyze(path, DefaultFrames);
            string outPath = Path.ChangeExtension(path, ".gc.txt");
            File.WriteAllText(outPath, report);
            Debug.Log(report);
            EditorUtility.RevealInFinder(outPath);
        }

        /// <summary>Batch mode: -executeMethod FateBastion.Editor.UI.PerfGcAnalyzer.RunFromCommandLine -gcProfile in.raw [-gcFrames 600] [-gcOut out.txt]</summary>
        public static void RunFromCommandLine()
        {
            string[] args = Environment.GetCommandLineArgs();
            string input = Arg(args, "-gcProfile");
            int frames = int.TryParse(Arg(args, "-gcFrames"), NumberStyles.Integer, CultureInfo.InvariantCulture, out int f) && f > 0 ? f : DefaultFrames;
            string output = Arg(args, "-gcOut") ?? (input != null ? Path.ChangeExtension(input, ".gc.txt") : null);
            int code = 0;
            try
            {
                if (input == null || !File.Exists(input)) throw new FileNotFoundException("Missing -gcProfile file", input);
                string report = Analyze(input, frames);
                File.WriteAllText(output, report);
                Debug.Log(report);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                code = 1;
            }

            EditorApplication.Exit(code);
        }

        /// <summary>Loads the capture and returns a text table of GC.Alloc per sample path (bytes and calls per frame).</summary>
        public static string Analyze(string path, int lastFrames)
        {
            ProfilerDriver.ClearAllFrames();
            if (!ProfilerDriver.LoadProfile(path, false)) throw new InvalidOperationException($"Could not load {path}");

            int first = ProfilerDriver.firstFrameIndex;
            int last = ProfilerDriver.lastFrameIndex;
            if (last < 0) throw new InvalidOperationException("The capture has no frames.");
            int start = Math.Max(first, last - lastFrames + 1);

            var rows = new Dictionary<string, Row>();
            var children = new List<int>();
            long total = 0;
            int frames = 0;
            int framesWithGc = 0;
            for (int frame = start; frame <= last; frame++)
            {
                using (HierarchyFrameDataView view = ProfilerDriver.GetHierarchyFrameDataView(frame, 0,
                           HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName, HierarchyFrameDataView.columnGcMemory, false))
                {
                    if (view == null || !view.valid) continue;
                    frames++;
                    long before = total;
                    Walk(view, view.GetRootItemID(), string.Empty, rows, children, ref total);
                    if (total > before) framesWithGc++;
                }
            }

            string counters = RenderCounters(start, last);
            ProfilerDriver.ClearAllFrames();

            var list = new List<KeyValuePair<string, Row>>(rows);
            list.Sort((a, b) => b.Value.Bytes.CompareTo(a.Value.Bytes));

            var sb = new StringBuilder();
            sb.AppendLine($"GC.Alloc in {Path.GetFileName(path)}: frames {start}..{last} ({frames} read, {framesWithGc} with GC)");
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "Total {0:0} B/frame", frames > 0 ? (double)total / frames : 0));
            sb.AppendLine("B/frame\tcalls/frame\tframes\tpath");
            for (int i = 0; i < list.Count && i < MaxRows; i++)
            {
                Row r = list[i].Value;
                sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "{0:0.0}\t{1:0.00}\t{2}\t{3}",
                    (double)r.Bytes / Math.Max(1, frames), (double)r.Calls / Math.Max(1, frames), r.Frames, list[i].Key));
            }

            sb.AppendLine();
            sb.Append(counters);
            return sb.ToString();
        }

        // Render counters of Development players, to see where draw calls come from (shadows, batching, skinning).
        private static readonly string[] RenderCounterNames =
        {
            "Draw Calls Count", "Batches Count", "SetPass Calls Count", "Triangles Count",
            "Shadow Casters Count", "Visible Skinned Meshes Count",
            "Static Batched Draw Calls Count", "Static Batches Count",
            "Dynamic Batched Draw Calls Count", "Dynamic Batches Count",
            "Instanced Batched Draw Calls Count", "Instanced Batches Count",
            "Render Textures Count", "Used Textures Count"
        };

        private static string RenderCounters(int start, int last)
        {
            var sums = new double[RenderCounterNames.Length];
            var ids = new int[RenderCounterNames.Length];
            int frames = 0;
            for (int frame = start; frame <= last; frame++)
            {
                using (RawFrameDataView view = ProfilerDriver.GetRawFrameDataView(frame, 0))
                {
                    if (view == null || !view.valid) continue;
                    if (frames == 0)
                        for (int i = 0; i < ids.Length; i++) ids[i] = view.GetMarkerId(RenderCounterNames[i]);
                    frames++;
                    for (int i = 0; i < ids.Length; i++)
                        if (ids[i] != FrameDataView.invalidMarkerId) sums[i] += view.GetCounterValueAsLong(ids[i]);
                }
            }

            var sb = new StringBuilder();
            sb.AppendLine($"Render counters, average of {frames} frames:");
            for (int i = 0; i < ids.Length; i++)
            {
                string value = ids[i] == FrameDataView.invalidMarkerId ? "n/a"
                    : (sums[i] / Math.Max(1, frames)).ToString("0.0", CultureInfo.InvariantCulture);
                sb.AppendLine($"{RenderCounterNames[i]}\t{value}");
            }

            return sb.ToString();
        }

        private static void Walk(HierarchyFrameDataView view, int id, string parentPath, Dictionary<string, Row> rows,
            List<int> children, ref long total)
        {
            children.Clear();
            view.GetItemChildren(id, children);
            if (children.Count == 0) return;
            int[] ids = children.ToArray();
            foreach (int child in ids)
            {
                float gc = view.GetItemColumnDataAsFloat(child, HierarchyFrameDataView.columnGcMemory);
                if (gc <= 0f) continue;

                string name = view.GetItemName(child);
                string path = parentPath.Length == 0 ? name : parentPath + " / " + name;
                if (name == "GC.Alloc")
                {
                    // The allocation itself: attribute it to the sample that owns it (parent path).
                    var calls = (int)view.GetItemColumnDataAsFloat(child, HierarchyFrameDataView.columnCalls);
                    string key = parentPath.Length == 0 ? "(root)" : parentPath;
                    rows.TryGetValue(key, out Row row);
                    if (row.LastFrame != view.frameIndex) row.Frames++;
                    row.LastFrame = view.frameIndex;
                    row.Bytes += (long)gc;
                    row.Calls += calls;
                    rows[key] = row;
                    total += (long)gc;
                }
                else
                {
                    Walk(view, child, path, rows, children, ref total);
                }
            }
        }

        private static string Arg(string[] args, string key)
        {
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == key) return args[i + 1];
            return null;
        }

        private struct Row
        {
            public long Bytes;
            public int Calls;
            public int Frames;
            public int LastFrame;
        }
    }
}
