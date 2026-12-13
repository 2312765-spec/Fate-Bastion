using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using FateBastion.Audio;
using FateBastion.Editor.UI;
using FateBastion.Heroes;
using FateBastion.Player;

namespace FateBastion.Tests.EditMode.S11
{
    /// <summary>Command Aura readability (C-09): range rule, hero glow and the Tools > FX step that wires them.</summary>
    public class AuraReadabilityTests
    {
        private const string TempFolder = "Assets/_AuraReadabilityTest";
        private const string PrefabFolder = TempFolder + "/Prefabs";
        private const string MaterialFolder = TempFolder + "/Materials";
        private const string TextureFolder = TempFolder + "/Textures";

        [TearDown]
        public void TearDown() => AssetDatabase.DeleteAsset(TempFolder);

        [Test]
        public void IsInside_OnTheEdge_Inside() =>
            Assert.IsTrue(AuraRangeMath.IsInside(Vector3.zero, new Vector3(6f, 0f, 0f), 6f));

        [Test]
        public void IsInside_JustBeyond_Outside() =>
            Assert.IsFalse(AuraRangeMath.IsInside(Vector3.zero, new Vector3(4.3f, 0f, 4.3f), 6f));

        [Test]
        public void IsInside_HeightIgnored() =>
            Assert.IsTrue(AuraRangeMath.IsInside(new Vector3(0f, 5f, 0f), new Vector3(3f, -2f, 3f), 6f));

        [Test]
        public void SetLinked_TogglesStateAndEffect()
        {
            var hero = new GameObject("GlowHero");
            try
            {
                var effect = new GameObject("FX").AddComponent<ParticleSystem>();
                effect.transform.SetParent(hero.transform);
                var glow = hero.AddComponent<HeroAuraGlow>();
                glow.Configure(effect);

                glow.SetLinked(true);
                Assert.IsTrue(glow.IsLinked);
                Assert.IsTrue(effect.isEmitting);

                glow.SetLinked(false);
                Assert.IsFalse(glow.IsLinked);
                Assert.IsFalse(effect.isEmitting);
            }
            finally
            {
                Object.DestroyImmediate(hero);
            }
        }

        [Test]
        public void BuildAuraLinked_SecondRun_CreatesNothing()
        {
            Assert.IsTrue(FxPrefabBuilder.BuildAuraLinked(PrefabFolder, MaterialFolder, TextureFolder));
            Assert.IsFalse(FxPrefabBuilder.BuildAuraLinked(PrefabFolder, MaterialFolder, TextureFolder));

            var fx = AssetDatabase.LoadAssetAtPath<ParticleSystem>(
                FxPrefabBuilder.GetPrefabPath(PrefabFolder, FxPrefabBuilder.AuraLinkedName));
            Assert.IsNotNull(fx);
            Assert.IsTrue(fx.main.loop);
            Assert.IsFalse(fx.main.useUnscaledTime, "FX trận chạy theo thời gian có tỉ lệ.");
        }

        [Test]
        public void AddAuraGlow_HeroWithAuraAnchor_AddsStoppedGlowOnce()
        {
            FxPrefabBuilder.BuildAuraLinked(PrefabFolder, MaterialFolder, TextureFolder);
            string heroPath = CreateHeroPrefab(withAnchor: true);

            Assert.IsTrue(FxPrefabBuilder.AddAuraGlow(heroPath, PrefabFolder));
            Assert.IsFalse(FxPrefabBuilder.AddAuraGlow(heroPath, PrefabFolder), "Chạy lần 2 không được thêm nữa.");

            var hero = AssetDatabase.LoadAssetAtPath<GameObject>(heroPath);
            Transform link = hero.transform.Find("Model/AuraAnchor/" + FxPrefabBuilder.AuraLinkObjectName);
            Assert.IsNotNull(link);
            Assert.IsNotNull(link.GetComponent<HeroAuraGlow>());
            foreach (ParticleSystem system in link.GetComponentsInChildren<ParticleSystem>(true))
                Assert.IsFalse(system.main.playOnAwake, $"{system.name} chỉ chạy khi tướng vào Hào quang.");
        }

        [Test]
        public void AddAuraGlow_NoAuraAnchor_ReturnsFalse()
        {
            FxPrefabBuilder.BuildAuraLinked(PrefabFolder, MaterialFolder, TextureFolder);
            string heroPath = CreateHeroPrefab(withAnchor: false);

            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("AuraAnchor"));
            Assert.IsFalse(FxPrefabBuilder.AddAuraGlow(heroPath, PrefabFolder));
        }

