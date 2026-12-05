using NUnit.Framework;
using FateBastion.UI.World;

namespace FateBastion.Tests.EditMode.UI
{
    /// <summary>Pure maths and argument parsing of the C-15 benchmark (PerfStats, PerfReport, PerfBenchmarkArgs).</summary>
    public class PerfStatsTests
    {
        [Test]
        public void Build_SteadyTenMsFrames_Reports100Fps()
        {
            var stats = new PerfStats(100);
            for (int i = 0; i < 50; i++) stats.AddFrame(10f, 0, 200, 150, 40, 300000, 100);

            PerfReport r = stats.Build("t", 0, 0);

            Assert.AreEqual(50, r.Frames);
            Assert.AreEqual(100f, r.AvgFps, 0.01f);
            Assert.AreEqual(100f, r.Low1PctFps, 0.01f);
            Assert.AreEqual(200f, r.AvgDrawCalls, 0.01f);
            Assert.AreEqual(100, r.MinEnemies);
        }

        [Test]
        public void LowPercentFps_OneSlowFrameInHundred_UsesTheSlowFrame()
        {
            var stats = new PerfStats(100);
            for (int i = 0; i < 99; i++) stats.AddFrame(10f, 0, 0, 0, 0, 0, 0);
            stats.AddFrame(50f, 0, 0, 0, 0, 0, 0);

            Assert.AreEqual(20f, stats.LowPercentFps(0.01f), 0.01f);
        }

        [Test]
        public void Build_GcAllocOnSomeFrames_CountsFramesAndMax()
        {
            var stats = new PerfStats(10);
            stats.AddFrame(16f, 0, 0, 0, 0, 0, 0);
            stats.AddFrame(16f, 400, 0, 0, 0, 0, 0);
            stats.AddFrame(16f, 200, 0, 0, 0, 0, 0);

            PerfReport r = stats.Build("t", 0, 0);

            Assert.AreEqual(2, r.FramesWithGcAlloc);
            Assert.AreEqual(400, r.MaxGcAllocBytes);
            Assert.AreEqual(200f, r.AvgGcAllocBytes, 0.01f);
        }

        [Test]
        public void AddFrame_BufferFull_IgnoresExtraFrames()
        {
            var stats = new PerfStats(2);
            stats.AddFrame(10f, 0, 0, 0, 0, 0, 0);
            stats.AddFrame(10f, 0, 0, 0, 0, 0, 0);
            stats.AddFrame(1000f, 0, 0, 0, 0, 0, 0);

            Assert.IsTrue(stats.IsFull);
            Assert.AreEqual(100f, stats.Build("t", 0, 0).AvgFps, 0.01f);
        }

        [Test]
        public void Build_NoFrames_ZeroFpsWithMemory()
        {
            PerfReport r = new PerfStats(4).Build("mem", 1024L * 1024L * 300L, 0);

            Assert.AreEqual(0, r.Frames);
            Assert.AreEqual(0f, r.AvgFps);
            StringAssert.Contains(",300.0,", r.ToCsvRow());
        }

        [Test]
        public void ToCsvRow_SameColumnCountAsHeader_AndQuotesComma()
        {
            var r = new PerfReport { Label = "a,b" };
            string row = r.ToCsvRow();

            StringAssert.StartsWith("\"a,b\",", row);
            Assert.AreEqual(PerfReport.CsvHeader.Split(',').Length, row.Replace("\"a,b\"", "x").Split(',').Length);
        }

        [Test]
        public void TryParse_NoFlagNoEnv_NotRequested()
        {
            Assert.IsFalse(PerfBenchmarkArgs.TryParse(new[] { "game.exe", "-perfWave", "10" }, null, out _));
        }

        [Test]
        public void TryParse_FlagOnly_UsesDefaults()
        {
            Assert.IsTrue(PerfBenchmarkArgs.TryParse(new[] { "game.exe", PerfBenchmarkArgs.Flag }, null, out var a));

            Assert.AreEqual(PerfBenchmarkMode.Fps, a.Mode);
            Assert.AreEqual(PerfBenchmarkArgs.DefaultWave, a.Wave);
            Assert.AreEqual(PerfBenchmarkArgs.DefaultSpeed, a.Speed);
            Assert.IsTrue(a.QuitWhenDone);
            Assert.IsFalse(a.KeepDebugPanel);
        }

        [Test]
        public void TryParse_NoRenderFlags_KeepsAssetSettings()
        {
            Assert.IsTrue(PerfBenchmarkArgs.TryParse(new[] { "game.exe", PerfBenchmarkArgs.Flag }, null, out var a));

            Assert.IsFalse(a.HasRenderOverrides);
        }

        [Test]
        public void TryParse_RenderFlags_SetOverrides()
        {
            Assert.IsTrue(PerfBenchmarkArgs.TryParse(new[] { "game.exe", PerfBenchmarkArgs.Flag,
                "-perfCascades", "2", "-perfShadowDistance", "0", "-perfNoSsao" }, null, out var a));

            Assert.AreEqual(2, a.ShadowCascades);
            Assert.AreEqual(0f, a.ShadowDistance);
            Assert.IsTrue(a.DisableSsao);
            Assert.IsTrue(a.HasRenderOverrides);
        }

        [TestCase("5")]
        [TestCase("0")]
        [TestCase("x")]
        public void TryParse_BadCascades_KeepsAsset(string value)
        {
            PerfBenchmarkArgs.TryParse(new[] { "game.exe", PerfBenchmarkArgs.Flag, "-perfCascades", value }, null, out var a);

            Assert.AreEqual(0, a.ShadowCascades);
            Assert.IsFalse(a.HasRenderOverrides);
        }

        [Test]
        public void TryParse_KeepDebugFlag_KeepsDebugPanel()
        {
            Assert.IsTrue(PerfBenchmarkArgs.TryParse(new[] { "game.exe", PerfBenchmarkArgs.Flag, "-perfKeepDebug" }, null, out var a));

            Assert.IsTrue(a.KeepDebugPanel);
        }

        [Test]
        public void TryParse_HeroesFlag_PlacesHeroes()
        {
            Assert.IsTrue(PerfBenchmarkArgs.TryParse(new[] { "game.exe", PerfBenchmarkArgs.Flag }, "-perfHeroes", out var a));

            Assert.IsTrue(a.Heroes);
        }

        [Test]
        public void TryParse_EnvTokens_OverrideDefaults()
        {
            Assert.IsTrue(PerfBenchmarkArgs.TryParse(new[] { "Unity.exe" },
                "-perfMode soak -perfSoakWaves 20 -perfLabel before -perfNoQuit", out var a));

            Assert.AreEqual(PerfBenchmarkMode.Soak, a.Mode);
            Assert.AreEqual(20, a.SoakWaves);
            Assert.AreEqual("before", a.Label);
            Assert.IsFalse(a.QuitWhenDone);
        }

        [TestCase("-5")]
        [TestCase("abc")]
        [TestCase("-perfLabel")]
        public void TryParse_BadWave_KeepsDefault(string value)
        {
            PerfBenchmarkArgs.TryParse(new[] { PerfBenchmarkArgs.Flag, "-perfWave", value }, null, out var a);

            Assert.AreEqual(PerfBenchmarkArgs.DefaultWave, a.Wave);
        }
    }
}
