#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using FateBastion.Enemies;
using FateBastion.Game;
using FateBastion.Heroes;

namespace FateBastion.UI.World
{
    /// <summary>
    /// C-15 fixed benchmark (Editor and Development builds only). Started by <c>-perfBenchmark</c> on the command line
    /// or by Tools > Perf; it is never in a scene. Plays Game in Endless with an invincible Castle and no heroes, so
    /// the enemy count is what the cap allows:
    /// Fps mode jumps to a high wave and captures for a fixed time; Soak mode plays wave 1 onward and samples memory.
    /// Uses only the public debug API of GameManager (B-16) and MatchRequest, so no other system changes.
    /// </summary>
    public sealed class PerfBenchmarkRunner : MonoBehaviour
    {
        // Technical: how long to wait (real seconds) for the Game scene to reach Preparing before giving up.
        private const float SceneTimeout = 60f;

        private PerfBenchmarkArgs _args;
        private PerfProbe _probe;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (!PerfBenchmarkArgs.TryParse(Environment.GetCommandLineArgs(),
                    Environment.GetEnvironmentVariable(PerfBenchmarkArgs.EnvVar), out PerfBenchmarkArgs args))
            {
                return;
            }

            // Consumed: a reload of the domain (next Play in the Editor) must not start it again by itself.
            Environment.SetEnvironmentVariable(PerfBenchmarkArgs.EnvVar, null);

            var go = new GameObject("[PerfBenchmark]");
            DontDestroyOnLoad(go);
            var runner = go.AddComponent<PerfBenchmarkRunner>();
            runner._probe = go.AddComponent<PerfProbe>();
            runner._args = args;
        }

        private IEnumerator Start()
        {
            Debug.Log($"[Perf] Benchmark {_args.Mode} '{_args.Label}' → {PerfProbe.OutputPath}");
            GameManager game = null;
            yield return WaitForMatch(g => game = g);
            if (game == null)
            {
                Finish("no match");
                yield break;
            }

            // ASSUMPTION: Endless is needed for wave 50+; without a lobby request the scene plays its default level,
            // so the same level is relaunched as Endless (GameManager swaps in MatchCatalog.EndlessLevel).
            if (!game.IsEndless)
            {
                GameManager old = game;
                MatchRequest.Set(game.Level, true);
                MatchRequest.Retry();
                game = null;
                // The reload happens next frame: skip the old GameManager until the new scene replaces it.
                yield return WaitForMatch(g => game = g, old);
                if (game == null || !game.IsEndless)
                {
                    Finish("could not start Endless");
                    yield break;
                }
            }

            // Found once at set-up, never per frame (dev tool; GameManager does not expose its EnemyManager).
            var enemies = FindAnyObjectByType<EnemyManager>();
            // The F1 panel is compiled out of Release builds, but in a Development build its OnGUI alone makes IMGUI
            // run (and allocate ~4.7 KB) every frame even while hidden. Disabled so the capture matches what ships;
            // -perfKeepDebug measures it as it is.
            if (!_args.KeepDebugPanel)
            {
                var panel = FindAnyObjectByType<FateBastion.UI.DebugTools.DebugPanel>();
                if (panel != null) panel.enabled = false;

                // Same reason: the Development build's error console is IMGUI and draws every frame once an error
                // has been logged. Release builds have no console.
                Debug.developerConsoleVisible = false;
                Debug.developerConsoleEnabled = false;
            }

            LogImguiBehaviours();
            Debug.Log($"[Perf] Render: {PerfRenderOverrides.Apply(_args)}");

            game.Castle.Invincible = true;
            game.TimeControl.SetSpeed(_args.Speed);

            if (_args.Mode == PerfBenchmarkMode.Fps) yield return RunFps(game, enemies);
            else yield return RunSoak(game);

            Finish(null);
        }

