using System.IO;
using UnityEditor;
using UnityEngine;
using FateBastion.Audio;
using FateBastion.Editor.Import;
using FateBastion.Heroes;
using FateBastion.Player;

namespace FateBastion.Editor.UI
{
    // C-09 part 3, readability: the Command Aura ring lights up while a hero is inside and that hero glows at its feet;
    // lightning bounces draw a bolt between enemies. (Enemy status tint needs no asset: WorldUiSettings + HitFlash.)
    public static partial class FxPrefabBuilder
    {
        public const string AuraLinkedName = "FX_AuraLinked";
        public const string AuraLinkObjectName = "AuraLink";
        public const string BeamMaterialName = "M_FX_Beam_Add";
        public const string HeroPrefabFolder = "Assets/_Project/Prefabs/Heroes";

        [MenuItem("Tools/FX/10. Add Aura Readability")]
        public static void AddReadabilityFromMenu()
        {
            AddReadability(PrefabFolder, MaterialFolder, TextureFolder, HeroPrefabFolder, PlayerPrefabPath,
                AudioPrefabPath, SettingsPath, AuraSettingsPath);
        }

        /// <summary>
        /// Builds FX_AuraLinked and the bolt material if missing, nests a HeroAuraGlow in every hero prefab of
        /// <paramref name="heroFolder"/> (base prefab skipped), adds CommandAuraView to the Summoner and LightningArcFx to
        /// _Audio. Safe to re-run: nothing is added twice. Returns how many hero prefabs got the glow.
        /// </summary>
        public static int AddReadability(string prefabFolder, string materialFolder, string textureFolder, string heroFolder,
            string playerPrefabPath, string audioPrefabPath, string settingsPath, string auraSettingsPath)
        {
            BuildAuraLinked(prefabFolder, materialFolder, textureFolder);
            FitCommandAuraRing(prefabFolder);
            Material beam = BuildBeamMaterial(materialFolder, textureFolder);

            int heroes = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { heroFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileNameWithoutExtension(path) == "Hero_Base") continue;
                if (AddAuraGlow(path, prefabFolder)) heroes++;
            }

            AddAuraView(playerPrefabPath, auraSettingsPath);

            var settings = AssetDatabase.LoadAssetAtPath<FxSettings>(settingsPath);
            if (settings == null) Debug.LogError($"[FX] {settingsPath} not found; run '2. Create FxSettings' first. Arcs not added.");
            else AddLightningArcs(audioPrefabPath, settings, beam);

            AssetDatabase.SaveAssets();
            Debug.Log($"[FX] Aura readability: glow added to {heroes} hero prefab(s).");
            return heroes;
        }

        /// <summary>
        /// Sizes FX_CommandAura so its bright line sits exactly on the aura radius. The ring texture draws its line
        /// inside the quad (Kenney circle_03: at 70% of the half-width), so a quad as wide as the aura showed the ring
        /// at about 4.2 m while heroes were buffed out to 6 m. The prefab is built for a 1 m radius; Player scales it.
        /// Returns false when the prefab or its ring texture cannot be read.
        /// </summary>
        public static bool FitCommandAuraRing(string prefabFolder)
        {
            string path = GetPrefabPath(prefabFolder, CommandAuraName);
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
            {
                Debug.LogError($"[FX] {path} not found; ring not resized.");
                return false;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var system = root.GetComponent<ParticleSystem>();
                var renderer = root.GetComponent<ParticleSystemRenderer>();
                Texture texture = renderer != null && renderer.sharedMaterial != null
                    ? renderer.sharedMaterial.GetTexture("_BaseMap")
                    : null;
                float peak = MeasureRingPeak(texture);
                if (system == null || peak <= 0.1f)
                {
                    Debug.LogError($"[FX] Cannot read the ring line of {path}; ring not resized.");
                    return false;
                }

                // Diameter of a 1 m ring whose line is at 'peak' of the quad's half-width.
                float size = 2f / peak;
                ParticleSystem.MainModule main = system.main;
                if (Mathf.Abs(main.startSize.constant - size) < 0.001f) return true;

                main.startSize = size;
                PrefabUtility.SaveAsPrefabAsset(root, path);
                Debug.Log($"[FX] {CommandAuraName} ring line at {peak:P0} of the texture; particle size set to {size:0.###} m.");
                return true;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        /// <summary>
        /// Where the ring line is, as a fraction of the half-width (0..1): the brightest pixel on the middle row, right
        /// of centre. Reads the PNG from disk, so the texture does not need Read/Write enabled. 0 when unreadable.
        /// </summary>
        public static float MeasureRingPeak(Texture texture)
        {
            string assetPath = texture != null ? AssetDatabase.GetAssetPath(texture) : null;
            if (string.IsNullOrEmpty(assetPath)) return 0f;
            string file = Path.Combine(Directory.GetParent(Application.dataPath).FullName, assetPath);
            if (!File.Exists(file)) return 0f;

            var copy = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!copy.LoadImage(File.ReadAllBytes(file))) return 0f;
                int half = copy.width / 2;
                int row = copy.height / 2;
                int best = -1;
                float bestAlpha = 0f;
                for (int x = half; x < copy.width; x++)
                {
                    float alpha = copy.GetPixel(x, row).a;
                    if (alpha > bestAlpha)
                    {
                        bestAlpha = alpha;
                        best = x;
                    }
                }

                return best < 0 ? 0f : (best + 0.5f - half) / half;
            }
            finally
            {
                Object.DestroyImmediate(copy);
            }
        }