        [Test]
        public void MeasureRingPeak_KenneyRing_LineAtSeventyPercent()
        {
            var ring = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/Textures/FX/Kenney/circle_03.png");
            if (ring == null) Assert.Ignore("Kenney circle_03.png chưa có trong project.");

            Assert.AreEqual(0.70f, FxPrefabBuilder.MeasureRingPeak(ring), 0.02f);
        }

        [Test]
        public void FitCommandAuraRing_FreshRing_LineLandsOnRadiusAndSecondRunKeepsIt()
        {
            FxPrefabBuilder.Create(PrefabFolder, MaterialFolder, TextureFolder, FxPrefabBuilder.ProjectileBasePath);
            string path = FxPrefabBuilder.GetPrefabPath(PrefabFolder, FxPrefabBuilder.CommandAuraName);

            Assert.IsTrue(FxPrefabBuilder.FitCommandAuraRing(PrefabFolder));
            Assert.IsTrue(FxPrefabBuilder.FitCommandAuraRing(PrefabFolder));

            var ring = AssetDatabase.LoadAssetAtPath<ParticleSystem>(path);
            Texture texture = ring.GetComponent<ParticleSystemRenderer>().sharedMaterial.GetTexture("_BaseMap");
            float peak = FxPrefabBuilder.MeasureRingPeak(texture);
            // Built for a 1 m radius: the bright line (peak of the half-size) must sit at 1 m.
            Assert.AreEqual(1f, ring.main.startSize.constant * 0.5f * peak, 0.01f);
        }

        [Test]
        public void BuildBeamMaterial_SecondRun_ReturnsSameAsset()
        {
            Material first = FxPrefabBuilder.BuildBeamMaterial(MaterialFolder, TextureFolder);
            Material second = FxPrefabBuilder.BuildBeamMaterial(MaterialFolder, TextureFolder);

            Assert.IsNotNull(first);
            Assert.AreSame(first, second);
        }

        [Test]
        public void AddLightningArcs_EmptyMaterial_AssignsBeamAndAddsComponentOnce()
        {
            AssetDatabase.CreateFolder("Assets", "_AuraReadabilityTest");
            var settings = ScriptableObject.CreateInstance<FxSettings>();
            AssetDatabase.CreateAsset(settings, TempFolder + "/FxSettings.asset");
            Material beam = FxPrefabBuilder.BuildBeamMaterial(MaterialFolder, TextureFolder);
            var audio = new GameObject("_Audio_Test");
            string audioPath = TempFolder + "/_Audio_Test.prefab";
            PrefabUtility.SaveAsPrefabAsset(audio, audioPath);
            Object.DestroyImmediate(audio);

            Assert.IsTrue(FxPrefabBuilder.AddLightningArcs(audioPath, settings, beam));
            Assert.IsTrue(FxPrefabBuilder.AddLightningArcs(audioPath, settings, beam));

            Assert.AreSame(beam, settings.arcMaterial);
            var saved = AssetDatabase.LoadAssetAtPath<GameObject>(audioPath);
            Assert.AreEqual(1, saved.GetComponents<LightningArcFx>().Length);
        }

        private static string CreateHeroPrefab(bool withAnchor)
        {
            if (!AssetDatabase.IsValidFolder(TempFolder)) AssetDatabase.CreateFolder("Assets", "_AuraReadabilityTest");
            var root = new GameObject("Hero_Test");
            var model = new GameObject("Model");
            model.transform.SetParent(root.transform);
            var visual = model.AddComponent<HeroVisual>();
            if (withAnchor)
            {
                var anchor = new GameObject("AuraAnchor");
                anchor.transform.SetParent(model.transform);
                var so = new SerializedObject(visual);
                so.FindProperty("_auraAnchor").objectReferenceValue = anchor.transform;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            string path = TempFolder + "/Hero_Test.prefab";
            LogAssert.ignoreFailingMessages = true; // HeroVisual.OnValidate warns about the fields left empty here.
            PrefabUtility.SaveAsPrefabAsset(root, path);
            LogAssert.ignoreFailingMessages = false;
            Object.DestroyImmediate(root);
            return path;
        }
    }
}