        private IEnumerator RunFps(GameManager game, EnemyManager enemies)
        {
            game.DebugJumpToWave(_args.Wave);
            if (enemies == null)
            {
                Debug.LogError("[Perf] No EnemyManager in the scene.");
                yield break;
            }

            // Without heroes a wave never holds 100 enemies at once (they leave at the Castle), so the field is kept
            // full on top of the wave: first spread along the path, then topped up at the Gate. wave 0 = counted by no
            // wave, so the match flow is not changed.
            var mix = new System.Collections.Generic.List<SpawnGroup>();
            foreach (WaveData w in game.Level.waves)
            {
                if (w == null || w.groups == null) continue;
                foreach (SpawnGroup g in w.groups)
                {
                    if (g?.enemy == null || g.enemy.boss) continue;
                    bool known = false;
                    foreach (SpawnGroup m in mix) known |= m.enemy == g.enemy && m.pathIndex == g.pathIndex;
                    if (!known) mix.Add(g);
                }
            }

            if (mix.Count == 0)
            {
                Debug.LogError("[Perf] The level has no non-boss enemy to spawn.");
                yield break;
            }

            var paths = FindAnyObjectByType<LevelPaths>();
            int spawned = 0;

            void TopUp()
            {
                while (enemies.ActiveEnemies.Count + enemies.QueuedCount < _args.MinEnemies)
                {
                    SpawnGroup g = mix[spawned % mix.Count];
                    float start = 0f;
                    if (spawned < _args.MinEnemies && paths != null)
                    {
                        // Golden-ratio spread: even cover of [0, 95 %] of the path without a pattern.
                        float length = paths.GetPath(g.pathIndex).Length;
                        start = (spawned * 0.618034f % 1f) * length * 0.95f;
                    }

                    enemies.RequestSpawn(g.enemy, g.pathIndex, 0, start);
                    spawned++;
                }
            }

            PerfHeroScenario heroes = null;
            if (_args.Heroes)
            {
                var pool = FindAnyObjectByType<HeroPool>();
                if (pool == null || paths == null)
                {
                    Debug.LogError("[Skill] No HeroPool or LevelPaths in the scene; heroes skipped.");
                }
                else
                {
                    heroes = new PerfHeroScenario(pool, paths.GetPath(0));
                    TopUp();
                    // Solo check with the field full, then everyone on the path for the capture.
                    IEnumerator solo = heroes.RunSolo();
                    while (solo.MoveNext())
                    {
                        TopUp();
                        yield return solo.Current;
                    }

                    heroes.PlaceAll();
                }
            }

            float warmup = _args.WarmupSeconds;
            float settle = PerfBenchmarkArgs.SettleSeconds;
            bool capturing = false;
            while (true)
            {
                TopUp();
                heroes?.TickUltimates();

                if (!capturing)
                {
                    // Warm-up: pools grow here (Instantiate) and first-draw costs (shader upload) pass, then a settle
                    // time so none of that lands in the capture.
                    warmup -= Time.unscaledDeltaTime;
                    if (enemies.ActiveEnemies.Count >= _args.MinEnemies || warmup <= 0f) settle -= Time.unscaledDeltaTime;
                    if (settle <= 0f)
                    {
                        if (warmup <= 0f) Debug.LogWarning($"[Perf] Only {enemies.ActiveEnemies.Count} enemies after warm-up.");
                        _probe.Begin($"{_args.Label} fps w{_args.Wave} x{_args.Speed:0.#}{(heroes != null ? " heroes" : string.Empty)}",
                            _args.Seconds, enemies);
                        heroes?.BeginCount();
                        capturing = true;
                    }
                }
                else if (!_probe.IsCapturing) break;

                yield return null;
            }

            if (heroes != null)
            {
                int hits = heroes.EndCount();
                Debug.Log($"[Skill] Capture: {heroes.Placed.Count} heroes, {hits} hits, Ultimate {heroes.UltimatesActivated} cast / " +
                          $"{heroes.UltimateAttempts} presses with full rage; solo failures {heroes.Failures}.");
                if (heroes.UltimatesActivated == 0) Debug.LogError("[Skill] No Ultimate was cast during the capture.");
                heroes.ReleaseAll();
            }
        }

        private IEnumerator RunSoak(GameManager game)
        {
            _probe.SampleMemory($"{_args.Label} soak start");
            int next = _args.SoakCheckpointEvery;
            while (game != null && game.Flow != null && game.Flow.IsPlaying && game.Flow.WavesCleared < _args.SoakWaves)
            {
                if (game.CanSkip) game.ConfirmSkip();   // no waiting between waves: the same as pressing N (+50 gold only)
                if (game.Flow.WavesCleared >= next)
                {
                    _probe.SampleMemory($"{_args.Label} soak w{game.Flow.WavesCleared}");
                    next += _args.SoakCheckpointEvery;
                }

                yield return null;
            }

            // The loop ends as soon as the last wave is cleared, before its checkpoint: take the final sample here.
            if (game == null || game.Flow == null)
            {
                Debug.LogError("[Perf] Soak: the match was lost before the last wave.");
                yield break;
            }

            _probe.SampleMemory($"{_args.Label} soak end w{game.Flow.WavesCleared}");
        }

        private static IEnumerator WaitForMatch(Action<GameManager> found, GameManager ignore = null)
        {
            if (GameManager.Instance == null && SceneManager.GetActiveScene().name != MatchRequest.GameScene)
            {
                SceneManager.LoadScene(MatchRequest.GameScene);
            }

            float t = SceneTimeout;
            while (t > 0f)
            {
                GameManager g = GameManager.Instance;
                if (g != null && g != ignore && g.Flow != null && g.Flow.IsPlaying)
                {
                    found(g);
                    yield break;
                }

                t -= Time.unscaledDeltaTime;
                yield return null;
            }
        }

        /// <summary>
        /// Logs every enabled behaviour that declares OnGUI: any one of them makes IMGUI run (and allocate) every
        /// frame, even when it draws nothing. Set-up only; reflection is fine here.
        /// </summary>
        private static void LogImguiBehaviours()
        {
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
            int found = 0;
            foreach (MonoBehaviour b in FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (!b.isActiveAndEnabled) continue;
                for (Type t = b.GetType(); t != null && t != typeof(MonoBehaviour); t = t.BaseType)
                {
                    if (t.GetMethod("OnGUI", flags | System.Reflection.BindingFlags.DeclaredOnly) == null) continue;
                    Debug.LogWarning($"[Perf] OnGUI active: {b.GetType().FullName} on '{b.gameObject.name}'");
                    found++;
                    break;
                }
            }

            Debug.Log($"[Perf] {found} active behaviour(s) with OnGUI.");
        }

        private void Finish(string error)
        {
            if (error != null) Debug.LogError($"[Perf] Benchmark stopped: {error}.");
            else Debug.Log($"[Perf] Benchmark done → {PerfProbe.OutputPath}");

            if (_args.QuitWhenDone)
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.ExitPlaymode();
#else
                Application.Quit(error == null ? 0 : 1);
#endif
            }

            Destroy(gameObject);
        }
    }
}
#endif
