using System.Globalization;

namespace FateBastion.UI.World
{
    /// <summary>C-15 benchmark kinds: a fixed-length capture at a high wave, or a long run that checks memory.</summary>
    public enum PerfBenchmarkMode { Fps, Soak }

    /// <summary>
    /// Options of the C-15 benchmark, read from the command line of a Development build
    /// (<c>-perfBenchmark [-perfMode soak] [-perfWave 50] [-perfSpeed 2] [-perfSeconds 30] [-perfLabel x] [-perfNoQuit] [-perfKeepDebug] [-perfHeroes]
    /// [-perfCascades 2] [-perfShadowDistance 35] [-perfNoSsao]</c>)
    /// or from the FB_PERF_BENCHMARK environment variable set by Tools > Perf (same tokens, space separated).
    /// </summary>
    public struct PerfBenchmarkArgs
    {
        public const string Flag = "-perfBenchmark";
        public const string EnvVar = "FB_PERF_BENCHMARK";

        // Technical defaults of the scenario in TRACEABILITY C-15 (not balance numbers): Endless, wave 50, ×2,
        // a 30 s capture once at least 100 enemies (EnemySettings max) are alive, at most 60 s of warm-up.
        public const int DefaultWave = 50;
        public const float DefaultSpeed = 2f;
        public const float DefaultSeconds = 30f;
        public const int DefaultMinEnemies = 100;
        public const float DefaultWarmupSeconds = 60f;
        // Real seconds between reaching the enemy target and the capture (pool growth and first draws settle).
        public const float SettleSeconds = 5f;
        public const int DefaultSoakWaves = 50;
        public const int DefaultSoakCheckpointEvery = 10;

        public PerfBenchmarkMode Mode;
        public int Wave;
        public float Speed;
        public float Seconds;
        public int MinEnemies;
        public float WarmupSeconds;
        public int SoakWaves;
        public int SoakCheckpointEvery;
        public string Label;
        public bool QuitWhenDone;
        /// <summary>Keep the F1 DebugPanel enabled during the capture (by default it is disabled, as in Release).</summary>
        public bool KeepDebugPanel;
        /// <summary>Fps mode: check every hero's skill alone, then capture with all heroes placed (Ultimate pressed when full).</summary>
        public bool Heroes;
        /// <summary>URP what-ifs for the running player only (0 / negative = keep the asset value).</summary>
        public int ShadowCascades;
        public float ShadowDistance;
        public bool DisableSsao;

        public bool HasRenderOverrides => ShadowCascades > 0 || ShadowDistance >= 0f || DisableSsao;

        public static PerfBenchmarkArgs Defaults => new PerfBenchmarkArgs
        {
            Mode = PerfBenchmarkMode.Fps,
            Wave = DefaultWave,
            Speed = DefaultSpeed,
            Seconds = DefaultSeconds,
            MinEnemies = DefaultMinEnemies,
            WarmupSeconds = DefaultWarmupSeconds,
            SoakWaves = DefaultSoakWaves,
            SoakCheckpointEvery = DefaultSoakCheckpointEvery,
            Label = "run",
            ShadowDistance = -1f,
            QuitWhenDone = true
        };

        /// <summary>
        /// True when the benchmark was asked for: <see cref="Flag"/> in <paramref name="commandLine"/>, or a non-empty
        /// <paramref name="envValue"/> (whose tokens are read like extra arguments). Bad values keep their defaults.
        /// </summary>
        public static bool TryParse(string[] commandLine, string envValue, out PerfBenchmarkArgs args)
        {
            args = Defaults;
            bool requested = false;
            if (commandLine != null)
            {
                for (int i = 0; i < commandLine.Length; i++)
                {
                    if (commandLine[i] == Flag) requested = true;
                }

                if (requested) Apply(commandLine, ref args);
            }

            if (!string.IsNullOrWhiteSpace(envValue))
            {
                requested = true;
                Apply(envValue.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries), ref args);
            }

            return requested;
        }

        private static void Apply(string[] tokens, ref PerfBenchmarkArgs a)
        {
            for (int i = 0; i < tokens.Length; i++)
            {
                string key = tokens[i];
                string value = i + 1 < tokens.Length ? tokens[i + 1] : null;
                switch (key)
                {
                    case "-perfMode":
                        if (value == "soak") a.Mode = PerfBenchmarkMode.Soak;
                        else if (value == "fps") a.Mode = PerfBenchmarkMode.Fps;
                        break;
                    case "-perfWave": a.Wave = PositiveInt(value, a.Wave); break;
                    case "-perfSpeed": a.Speed = PositiveFloat(value, a.Speed); break;
                    case "-perfSeconds": a.Seconds = PositiveFloat(value, a.Seconds); break;
                    case "-perfMinEnemies": a.MinEnemies = PositiveInt(value, a.MinEnemies); break;
                    case "-perfSoakWaves": a.SoakWaves = PositiveInt(value, a.SoakWaves); break;
                    case "-perfLabel":
                        if (!string.IsNullOrEmpty(value) && !value.StartsWith("-")) a.Label = value;
                        break;
                    case "-perfNoQuit": a.QuitWhenDone = false; break;
                    case "-perfKeepDebug": a.KeepDebugPanel = true; break;
                    case "-perfCascades":
                        // URP accepts 1 to 4 cascades.
                        int c = PositiveInt(value, 0);
                        if (c >= 1 && c <= 4) a.ShadowCascades = c;
                        break;
                    case "-perfShadowDistance":
                        // 0 is valid here: no shadows at all, as a reference point.
                        if (float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float d) && d >= 0f)
                            a.ShadowDistance = d;
                        break;
                    case "-perfNoSsao": a.DisableSsao = true; break;
                    case "-perfHeroes": a.Heroes = true; break;
                }
            }
        }

        private static int PositiveInt(string s, int fallback) =>
            int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out int v) && v > 0 ? v : fallback;

        private static float PositiveFloat(string s, float fallback) =>
            float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out float v) && v > 0f ? v : fallback;
    }
}