        /// <summary>Creates FX_AuraLinked (gold pulse ring + rising motes, about 1.4 m across) if it is missing.</summary>
        public static bool BuildAuraLinked(string prefabFolder, string materialFolder, string textureFolder)
        {
            if (Shader.Find(ParticleShader) == null)
            {
                Debug.LogError($"[FX] Shader '{ParticleShader}' not found; is URP installed?");
                return false;
            }

            AssetFolderUtility.EnsureFolder(prefabFolder);
            AssetFolderUtility.EnsureFolder(materialFolder);
            AssetFolderUtility.EnsureFolder(textureFolder);
            var materials = new MaterialCache(materialFolder, textureFolder);
            var gold = new Color(1f, 0.82f, 0.3f, 0.6f);
            return SaveLayers(prefabFolder, AuraLinkedName, materials, new[]
            {
                new Layer
                {
                    Name = AuraLinkedName, Texture = FxTexture.Ring, Additive = true, Loop = true, Duration = 1.2f,
                    Lifetime = new Vector2(1.2f, 1.2f), Size = new Vector2(1.4f, 1.4f), Color = gold, Rate = 1.5f,
                    Render = RenderKind.Flat, Curve = SizeCurve.Pulse, MaxParticles = 3,
                    Offset = new Vector3(0f, GroundLift, 0f)
                },
                new Layer
                {
                    Name = "Motes", Texture = FxTexture.Glow, Additive = true, Loop = true, Duration = 1f,
                    Lifetime = new Vector2(0.7f, 1.1f), Size = new Vector2(0.08f, 0.14f),
                    Color = new Color(1f, 0.85f, 0.35f, 0.9f), Rate = 14f, Shape = ShapeKind.DiscUp, ShapeRadius = 0.45f,
                    Velocity = new Vector3(0f, 1.2f, 0f), Curve = SizeCurve.Shrink, MaxParticles = 24
                }
            }) == 1;
        }

