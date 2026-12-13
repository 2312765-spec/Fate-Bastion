using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace FateBastion.Editor.UI
{
    /// <summary>
    /// Tools > HUD > Apply Meteor Icon: puts Art/Icons/UI_Meteor.png on the Icon node of the existing CooldownSlot prefab
    /// (C-11). Create HUD Layout never overwrites prefabs, so the icon is applied in place; safe to run again.
    /// </summary>
    public static class MeteorSlotIcon
    {
        public const string IconPath = "Assets/_Project/Art/Icons/UI_Meteor.png";
        public const string IconNodeName = "Icon";

        [MenuItem("Tools/HUD/Apply Meteor Icon")]
        public static void ApplyFromMenu()
        {
            string prefabPath = HudLayoutBuilder.GetPrefabPath(HudLayoutBuilder.PrefabFolder, HudLayoutBuilder.CooldownSlotName);
            if (Apply(prefabPath, IconPath))
                EditorGUIUtility.PingObject(AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath));
        }

        /// <summary>Imports <paramref name="iconPath"/> as a sprite and shows it on the prefab's Icon image.</summary>
        public static bool Apply(string prefabPath, string iconPath)
        {
            Sprite sprite = LoadSprite(iconPath);
            if (sprite == null)
            {
                Debug.LogError($"[Meteor Icon] No sprite at {iconPath}; {prefabPath} not changed.");
                return false;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                Transform node = root.transform.Find(IconNodeName);
                Image icon = node != null ? node.GetComponent<Image>() : null;
                if (icon == null)
                {
                    Debug.LogError($"[Meteor Icon] {prefabPath} has no Image on node '{IconNodeName}'; not changed.");
                    return false;
                }

                icon.sprite = sprite;
                icon.type = Image.Type.Simple; // the placeholder was a sliced rounded frame
                icon.color = Color.white; // the builder's placeholder tint would darken the art
                icon.preserveAspect = true;
                icon.raycastTarget = false; // the slot's Frame button takes the click
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            Debug.Log($"[Meteor Icon] {iconPath} applied to {prefabPath}.");
            return true;
        }

        /// <summary>Returns the sprite at <paramref name="path"/>, switching the texture import to Sprite if needed.</summary>
        public static Sprite LoadSprite(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return null;

            if (importer.textureType != TextureImporterType.Sprite || importer.mipmapEnabled || !importer.alphaIsTransparency)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
