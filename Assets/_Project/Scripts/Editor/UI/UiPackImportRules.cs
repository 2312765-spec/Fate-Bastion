using UnityEditor;
using UnityEngine;

namespace FateBastion.Editor.UI
{
    /// <summary>
    /// Import settings for the UI skin sprites (MELLE's Fantasy GUI, cut by Source~/slice_fantasy_gui.py): Sprite, no
    /// mipmaps, and a 9-slice border so boxes and gem buttons stretch without warping their metal rims. Applied the first
    /// time a PNG is imported into the folder; borders C changes by hand in the Sprite Editor afterwards are kept.
    /// Tools > UI > Reapply UI Sprite Borders forces them.
    /// </summary>
    public class UiPackImportRules : AssetPostprocessor
    {
        public const string PackFolder = "Assets/ThirdParty/MELLE/FantasyGUI/";

        // Borders in pixels (left, bottom, right, top), measured on the cut sprites; the bottom includes the drop shadow.
        // Layout values, not balance numbers.
        private static readonly Vector4 PanelBorder = new Vector4(30f, 42f, 30f, 22f);      // panel.png 658x497
        private static readonly Vector4 ButtonBorder = new Vector4(22f, 14f, 22f, 13f);     // button_*.png 178x56
        private static readonly Vector4 ParchmentBorder = new Vector4(16f, 22f, 16f, 12f);  // parchment.png 262x201
        private static readonly Vector4 TitleBarBorder = new Vector4(12f, 12f, 12f, 12f);   // title_bar.png 234x38
        private static readonly Vector4 TrackBorder = new Vector4(12f, 10f, 12f, 8f);       // slider_track.png 228x21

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

        /// <summary>9-slice border for a skin sprite by its file name (zero = not sliced).</summary>
        public static Vector4 BorderFor(string fileName)
        {
            if (fileName == "panel") return PanelBorder;
            if (fileName.StartsWith("button_")) return ButtonBorder;
            if (fileName == "parchment") return ParchmentBorder;
            if (fileName == "title_bar") return TitleBarBorder;
            if (fileName == "slider_track") return TrackBorder;
            return Vector4.zero;
        }

        [MenuItem("Tools/UI/Reapply UI Sprite Borders")]
        public static void ReapplyAll()
        {
            if (!AssetDatabase.IsValidFolder(PackFolder.TrimEnd('/')))
            {
                Debug.LogError($"[UI Sprite Borders] {PackFolder} not found. Run Source~/slice_fantasy_gui.py first.");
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
