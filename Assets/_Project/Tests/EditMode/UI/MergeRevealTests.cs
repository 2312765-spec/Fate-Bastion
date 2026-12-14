using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using FateBastion.Core;
using FateBastion.Editor.UI;
using FateBastion.UI;

namespace FateBastion.Tests.EditMode.UI
{
    /// <summary>Merge reveal (C-12): timeline per rarity, the drawn sprites, the panel in Screen_Collection and its tool.</summary>
    public class MergeRevealTests
    {
        private const string TempFolder = "Assets/_MergeRevealTest";
        private const string SourceFontPath = "Assets/_Project/Art/Fonts/BeVietnamPro/BeVietnamPro-Regular.ttf";
        private const string Panel = LobbyLayoutBuilder.MergeRevealName + "/";
        private const string Stage = Panel + MergeRevealScreen.StagePath + "/";

        private TMP_FontAsset _font;

        [TearDown]
        public void TearDown()
        {
            AssetDatabase.DeleteAsset(TempFolder);
            if (_font != null) Object.DestroyImmediate(_font);
        }

        // ---------- Timeline ----------

        [Test]
        public void Timing_Beats_InOrder()
        {
            var timing = new MergeRevealTiming(Rarity.Rare);
            Assert.Less(MergeRevealTiming.SourceDelay(2) + MergeRevealTiming.SourceAppear, MergeRevealTiming.GatherStart,
                "Thẻ cuối phải hiện xong trước khi gom.");
            Assert.Less(MergeRevealTiming.GatherStart, timing.Fuse);
            Assert.Less(timing.Fuse, timing.Reveal);
            Assert.Less(timing.Reveal, timing.Done);
        }

        [Test]
        public void Timing_Legendary_HoldsBeforeTheFlip()
        {
            var epic = new MergeRevealTiming(Rarity.Epic);
            var legendary = new MergeRevealTiming(Rarity.Legendary);
            Assert.AreEqual(epic.Reveal + MergeRevealTiming.LegendarySuspense, legendary.Reveal, 1e-4f);
            Assert.AreEqual(epic.Fuse, legendary.Fuse, 1e-4f, "Chỉ chờ sau lúc chớp, không làm chậm phần gom.");
        }

        [Test]
        public void Timing_HigherRarity_BiggerMoment()
        {
            var rare = new MergeRevealTiming(Rarity.Rare);
            var epic = new MergeRevealTiming(Rarity.Epic);
            var legendary = new MergeRevealTiming(Rarity.Legendary);

            Assert.AreEqual(0f, rare.PunchStrength, "Rare chỉ lật thẻ, không nảy.");
            Assert.Less(rare.PunchStrength, epic.PunchStrength);
            Assert.Less(epic.PunchStrength, legendary.PunchStrength);
            Assert.Less(rare.FlashScale, epic.FlashScale);
            Assert.Less(epic.FlashScale, legendary.FlashScale);
            Assert.Less(rare.RaysAlpha, epic.RaysAlpha);
            Assert.LessOrEqual(epic.RaysAlpha, legendary.RaysAlpha);
            Assert.LessOrEqual(legendary.RaysTurnSeconds, rare.RaysTurnSeconds);
        }

        [Test]
        public void Timing_WholeReveal_UnderThreeSeconds()
        {
            Assert.Less(new MergeRevealTiming(Rarity.Legendary).Done, 3f, "Ghép nhiều lần liên tiếp không được thấy chậm.");
        }

        // ---------- Sprites ----------

        [Test]
        public void GlowAlpha_FullInCentre_ZeroAtBorder()
        {
            Assert.AreEqual(1f, LobbyLayoutBuilder.GlowAlpha(0f), 1e-4f);
            Assert.AreEqual(0f, LobbyLayoutBuilder.GlowAlpha(1f), 1e-4f);
            Assert.Greater(LobbyLayoutBuilder.GlowAlpha(0.3f), LobbyLayoutBuilder.GlowAlpha(0.7f));
        }

        [Test]
        public void RayAlpha_SpokesAndGaps_FadeBeforeBorder()
        {
            // 16 spokes: one on the +X axis, a gap half a spoke away (360 / 16 / 2 = 11.25 degrees).
            float onSpoke = LobbyLayoutBuilder.RayAlpha(0.5f, 0f, 0.5f);
            float gapAngle = 11.25f * Mathf.Deg2Rad;
            float inGap = LobbyLayoutBuilder.RayAlpha(0.5f * Mathf.Cos(gapAngle), 0.5f * Mathf.Sin(gapAngle), 0.5f);
            Assert.Greater(onSpoke, 0.3f);
            Assert.Less(inGap, 0.05f);
            Assert.AreEqual(0f, LobbyLayoutBuilder.RayAlpha(0.999f, 0f, 0.999f), 0.01f, "Không lộ cạnh vuông của ảnh khi xoay.");
        }

