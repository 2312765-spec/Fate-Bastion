using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using FateBastion.UI;
using static FateBastion.Editor.UI.UiBuildKit;

namespace FateBastion.Editor.UI
{
    /// <summary>
    /// Merge reveal overlay of Screen_Collection (C-12): Stage with light rays, three spare cards, the flash and the new
    /// hero's card, played by <see cref="MergeRevealScreen"/>. Built with the collection screen on a fresh layout, and
    /// added to an existing prefab by Tools > UI > Add Merge Reveal (the rest of the prefab is left as it is).
    /// </summary>
    public static partial class LobbyLayoutBuilder
    {
        public const string MergeRevealName = "MergeRevealPanel";
        public const string MergeRaysPath = "Assets/_Project/Art/UI/UI_MergeRays.png";
        public const string MergeFlashPath = "Assets/_Project/Art/UI/UI_MergeFlash.png";

        // Layout at 1920x1080. The spare cards start side by side and gather on the centre.
        private const float MergeRevealWidth = 1000f;
        private const float MergeStageHeight = 440f;
        private const float MergeSourceSpacing = 230f;
        private static readonly Vector2 MergeRaysSize = new Vector2(760f, 760f);
        private static readonly Vector2 MergeFlashSize = new Vector2(560f, 560f);
        private const int MergeRayCount = 16;
        private const int MergeTextureSize = 256;

        [MenuItem("Tools/UI/Add Merge Reveal")]
        public static void AddMergeRevealFromMenu()
        {
            if (!TryLoadFonts("Add Merge Reveal", out TMP_FontAsset regular, out TMP_FontAsset semiBold)) return;

            if (AddMergeReveal(PrefabFolder, regular, semiBold))
            {
                UiSkinApplier.Apply(GetPrefabPath(PrefabFolder, CollectionScreenName), PanelStyle.Light, UiSkinApplier.LoadOrCreateTheme());
                AssetDatabase.SaveAssets();
                Debug.Log($"[Add Merge Reveal] {MergeRevealName} added to {CollectionScreenName} and skinned.");
            }
        }

