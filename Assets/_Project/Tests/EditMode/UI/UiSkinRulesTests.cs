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
            LeatherText = Color.red, LeatherMuted = Color.magenta, ParchmentText = Color.black, ParchmentMuted = Color.gray,
            ButtonText = Color.yellow, WorldText = Color.cyan, WorldMuted = Color.blue,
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
        public void ClassifyImage_FrameOfBox_ReturnsPanel()
        {
            Assert.AreEqual(ImageRole.Panel, UiSkinRules.ClassifyImage(new ImageContext { Name = "Frame" }));
        }

        [Test]
        public void ClassifyImage_BackgroundNextToFrame_ReturnsPanelFill()
        {
            var c = new ImageContext { Name = "Background", HasFrameSibling = true };
            Assert.AreEqual(ImageRole.PanelFill, UiSkinRules.ClassifyImage(c));
        }

        [Test]
        public void ClassifyImage_BackgroundNextToRarityFrame_ReturnsCardFill()
        {
            var c = new ImageContext { Name = "Background", HasRaritySibling = true };
            Assert.AreEqual(ImageRole.CardFill, UiSkinRules.ClassifyImage(c));
        }

        [Test]
        public void ClassifyImage_BackgroundWithoutFrame_ReturnsTitleBar()
        {
            Assert.AreEqual(ImageRole.TitleBar, UiSkinRules.ClassifyImage(new ImageContext { Name = "Background", ParentName = "TopBar" }));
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
        public void ClassifyImage_BarAndSliderPieces_ReturnBarRoles()
        {
            Assert.AreEqual(ImageRole.BarFrame, UiSkinRules.ClassifyImage(new ImageContext { Name = "Frame", ParentIsBar = true }));
            Assert.AreEqual(ImageRole.BarTrack, UiSkinRules.ClassifyImage(new ImageContext { Name = "Track", ParentIsBar = true }));
            Assert.AreEqual(ImageRole.BarFrame, UiSkinRules.ClassifyImage(new ImageContext { Name = "Background", ParentName = "Slider" }));
            Assert.AreEqual(ImageRole.SliderHandle, UiSkinRules.ClassifyImage(new ImageContext { Name = "Handle", ParentName = "HandleSlideArea" }));
        }

        [Test]
        public void ClassifyImage_ToggleAndStars_ReturnTheirRoles()
        {
            Assert.AreEqual(ImageRole.CheckBox, UiSkinRules.ClassifyImage(new ImageContext { Name = "Box" }));
            Assert.AreEqual(ImageRole.Checkmark, UiSkinRules.ClassifyImage(new ImageContext { Name = "Checkmark", ParentName = "Box" }));
            Assert.AreEqual(ImageRole.StarOff, UiSkinRules.ClassifyImage(new ImageContext { Name = "Star_2", ParentName = "Stars" }));
            Assert.AreEqual(ImageRole.StarOn, UiSkinRules.ClassifyImage(new ImageContext { Name = "On", ParentName = "Star_2" }));
        }

        [Test]
        public void ClassifyImage_SliderFillAndIconPlaceholder_ReturnTheirRoles()
        {
            Assert.AreEqual(ImageRole.SliderFill, UiSkinRules.ClassifyImage(new ImageContext { Name = "Fill", ParentName = "FillArea" }));
            Assert.AreEqual(ImageRole.IconPlaceholder, UiSkinRules.ClassifyImage(new ImageContext { Name = "Icon", IsIconPlaceholder = true }));
        }

        [Test]
        public void IsPlaceholderColor_LayoutGreyOrSkinColour_ReturnsTrue()
        {
            var skin = new Color(0f, 0f, 0f, 0.35f);
            Assert.IsTrue(UiSkinRules.IsPlaceholderColor(UiSkinRules.LayoutIconPlaceholder, skin));
            Assert.IsTrue(UiSkinRules.IsPlaceholderColor(skin, skin));
            Assert.IsFalse(UiSkinRules.IsPlaceholderColor(Color.white, skin), "An icon showing its art is white.");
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
        public void IsListed_NameInList_ReturnsTrue()
        {
            string[] names = { "PlayButton", "StartButton" };
            Assert.IsTrue(UiSkinRules.IsListed("StartButton", names));
            Assert.IsFalse(UiSkinRules.IsListed("QuitButton", names));
            Assert.IsFalse(UiSkinRules.IsListed("PlayButton", null));
        }

        [Test]
        public void TryMapTextColor_LayoutColours_MapBySurface()
        {
            Assert.IsTrue(UiSkinRules.TryMapTextColor(UiSkinRules.LayoutText, TextSurface.Leather, Palette, out Color c));
            Assert.AreEqual(Color.red, c);
            UiSkinRules.TryMapTextColor(UiSkinRules.LayoutMuted, TextSurface.Leather, Palette, out c);
            Assert.AreEqual(Color.magenta, c);
            UiSkinRules.TryMapTextColor(UiSkinRules.LayoutText, TextSurface.Parchment, Palette, out c);
            Assert.AreEqual(Color.black, c);
            UiSkinRules.TryMapTextColor(UiSkinRules.LayoutMuted, TextSurface.Button, Palette, out c);
            Assert.AreEqual(Color.yellow, c, "Muted labels on a gem face take the button colour.");
            UiSkinRules.TryMapTextColor(UiSkinRules.LayoutMuted, TextSurface.World, Palette, out c);
            Assert.AreEqual(Color.blue, c);
        }

        [Test]
        public void TryMapTextColor_OtherColour_LeavesIt()
        {
            var warning = new Color32(0xC6, 0x28, 0x28, 0xFF);
            Assert.IsFalse(UiSkinRules.TryMapTextColor(warning, TextSurface.Leather, Palette, out Color c));
            Assert.AreEqual((Color)warning, c);
        }

        [Test]
        public void TryMapTextColor_ColourOfPreviousRun_IsRecoloured()
        {
            var previous = Palette;
            var next = Palette;
            next.LeatherText = Color.green;
            Assert.IsTrue(UiSkinRules.TryMapTextColor(Color.red, TextSurface.Leather, next, previous, out Color c));
            Assert.AreEqual(Color.green, c);
        }

        [Test]
        public void SkinSpriteBorders_BoxesAndButtons_AreSliced()
        {
            Assert.AreNotEqual(Vector4.zero, UiPackImportRules.BorderFor("panel"));
            Assert.AreNotEqual(Vector4.zero, UiPackImportRules.BorderFor("parchment"));
            Assert.AreNotEqual(Vector4.zero, UiPackImportRules.BorderFor("button_gold_hi"));
            Assert.AreEqual(Vector4.zero, UiPackImportRules.BorderFor("star"));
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
