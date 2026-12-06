using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using FateBastion.Editor.UI;

namespace FateBastion.Tests.EditMode.UI
{
    /// <summary>Tools > UI > Apply UI Skin: node classification, text recolouring and the skinned prefabs.</summary>
    public class UiSkinRulesTests
    {
        private static readonly SkinPalette Palette = new SkinPalette
        {
            PanelText = Color.red, PanelMuted = Color.magenta, ButtonText = Color.yellow,
            PrimaryButtonText = Color.white, WorldText = Color.cyan, WorldMuted = Color.blue,
        };

        [Test]
        public void ClassifyImage_FrameTargetOfLayoutButton_ReturnsButtonFace()
        {
            var c = new ImageContext { Name = "Frame", IsButtonFace = true, ParentIsButtonFace = true };
            Assert.AreEqual(ImageRole.ButtonFace, UiSkinRules.ClassifyImage(c));
        }

        [Test]
        public void ClassifyImage_BackgroundUnderLayoutButton_ReturnsButtonFill()
        {
            var c = new ImageContext { Name = "Background", ParentIsButtonFace = true, HasFrameSibling = true };
            Assert.AreEqual(ImageRole.ButtonFill, UiSkinRules.ClassifyImage(c));
        }

        [Test]
        public void ClassifyImage_BackgroundNextToFrame_ReturnsPanelFill()
        {
            var c = new ImageContext { Name = "Background", HasFrameSibling = true };
            Assert.AreEqual(ImageRole.PanelFill, UiSkinRules.ClassifyImage(c));
        }

        [Test]
        public void ClassifyImage_BackgroundWithoutFrame_ReturnsSoloPanel()
        {
            Assert.AreEqual(ImageRole.SoloPanel, UiSkinRules.ClassifyImage(new ImageContext { Name = "Background", ParentName = "TopBar" }));
        }

        [Test]
        public void ClassifyImage_BackgroundUnderCanvas_ReturnsScreenBackground()
        {
            Assert.AreEqual(ImageRole.ScreenBackground, UiSkinRules.ClassifyImage(new ImageContext { Name = "Background", ParentIsCanvas = true }));
        }

        [Test]
        public void ClassifyImage_RarityFrameThatIsButtonTarget_ReturnsRarityFrame()
        {
            // DeckSlot: the rarity rim is the click target, but it must keep B's rarity tint, not get a button sprite.
            var c = new ImageContext { Name = "RarityFrame", IsButtonFace = true };
            Assert.AreEqual(ImageRole.RarityFrame, UiSkinRules.ClassifyImage(c));
        }

        [Test]
        public void ClassifyImage_BarPieces_ReturnBarRoles()
        {
            Assert.AreEqual(ImageRole.BarFrame, UiSkinRules.ClassifyImage(new ImageContext { Name = "Frame", ParentIsBar = true }));
            Assert.AreEqual(ImageRole.BarTrack, UiSkinRules.ClassifyImage(new ImageContext { Name = "Track", ParentIsBar = true }));
            Assert.AreEqual(ImageRole.BarTrack, UiSkinRules.ClassifyImage(new ImageContext { Name = "Background", ParentName = "Slider" }));
        }

        [Test]
        public void ClassifyImage_FilledImage_ReturnsNone()
        {
            Assert.AreEqual(ImageRole.None, UiSkinRules.ClassifyImage(new ImageContext { Name = "Fill", IsFilled = true, ParentIsBar = true }));
        }

        [Test]
        public void ClassifyImage_UnknownNode_ReturnsNone()
        {
            Assert.AreEqual(ImageRole.None, UiSkinRules.ClassifyImage(new ImageContext { Name = "Icon" }));
            Assert.AreEqual(ImageRole.None, UiSkinRules.ClassifyImage(new ImageContext { Name = "Blocker" }));
        }

