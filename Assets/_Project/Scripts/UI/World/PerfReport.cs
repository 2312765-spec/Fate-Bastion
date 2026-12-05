using System.Globalization;
using System.Text;

namespace FateBastion.UI.World
{
    /// <summary>One C-15 measurement (a 30 s capture or a soak checkpoint), written as one CSV row.</summary>
    public struct PerfReport
    {
        public string Label;
        public int Frames;
        public float AvgFps, Low1PctFps, AvgFrameMs, MaxFrameMs;
        public float AvgGcAllocBytes;
        public long MaxGcAllocBytes, FramesWithGcAlloc;
        public float AvgDrawCalls, AvgBatches, AvgSetPassCalls, AvgTriangles;
        public float AvgEnemies;
        public int MinEnemies, MaxEnemies;
        public long TotalUsedMemoryBytes, GcUsedMemoryBytes;

        public const string CsvHeader =
            "label,frames,avg_fps,low1pct_fps,avg_frame_ms,max_frame_ms,avg_gc_alloc_b,max_gc_alloc_b,frames_with_gc," +
            "avg_draw_calls,avg_batches,avg_setpass,avg_triangles,avg_enemies,min_enemies,max_enemies,total_used_mb,gc_used_mb";

        private const float BytesPerMb = 1024f * 1024f;

        public string ToCsvRow()
        {
            CultureInfo c = CultureInfo.InvariantCulture;
            var sb = new StringBuilder(256);
            sb.Append(Quote(Label)).Append(',')
              .Append(Frames.ToString(c)).Append(',')
              .Append(AvgFps.ToString("0.0", c)).Append(',')
              .Append(Low1PctFps.ToString("0.0", c)).Append(',')
              .Append(AvgFrameMs.ToString("0.00", c)).Append(',')
              .Append(MaxFrameMs.ToString("0.00", c)).Append(',')
              .Append(AvgGcAllocBytes.ToString("0", c)).Append(',')
              .Append(MaxGcAllocBytes.ToString(c)).Append(',')
              .Append(FramesWithGcAlloc.ToString(c)).Append(',')
              .Append(AvgDrawCalls.ToString("0", c)).Append(',')
              .Append(AvgBatches.ToString("0", c)).Append(',')
              .Append(AvgSetPassCalls.ToString("0", c)).Append(',')
              .Append(AvgTriangles.ToString("0", c)).Append(',')
              .Append(AvgEnemies.ToString("0.0", c)).Append(',')
              .Append(MinEnemies.ToString(c)).Append(',')
              .Append(MaxEnemies.ToString(c)).Append(',')
              .Append((TotalUsedMemoryBytes / BytesPerMb).ToString("0.0", c)).Append(',')
              .Append((GcUsedMemoryBytes / BytesPerMb).ToString("0.0", c));
            return sb.ToString();
        }

        private static string Quote(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.IndexOfAny(new[] { ',', '"', '\n' }) < 0 ? s : "\"" + s.Replace("\"", "\"\"") + "\"";
        }
    }
}