        /// <summary>
        /// Adds <see cref="MergeRevealName"/> to the Screen_Collection prefab in <paramref name="folder"/>. False when the
        /// prefab or HeroCard is missing, or the panel is already there (nothing is changed then).
        /// </summary>
        public static bool AddMergeReveal(string folder, TMP_FontAsset regular, TMP_FontAsset semiBold)
        {
            string path = GetPrefabPath(folder, CollectionScreenName);
            var heroCard = AssetDatabase.LoadAssetAtPath<GameObject>(GetPrefabPath(folder, HeroCardName));
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null || heroCard == null)
            {
                Debug.LogError($"[Add Merge Reveal] {path} or {HeroCardName} not found; run Tools > Create Lobby Layout first.");
                return false;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                if (root.transform.Find(MergeRevealName) != null)
                {
                    Debug.Log($"[Add Merge Reveal] {path} already has {MergeRevealName}; nothing changed.");
                    return false;
                }

                Begin(regular, semiBold);
                try
                {
                    BuildMergeReveal((RectTransform)root.transform, root.scene, heroCard);
                }
                finally
                {
                    End();
                }

                PrefabUtility.SaveAsPrefabAsset(root, path);
                return true;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void BuildMergeReveal(RectTransform screen, Scene scene, GameObject heroCard)
        {
            RectTransform root = Stretch(Node(MergeRevealName, screen), 0f);
            RectTransform panel = ModalShell(root, MergeRevealWidth);
            Label(panel, "TitleText", "Ghép tướng", SemiBold, 36f, TextColor, TextAlignmentOptions.Center, 48f);

            // Stage: no layout group, its children are placed by hand and moved by the tweens.
            RectTransform stage = Node("Stage", panel);
            Preferred(stage, MergeRevealWidth - 80f, MergeStageHeight);
            var centre = new Vector2(0.5f, 0.5f);

            Effect(Place(Node("Rays", stage), centre, Vector2.zero, MergeRaysSize), LoadOrCreateMergeSprite(MergeRaysPath, true));
            for (int i = 0; i < MergeRevealScreen.SourceCount; i++)
            {
                RectTransform card = Instance(scene, heroCard, stage, MergeRevealScreen.SourceCardPrefix + (i + 1));
                Place(card, centre, new Vector2((i - 1) * MergeSourceSpacing, 0f), HeroCardSize);
                SampleHero(card, i);
                card.Find("CopyBadge").gameObject.SetActive(false);
            }

            RectTransform result = Instance(scene, heroCard, stage, "ResultCard");
            Place(result, centre, Vector2.zero, HeroCardSize);
            SampleHero(result, 4);
            result.Find("CopyBadge").gameObject.SetActive(false);
            result.Find("NewBadge").gameObject.SetActive(true);
            result.gameObject.SetActive(false); // Shown by the reveal.

            Effect(Place(Node("Flash", stage), centre, Vector2.zero, MergeFlashSize), LoadOrCreateMergeSprite(MergeFlashPath, false));

            // Click anywhere on the stage to skip to the end of the reveal.
            RectTransform skip = Stretch(Node("SkipArea", stage), 0f);
            AddButton(skip, AddImage(skip, new Color(1f, 1f, 1f, 0f)));

            Label(panel, "ResultText", "Bạn nhận được Tuyết Ma (Rare)", Regular, 26f, TextColor, TextAlignmentOptions.Center, 40f);
            ButtonRow(panel, TextAnchor.MiddleCenter, "ContinueButton", "Tiếp tục");

            var view = root.gameObject.AddComponent<MergeRevealScreen>();
            view.Configure(isOverlay: true, closeOnCancel: true, fadeDuration: 0.15f);
            view.ConfigureTransition(ScreenTransition.Pop, panel);
            root.gameObject.SetActive(false); // Opened by CollectionScreen after a merge.
        }

        // Additive-looking light: a white sprite tinted at runtime, invisible until the reveal, never blocking clicks.
        private static void Effect(RectTransform rect, Sprite sprite)
        {
            Image image = AddImage(rect, new Color(1f, 1f, 1f, 0f));
            image.sprite = sprite;
            image.type = Image.Type.Simple;
            image.raycastTarget = false;
        }

        /// <summary>
        /// White-on-transparent sprite drawn in code (no art pack needed): <paramref name="rays"/> = soft spokes that fade
        /// out from the centre, else a radial glow. Written once; an existing file is reused.
        /// </summary>
        public static Sprite LoadOrCreateMergeSprite(string path, bool rays)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite != null) return sprite;

            AssetFolderUtilityEnsure(Path.GetDirectoryName(path));
            WriteMergeTexture(path, rays);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        /// <summary>Tools > UI > Redraw Merge Reveal Sprites: draws both sprites again in place (GUID and .meta kept).</summary>
        [MenuItem("Tools/UI/Redraw Merge Reveal Sprites")]
        public static void RedrawMergeSprites()
        {
            WriteMergeTexture(MergeRaysPath, true);
            WriteMergeTexture(MergeFlashPath, false);
        }

        private static void WriteMergeTexture(string path, bool rays)
        {
            int size = MergeTextureSize;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f - half) / half;
                    float dy = (y + 0.5f - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = rays ? RayAlpha(dx, dy, r) : GlowAlpha(r);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(alpha) * 255f));
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        }

        /// <summary>Spokes: bright near the centre, soft edges, faded out before the square's border.</summary>
        public static float RayAlpha(float dx, float dy, float r)
        {
            if (r >= 1f) return 0f;
            float angle = Mathf.Atan2(dy, dx);
            float spoke = Mathf.Cos(angle * MergeRayCount * 0.5f);
            spoke = Smooth(0.35f, 1f, spoke * spoke);
            float falloff = 1f - Smooth(0.15f, 1f, r);
            float core = 1f - Smooth(0f, 0.25f, r);
            return Mathf.Max(spoke * falloff, core * 0.6f);
        }

        // Shader-style smoothstep (Mathf.SmoothStep interpolates between two values instead).
        private static float Smooth(float edge0, float edge1, float x)
        {
            float t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
            return t * t * (3f - 2f * t);
        }

        /// <summary>Radial glow, full in the middle, zero at the border.</summary>
        public static float GlowAlpha(float r)
        {
            if (r >= 1f) return 0f;
            float t = 1f - r;
            return t * t;
        }

        private static void AssetFolderUtilityEnsure(string folder) =>
            FateBastion.Editor.Import.AssetFolderUtility.EnsureFolder(folder.Replace('\\', '/'));
    }
}
