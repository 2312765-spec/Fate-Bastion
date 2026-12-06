using UnityEditor;
using UnityEngine;

namespace FateBastion.Editor.UI
{
    /// <summary>
    /// Import settings for the Kenney UI Pack RPG Expansion sprites: Sprite, no mipmaps, and a 9-slice border so panels and
    /// buttons stretch without warping their rounded edges. Applied the first time a PNG is imported into the folder;
    /// borders C changes by hand in the Sprite Editor afterwards are kept. Tools > UI > Reapply UI Sprite Borders forces them.
    /// </summary>
    public class UiPackImportRules : AssetPostprocessor
    {
        public const string PackFolder = "Assets/ThirdParty/Kenney/UIPackRPG/";

        // Borders in pixels (left, bottom, right, top) measured on the pack art: panels are 100x100 with a ~10 px rim,
        // long buttons 190x49 (pressed 190x45) with a 4 px shadow at the bottom. Layout values, not balance numbers.
        private static readonly Vector4 PanelBorder = new Vector4(12f, 12f, 12f, 12f);
        private static readonly Vector4 ButtonBorder = new Vector4(14f, 14f, 14f, 10f);
        private static readonly Vector4 BarBorder = new Vector4(6f, 6f, 6f, 6f);

        private static bool _forceAll;

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(PackFolder) || !assetPath.EndsWith(".png")) return;
            if (!_forceAll && !assetImporter.importSettingsMissing) return;

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed; // Small sprites; compression smears the rims.
            importer.spriteBorder = BorderFor(System.IO.Path.GetFileNameWithoutExtension(assetPath));
        }

        /// <summary>9-slice border for a pack sprite by its file name (zero = not sliced).</summary>
        public static Vector4 BorderFor(string fileName)
        {
            if (fileName.StartsWith("panel")) return PanelBorder;              // panel_*, panelInset_*
            if (fileName.StartsWith("buttonLong")) return ButtonBorder;
            if (fileName.StartsWith("buttonSquare")) return PanelBorder;
            if (fileName.StartsWith("bar")) return BarBorder;
            return Vector4.zero;
        }

        [MenuItem("Tools/UI/Reapply UI Sprite Borders")]
        public static void ReapplyAll()
        {
            if (!AssetDatabase.IsValidFolder(PackFolder.TrimEnd('/')))
            {
                Debug.LogError($"[UI Sprite Borders] {PackFolder} not found. Copy the Kenney UI Pack RPG Expansion PNGs there first.");
                return;
            }

            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { PackFolder.TrimEnd('/') });
            _forceAll = true;
            try
            {
                foreach (string guid in guids)
                    AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(guid), ImportAssetOptions.ForceUpdate);
            }
            finally
            {
                _forceAll = false;
            }

            Debug.Log($"[UI Sprite Borders] Reimported {guids.Length} sprites in {PackFolder}.");
        }
    }
}