        // ---------- Prefab ----------

        [Test]
        public void CollectionPrefab_HasHiddenRevealOverlay()
        {
            string path = UiBuildKit.GetPrefabPath(LobbyLayoutBuilder.PrefabFolder, LobbyLayoutBuilder.CollectionScreenName);
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                Transform panel = root.transform.Find(LobbyLayoutBuilder.MergeRevealName);
                Assert.IsNotNull(panel, $"{path} chưa có {LobbyLayoutBuilder.MergeRevealName}: chạy Tools > UI > Add Merge Reveal.");
                Assert.IsFalse(panel.gameObject.activeSelf, "Chỉ mở sau khi ghép.");
                var screen = panel.GetComponent<MergeRevealScreen>();
                Assert.IsNotNull(screen);
                Assert.IsTrue(screen.IsOverlay, "Túi vẫn thấy phía sau.");
                Assert.IsTrue(screen.CloseOnCancel, "Esc đóng được.");
                AssertStage(root.transform);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // ---------- Tool ----------

        [Test]
        public void Create_FreshLayout_IncludesRevealAndAddSkipsIt()
        {
            LoadFont();
            Assert.IsTrue(LobbyLayoutBuilder.Create(TempFolder, _font, _font));
            Assert.IsFalse(LobbyLayoutBuilder.AddMergeReveal(TempFolder, _font, _font), "Đã có thì không thêm lần nữa.");

            GameObject root = LoadCollection();
            try
            {
                AssertStage(root.transform);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        [Test]
        public void AddMergeReveal_OldPrefabWithoutPanel_AddsItAndKeepsTheRest()
        {
            LoadFont();
            Assert.IsTrue(LobbyLayoutBuilder.Create(TempFolder, _font, _font));
            string path = UiBuildKit.GetPrefabPath(TempFolder, LobbyLayoutBuilder.CollectionScreenName);
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            Object.DestroyImmediate(root.transform.Find(LobbyLayoutBuilder.MergeRevealName).gameObject);
            new GameObject("Marker").transform.SetParent(root.transform, false); // Stands for B's later edits.
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);

            Assert.IsTrue(LobbyLayoutBuilder.AddMergeReveal(TempFolder, _font, _font));

            root = LoadCollection();
            try
            {
                Assert.IsNotNull(root.transform.Find("Marker"), "Không dựng lại cả màn.");
                Assert.IsNotNull(root.transform.Find("MergePanel/MergeRow_Common/MergeButton"));
                AssertStage(root.transform);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void AssertStage(Transform root)
        {
            for (int i = 1; i <= MergeRevealScreen.SourceCount; i++)
                Assert.IsNotNull(root.Find(Stage + MergeRevealScreen.SourceCardPrefix + i + "/Icon"), $"Thiếu thẻ nguồn {i}.");
            Assert.IsNotNull(root.Find(Stage + "ResultCard/NewBadge"));
            Assert.IsNotNull(root.Find(Panel + "Panel/ResultText").GetComponent<TMP_Text>());
            Assert.IsNotNull(root.Find(Panel + "Panel/Buttons/ContinueButton").GetComponent<Button>());
            Assert.IsNotNull(root.Find(Stage + "SkipArea").GetComponent<Button>(), "Bấm vào sân khấu để bỏ qua.");

            foreach (string effect in new[] { "Rays", "Flash" })
            {
                var image = root.Find(Stage + effect).GetComponent<Image>();
                Assert.IsNotNull(image.sprite, $"{effect} thiếu sprite.");
                Assert.IsFalse(image.raycastTarget, $"{effect} không được chặn click.");
                Assert.AreEqual(0f, image.color.a, 1e-4f, $"{effect} ẩn cho tới lúc ghép.");
            }

            // Draw order: rays behind the cards, the flash over the new card, the skip area on top.
            Transform stage = root.Find(Panel + MergeRevealScreen.StagePath);
            Assert.AreEqual(0, stage.Find("Rays").GetSiblingIndex());
            Assert.Greater(stage.Find("Flash").GetSiblingIndex(), stage.Find("ResultCard").GetSiblingIndex());
            Assert.AreEqual(stage.childCount - 1, stage.Find("SkipArea").GetSiblingIndex());
        }

        private GameObject LoadCollection() =>
            PrefabUtility.LoadPrefabContents(UiBuildKit.GetPrefabPath(TempFolder, LobbyLayoutBuilder.CollectionScreenName));

        private void LoadFont()
        {
            AssetDatabase.DeleteAsset(TempFolder);
            var source = AssetDatabase.LoadAssetAtPath<Font>(SourceFontPath);
            Assume.That(source, Is.Not.Null, $"Thiếu {SourceFontPath}.");
            _font = TMP_FontAsset.CreateFontAsset(source);
        }
    }
}
