using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using FateBastion.Editor.UI;

namespace FateBastion.Tests.EditMode.UI
{
    /// <summary>Tools > HUD > Apply Meteor Icon (C-11): icon sprite on the CooldownSlot prefab.</summary>
    public class MeteorSlotIconTests
    {
        private const string TempFolder = "Assets/_MeteorSlotIconTest";
        private const string PrefabPath = TempFolder + "/Slot.prefab";
        private const string IconCopyPath = TempFolder + "/Icon.png";

        [SetUp]
        public void SetUp()
        {
            AssetDatabase.DeleteAsset(TempFolder);
            AssetDatabase.CreateFolder("Assets", "_MeteorSlotIconTest");
        }

        [TearDown]
        public void TearDown() => AssetDatabase.DeleteAsset(TempFolder);

        [Test]
        public void Apply_SlotWithIconNode_SetsSpriteAndWhiteColor()
        {
            SaveSlot(withIcon: true);
            Assert.IsTrue(AssetDatabase.CopyAsset(MeteorSlotIcon.IconPath, IconCopyPath));

            Assert.IsTrue(MeteorSlotIcon.Apply(PrefabPath, IconCopyPath));

            Image icon = LoadIcon();
            Assert.IsNotNull(icon.sprite);
            Assert.AreEqual(IconCopyPath, AssetDatabase.GetAssetPath(icon.sprite));
            Assert.AreEqual(Color.white, icon.color);
            Assert.IsTrue(icon.preserveAspect);
            Assert.AreEqual(Image.Type.Simple, icon.type);
        }

        [Test]
        public void Apply_RunTwice_KeepsTheSameSprite()
        {
            SaveSlot(withIcon: true);
            AssetDatabase.CopyAsset(MeteorSlotIcon.IconPath, IconCopyPath);

            MeteorSlotIcon.Apply(PrefabPath, IconCopyPath);
            Assert.IsTrue(MeteorSlotIcon.Apply(PrefabPath, IconCopyPath));

            Assert.AreEqual(IconCopyPath, AssetDatabase.GetAssetPath(LoadIcon().sprite));
        }

        [Test]
        public void Apply_MissingIconFile_ReturnsFalseAndLeavesPrefab()
        {
            SaveSlot(withIcon: true);
            LogAssert.Expect(LogType.Error, new Regex("No sprite at"));

            Assert.IsFalse(MeteorSlotIcon.Apply(PrefabPath, TempFolder + "/Missing.png"));
            Assert.IsNull(LoadIcon().sprite);
        }

        [Test]
        public void Apply_SlotWithoutIconNode_ReturnsFalse()
        {
            SaveSlot(withIcon: false);
            AssetDatabase.CopyAsset(MeteorSlotIcon.IconPath, IconCopyPath);
            LogAssert.Expect(LogType.Error, new Regex("has no Image on node 'Icon'"));

            Assert.IsFalse(MeteorSlotIcon.Apply(PrefabPath, IconCopyPath));
        }

        [Test]
        public void LoadSprite_ProjectIcon_IsSpriteWithoutMipmaps()
        {
            Sprite sprite = MeteorSlotIcon.LoadSprite(MeteorSlotIcon.IconPath);

            Assert.IsNotNull(sprite, MeteorSlotIcon.IconPath);
            var importer = (TextureImporter)AssetImporter.GetAtPath(MeteorSlotIcon.IconPath);
            Assert.IsFalse(importer.mipmapEnabled);
            Assert.IsTrue(importer.alphaIsTransparency);
        }

        private static void SaveSlot(bool withIcon)
        {
            var root = new GameObject("Slot", typeof(RectTransform));
            if (withIcon)
            {
                var icon = new GameObject(MeteorSlotIcon.IconNodeName, typeof(RectTransform), typeof(Image));
                icon.transform.SetParent(root.transform, false);
                icon.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.35f);
            }
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
        }

        private static Image LoadIcon() =>
            AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath).transform.Find(MeteorSlotIcon.IconNodeName).GetComponent<Image>();
    }
}