        [Test]
        public void IsPrimaryButton_NameInList_ReturnsTrue()
        {
            string[] names = { "PlayButton", "StartButton" };
            Assert.IsTrue(UiSkinRules.IsPrimaryButton("StartButton", names));
            Assert.IsFalse(UiSkinRules.IsPrimaryButton("QuitButton", names));
            Assert.IsFalse(UiSkinRules.IsPrimaryButton("PlayButton", null));
        }

        [Test]
        public void TryMapTextColor_LayoutColours_MapBySurface()
        {
            Assert.IsTrue(UiSkinRules.TryMapTextColor(UiSkinRules.LayoutText, TextSurface.Panel, Palette, out Color c));
            Assert.AreEqual(Color.red, c);
            UiSkinRules.TryMapTextColor(UiSkinRules.LayoutMuted, TextSurface.Panel, Palette, out c);
            Assert.AreEqual(Color.magenta, c);
            UiSkinRules.TryMapTextColor(UiSkinRules.LayoutMuted, TextSurface.Button, Palette, out c);
            Assert.AreEqual(Color.yellow, c, "Muted labels on wood take the button colour.");
            UiSkinRules.TryMapTextColor(UiSkinRules.LayoutText, TextSurface.PrimaryButton, Palette, out c);
            Assert.AreEqual(Color.white, c);
            UiSkinRules.TryMapTextColor(UiSkinRules.LayoutMuted, TextSurface.World, Palette, out c);
            Assert.AreEqual(Color.blue, c);
        }

        [Test]
        public void TryMapTextColor_OtherColour_LeavesIt()
        {
            var warning = new Color32(0xC6, 0x28, 0x28, 0xFF);
            Assert.IsFalse(UiSkinRules.TryMapTextColor(warning, TextSurface.Panel, Palette, out Color c));
            Assert.AreEqual((Color)warning, c);
        }

        [Test]
        public void TryMapTextColor_ColourOfPreviousRun_IsRecoloured()
        {
            var previous = Palette;
            var next = Palette;
            next.PanelText = Color.green;
            Assert.IsTrue(UiSkinRules.TryMapTextColor(Color.red, TextSurface.Panel, next, previous, out Color c));
            Assert.AreEqual(Color.green, c);
        }

        [Test]
        public void UiPackBorders_PanelsAndButtons_AreSliced()
        {
            Assert.AreNotEqual(Vector4.zero, UiPackImportRules.BorderFor("panel_brown"));
            Assert.AreNotEqual(Vector4.zero, UiPackImportRules.BorderFor("panelInset_beige"));
            Assert.AreNotEqual(Vector4.zero, UiPackImportRules.BorderFor("buttonLong_blue_pressed"));
            Assert.AreEqual(Vector4.zero, UiPackImportRules.BorderFor("cursorGauntlet_grey"));
        }

        /// <summary>After Apply UI Skin: every layout button swaps sprites and has a pressed and a disabled face.</summary>
        [Test]
        public void SkinnedPrefabs_LayoutButtons_UseSpriteSwap()
        {
            Assume.That(AssetDatabase.LoadAssetAtPath<UiTheme>(UiSkinApplier.ThemePath), Is.Not.Null,
                "Skin not applied yet (Tools > UI > Apply UI Skin).");

            foreach ((string name, PanelStyle _) in UiSkinApplier.Prefabs)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/UI/" + name + ".prefab");
                if (prefab == null) continue;
                foreach (Button button in prefab.GetComponentsInChildren<Button>(true))
                {
                    if (button.transform.Find("Label") == null || button.targetGraphic == null || button.targetGraphic.name != "Frame") continue;
                    Assert.AreEqual(Selectable.Transition.SpriteSwap, button.transition, $"{name}/{button.name}");
                    Assert.IsNotNull(button.spriteState.pressedSprite, $"{name}/{button.name}: pressed sprite");
                    Assert.IsNotNull(button.spriteState.disabledSprite, $"{name}/{button.name}: disabled sprite");
                }
            }
        }
    }
}
