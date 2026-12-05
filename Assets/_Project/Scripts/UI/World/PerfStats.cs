using System;

namespace FateBastion.UI.World
{
    /// <summary>
    /// Pure accumulator of per-frame performance samples for C-15 (no Unity calls, EditMode tested). Buffers are
    /// allocated once in the constructor, so <see cref="AddFrame"/> never allocates; only <see cref="Build"/> does.
    /// </summary>
    public sealed class PerfStats
    {
        private readonly float[] _frameMs;
        private readonly float[] _sorted;
        private int _count;
        private double _sumMs;
        private float _maxMs;
        private long _sumGc, _maxGc, _framesWithGc;
        private long _sumDraw, _sumBatches, _sumSetPass, _sumTris;
        private long _sumEnemies;
        private int _minEnemies = int.MaxValue, _maxEnemies;

        public PerfStats(int capacity)
        {
            if (capacity <= 0) throw new ArgumentOutOfRangeException(nameof(capacity));
            _frameMs = new float[capacity];
            _sorted = new float[capacity];
        }

        public int Count => _count;
        public bool IsFull => _count == _frameMs.Length;

        public void Clear()
        {
            _count = 0;
            _sumMs = 0;
            _maxMs = 0f;
            _sumGc = _maxGc = _framesWithGc = 0;
            _sumDraw = _sumBatches = _sumSetPass = _sumTris = 0;
            _sumEnemies = 0;
            _minEnemies = int.MaxValue;
            _maxEnemies = 0;
        }

        /// <summary>One frame. Ignored once the buffer is full (the probe stops on time before that).</summary>
        public void AddFrame(float frameMs, long gcAllocBytes, long drawCalls, long batches, long setPassCalls,
            long triangles, int enemies)
        {
            if (IsFull) return;

            _frameMs[_count++] = frameMs;
            _sumMs += frameMs;
            if (frameMs > _maxMs) _maxMs = frameMs;

            _sumGc += gcAllocBytes;
            if (gcAllocBytes > _maxGc) _maxGc = gcAllocBytes;
            if (gcAllocBytes > 0) _framesWithGc++;

            _sumDraw += drawCalls;
            _sumBatches += batches;
            _sumSetPass += setPassCalls;
            _sumTris += triangles;

            _sumEnemies += enemies;
            if (enemies < _minEnemies) _minEnemies = enemies;
            if (enemies > _maxEnemies) _maxEnemies = enemies;
        }

        /// <summary>Summary of the frames so far; memory values are sampled by the caller at the end.</summary>
        public PerfReport Build(string label, long totalUsedMemory, long gcUsedMemory)
        {
            var r = new PerfReport { Label = label, Frames = _count, TotalUsedMemoryBytes = totalUsedMemory, GcUsedMemoryBytes = gcUsedMemory };
            if (_count == 0) return r;

            double avgMs = _sumMs / _count;
            r.AvgFrameMs = (float)avgMs;
            r.MaxFrameMs = _maxMs;
            r.AvgFps = avgMs > 0 ? (float)(1000.0 / avgMs) : 0f;
            r.Low1PctFps = LowPercentFps(0.01f);

            r.AvgGcAllocBytes = (float)_sumGc / _count;
            r.MaxGcAllocBytes = _maxGc;
            r.FramesWithGcAlloc = _framesWithGc;

            r.AvgDrawCalls = (float)_sumDraw / _count;
            r.AvgBatches = (float)_sumBatches / _count;
            r.AvgSetPassCalls = (float)_sumSetPass / _count;
            r.AvgTriangles = (float)_sumTris / _count;

            r.AvgEnemies = (float)_sumEnemies / _count;
            r.MinEnemies = _minEnemies;
            r.MaxEnemies = _maxEnemies;
            return r;
        }

        /// <summary>FPS of the slowest <paramref name="fraction"/> of frames (mean of their frame times), at least one frame.</summary>
        public float LowPercentFps(float fraction)
        {
            if (_count == 0) return 0f;
            Array.Copy(_frameMs, _sorted, _count);
            Array.Sort(_sorted, 0, _count);

            int n = Math.Max(1, (int)Math.Floor(_count * fraction));
            double sum = 0;
            for (int i = _count - n; i < _count; i++) sum += _sorted[i];
            double avg = sum / n;
            return avg > 0 ? (float)(1000.0 / avg) : 0f;
        }
    }
}