        /// <summary>Additive line material for the lightning bolt: a soft band across the line, solid along it.</summary>
        public static Material BuildBeamMaterial(string materialFolder, string textureFolder)
        {
            string path = materialFolder + "/" + BeamMaterialName + ".mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;
            if (Shader.Find(ParticleShader) == null) return null;

            AssetFolderUtility.EnsureFolder(materialFolder);
            AssetFolderUtility.EnsureFolder(textureFolder);
            // LineRenderer UVs: x runs along the line, y across it; bright core, soft edges.
            Texture2D texture = WriteTexture(textureFolder + "/FX_SoftBeam.png", p =>
            {
                float across = Mathf.Clamp01(1f - Mathf.Abs(p.y));
                return across * across;
            });
            Material material = MaterialCache.BuildMaterial(BeamMaterialName, texture, additive: true);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        /// <summary>
        /// Adds AuraLink (HeroAuraGlow + FX_AuraLinked, stopped) under HeroVisual.AuraAnchor of one hero prefab. False
        /// when it has no AuraAnchor or already has the glow.
        /// </summary>
        public static bool AddAuraGlow(string heroPrefabPath, string prefabFolder)
        {
            var fx = AssetDatabase.LoadAssetAtPath<ParticleSystem>(GetPrefabPath(prefabFolder, AuraLinkedName));
            if (fx == null)
            {
                Debug.LogError($"[FX] {AuraLinkedName} not found; {heroPrefabPath} not changed.");
                return false;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(heroPrefabPath);
            try
            {
                var visual = root.GetComponentInChildren<HeroVisual>(true);
                if (visual == null || visual.AuraAnchor == null)
                {
                    Debug.LogError($"[FX] {heroPrefabPath} has no HeroVisual with AuraAnchor; run Tools > Validate Hero Prefabs.");
                    return false;
                }

                if (root.GetComponentInChildren<HeroAuraGlow>(true) != null) return false;

                var link = new GameObject(AuraLinkObjectName);
                link.transform.SetParent(visual.AuraAnchor, false);
                var instance = (ParticleSystem)PrefabUtility.InstantiatePrefab(fx, link.transform);
                SetPlayOnAwake(instance, false);
                link.AddComponent<HeroAuraGlow>().Configure(instance);

                PrefabUtility.SaveAsPrefabAsset(root, heroPrefabPath);
                return true;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        /// <summary>Adds CommandAuraView to the Summoner (once) and points it at the settings, CommandAura and ring.</summary>
        public static bool AddAuraView(string playerPrefabPath, string auraSettingsPath)
        {
            var auraSettings = AssetDatabase.LoadAssetAtPath<CommandAuraSettings>(auraSettingsPath);
            if (auraSettings == null)
            {
                Debug.LogError($"[FX] {auraSettingsPath} not found; CommandAuraView not added.");
                return false;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(playerPrefabPath);
            try
            {
                Transform summoner = FindChild(root.transform, SummonerName);
                Transform ring = summoner != null ? summoner.Find(CommandAuraName) : null;
                if (ring == null)
                {
                    Debug.LogError($"[FX] {playerPrefabPath} has no {SummonerName}/{CommandAuraName}; run '3. Add Command Aura Ring' first.");
                    return false;
                }

                var view = summoner.TryGetComponent(out CommandAuraView existing)
                    ? existing
                    : summoner.gameObject.AddComponent<CommandAuraView>();
                view.Configure(auraSettings, summoner.GetComponent<CommandAura>(), ring.gameObject);
                EditorUtility.SetDirty(view);
                PrefabUtility.SaveAsPrefabAsset(root, playerPrefabPath);
                return true;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        /// <summary>Adds LightningArcFx to the _Audio prefab (once) and sets the bolt material in FxSettings if empty.</summary>
        public static bool AddLightningArcs(string audioPrefabPath, FxSettings settings, Material beam)
        {
            if (settings.arcMaterial == null && beam != null)
            {
                settings.arcMaterial = beam;
                EditorUtility.SetDirty(settings);
            }

            if (AssetDatabase.LoadAssetAtPath<GameObject>(audioPrefabPath) == null)
            {
                Debug.LogError($"[FX] {audioPrefabPath} not found; LightningArcFx not added.");
                return false;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(audioPrefabPath);
            try
            {
                var arcs = root.TryGetComponent(out LightningArcFx existing) ? existing : root.AddComponent<LightningArcFx>();
                var so = new SerializedObject(arcs);
                so.FindProperty("_settings").objectReferenceValue = settings;
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, audioPrefabPath);
                return true;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void SetPlayOnAwake(ParticleSystem system, bool value)
        {
            foreach (ParticleSystem child in system.GetComponentsInChildren<ParticleSystem>(true))
            {
                ParticleSystem.MainModule main = child.main;
                main.playOnAwake = value;
            }
        }
    }
}
