using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using FateBastion.Editor.Import;
using FateBastion.UI.Juice;

namespace FateBastion.Editor.UI
{
    /// <summary>
    /// Tools > UI > Apply UI Skin: dresses the plain C-11/C-12 layout prefabs in wood and parchment (Kenney UI Pack RPG
    /// Expansion) without rebuilding them, so the view scripts B attached stay. Only Image sprites/colours, Button
    /// transitions, text colours and a few decoration objects (vignette, UiButtonJuice) change. Safe to run again.
    /// </summary>
    public static class UiSkinApplier
    {
        public const string ThemePath = "Assets/_Project/Art/UI/UiTheme.asset";
        public const string RoundedFramePath = "Assets/_Project/Art/UI/UI_RoundedFrame.png";
        public const string OutlineMaterialFolder = "Assets/_Project/Art/UI";
        private const string PrefabFolder = "Assets/_Project/Prefabs/UI/";
        private const string VignetteName = "Vignette";
        private const float RarityFillInset = 5f; // Thin rarity rim around the card art; the wood rim is theme.panelFillInset.

        /// <summary>Prefabs in apply order: nested ones (slots, cards, screens) before the prefabs that contain them.</summary>
        public static readonly (string Name, PanelStyle Style)[] Prefabs =
        {
            ("DeckSlot", PanelStyle.Dark), ("CooldownSlot", PanelStyle.Dark),
            ("HeroCard", PanelStyle.Light), ("LevelCard", PanelStyle.Light), ("ConfirmDialog", PanelStyle.Light),
            ("Screen_Main", PanelStyle.Light), ("Screen_LevelSelect", PanelStyle.Light), ("Screen_Gacha", PanelStyle.Light),
            ("Screen_Collection", PanelStyle.Light), ("Screen_Settings", PanelStyle.Light), ("Screen_Pause", PanelStyle.Light),
            ("Screen_Result", PanelStyle.Light), ("HUD_Match", PanelStyle.Dark), ("Lobby_Canvas", PanelStyle.Light),
            ("MatchMenus_Canvas", PanelStyle.Light),
        };

        // File names in the Kenney pack (PNG folder) the theme is filled from when its slots are empty.
        private static readonly (string Field, string File)[] PackSprites =
        {
            ("panelFrame", "panel_brown"), ("panelFillLight", "panelInset_beige"), ("panelFillDark", "panelInset_brown"),
            ("button", "buttonLong_brown"), ("buttonPressed", "buttonLong_brown_pressed"),
            ("primaryButton", "buttonLong_blue"), ("primaryButtonPressed", "buttonLong_blue_pressed"),
            ("buttonDisabled", "buttonLong_grey"),
        };

        private static readonly Dictionary<TMP_FontAsset, Material> OutlineMaterials = new Dictionary<TMP_FontAsset, Material>();

        [MenuItem("Tools/UI/Apply UI Skin")]
        public static void ApplyFromMenu()
        {
            UiTheme theme = LoadOrCreateTheme();
            if (theme == null) return;
            int changed = ApplyAll(theme);
            Debug.Log($"[Apply UI Skin] Done: {changed} prefabs skinned. Tweak {ThemePath} and run again to change the look.");
            Selection.activeObject = theme;
        }

        public static int ApplyAll(UiTheme theme)
        {
            OutlineMaterials.Clear();
            int count = 0;
            foreach ((string name, PanelStyle style) in Prefabs)
            {
                string path = PrefabFolder + name + ".prefab";
                if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
                {
                    Debug.LogWarning($"[Apply UI Skin] {path} not found; skipped.");
                    continue;
                }

                if (Apply(path, style, theme)) count++;
            }

            theme.RememberAppliedPalette();
            EditorUtility.SetDirty(theme);
            AssetDatabase.SaveAssets();
            return count;
        }

        // ---------- Theme ----------

        /// <summary>Loads the theme, creating it on first use and filling empty sprite slots from the Kenney pack.</summary>
        public static UiTheme LoadOrCreateTheme()
        {
            var theme = AssetDatabase.LoadAssetAtPath<UiTheme>(ThemePath);
            if (theme == null)
            {
                AssetFolderUtility.EnsureFolder(Path.GetDirectoryName(ThemePath).Replace('\\', '/'));
                theme = ScriptableObject.CreateInstance<UiTheme>();
                AssetDatabase.CreateAsset(theme, ThemePath);
            }

            var so = new SerializedObject(theme);
            var missing = new List<string>();
            foreach ((string field, string file) in PackSprites)
            {
                SerializedProperty property = so.FindProperty(field);
                if (property.objectReferenceValue != null) continue;
                Sprite sprite = FindPackSprite(file);
                if (sprite != null) property.objectReferenceValue = sprite;
                else missing.Add(file);
            }

            SerializedProperty rounded = so.FindProperty(nameof(UiTheme.roundedFrame));
            if (rounded.objectReferenceValue == null) rounded.objectReferenceValue = LoadOrCreateRoundedFrame();
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(theme);

            if (missing.Count > 0)
            {
                Debug.LogError($"[Apply UI Skin] Missing pack sprites ({string.Join(", ", missing)}) in {UiPackImportRules.PackFolder}. " +
                               $"Copy the PNGs of Kenney UI Pack RPG Expansion there, or drag other sprites into {ThemePath}.");
                return null;
            }

            return theme;
        }

        private static Sprite FindPackSprite(string fileName)
        {
            string folder = UiPackImportRules.PackFolder.TrimEnd('/');
            if (!AssetDatabase.IsValidFolder(folder)) return null;
            foreach (string guid in AssetDatabase.FindAssets(fileName + " t:Sprite", new[] { folder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileNameWithoutExtension(path) == fileName) return AssetDatabase.LoadAssetAtPath<Sprite>(path);
            }

            return null;
        }

        /// <summary>White rounded box (64 px, radius 14, 9-slice 16): tinted for rarity rims, selection and bars.</summary>
        public static Sprite LoadOrCreateRoundedFrame()
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(RoundedFramePath);
            if (sprite != null) return sprite;

            const int size = 64;
            const float radius = 14f;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                // Distance outside the rounded rectangle, anti-aliased over one pixel.
                float dx = Mathf.Max(radius - (x + 0.5f), (x + 0.5f) - (size - radius), 0f);
                float dy = Mathf.Max(radius - (y + 0.5f), (y + 0.5f) - (size - radius), 0f);
                float outside = Mathf.Sqrt(dx * dx + dy * dy) - radius;
                byte alpha = (byte)(Mathf.Clamp01(0.5f - outside) * 255f);
                pixels[y * size + x] = new Color32(255, 255, 255, alpha);
            }

            texture.SetPixels32(pixels);
            AssetFolderUtility.EnsureFolder(Path.GetDirectoryName(RoundedFramePath).Replace('\\', '/'));
            File.WriteAllBytes(RoundedFramePath, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);

            AssetDatabase.ImportAsset(RoundedFramePath);
            var importer = (TextureImporter)AssetImporter.GetAtPath(RoundedFramePath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.spriteBorder = new Vector4(16f, 16f, 16f, 16f);
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(RoundedFramePath);
        }

        // ---------- One prefab ----------

        /// <summary>Skins one prefab in place. Objects inside nested prefab instances are left to their own prefab.</summary>
        public static bool Apply(string prefabPath, PanelStyle style, UiTheme theme)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                foreach (Image image in root.GetComponentsInChildren<Image>(true))
                {
                    if (IsNested(image.gameObject, root)) continue;
                    SkinImage(image, style, theme);
                }

                foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
                {
                    if (IsNested(text.gameObject, root)) continue;
                    SkinText(text, style, theme, root.transform);
                }

                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                return true;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static bool IsNested(GameObject go, GameObject root)
        {
            GameObject instanceRoot = PrefabUtility.GetNearestPrefabInstanceRoot(go);
            return instanceRoot != null && instanceRoot != root;
        }

        public static ImageContext ContextOf(Image image)
        {
            Transform self = image.transform;
            Transform parent = self.parent;
            Button parentButton = parent != null ? parent.GetComponent<Button>() : null;
            bool parentIsButtonFace = parentButton != null && IsLayoutButton(parentButton);
            return new ImageContext
            {
                Name = self.name,
                ParentName = parent != null ? parent.name : string.Empty,
                IsFilled = image.type == Image.Type.Filled,
                IsButtonFace = parentIsButtonFace && parentButton.targetGraphic == image,
                ParentIsButtonFace = parentIsButtonFace,
                ParentIsBar = parent != null && parent.Find("Track") != null && parent.Find("Fill") != null,
                ParentIsCanvas = parent != null && parent.GetComponent<Canvas>() != null,
                HasFrameSibling = parent != null && (parent.Find("Frame") != null || parent.Find("RarityFrame") != null) && self.name != "Frame",
            };
        }

        /// <summary>A button made by UiBuildKit.BuildButtonVisual: Frame (target) + Background + Label.</summary>
        private static bool IsLayoutButton(Button button) =>
            button.transform.Find("Label") != null && button.transform.Find("Background") != null &&
            button.targetGraphic != null && button.targetGraphic.name == "Frame";

        private static void SkinImage(Image image, PanelStyle style, UiTheme theme)
        {
            ImageContext context = ContextOf(image);
            switch (UiSkinRules.ClassifyImage(context))
            {
                case ImageRole.ButtonFace:
                    SkinButton(image, theme);
                    break;
                case ImageRole.ButtonFill:
                    image.enabled = false; // The button sprite already has its own face.
                    break;
                case ImageRole.PanelFrame:
                case ImageRole.SoloPanel:
                    SetSliced(image, theme.panelFrame, Color.white);
                    break;
                case ImageRole.PanelFill:
                    SetSliced(image, style == PanelStyle.Dark ? theme.panelFillDark : theme.panelFillLight, Color.white);
                    bool rarityRim = image.transform.parent.Find("RarityFrame") != null;
                    Inset((RectTransform)image.transform, rarityRim ? RarityFillInset : theme.panelFillInset);
                    break;
                case ImageRole.RarityFrame:
                    SetSliced(image, theme.roundedFrame, image.color); // B tints it by rarity at runtime.
                    break;
                case ImageRole.SelectedFrame:
                case ImageRole.Checkmark:
                    SetSliced(image, theme.roundedFrame, theme.accent);
                    break;
                case ImageRole.BarFrame:
                    SetSliced(image, theme.roundedFrame, theme.barFrame);
                    break;
                case ImageRole.BarTrack:
                    SetSliced(image, theme.roundedFrame, theme.barTrack);
                    break;
                case ImageRole.ScreenBackground:
                    SkinScreenBackground(image, theme);
                    break;
            }
        }

        private static void SkinButton(Image face, UiTheme theme)
        {
            Button button = face.transform.parent.GetComponent<Button>();
            bool primary = UiSkinRules.IsPrimaryButton(button.name, theme.primaryButtonNames);
            SetSliced(face, primary ? theme.primaryButton : theme.button, Color.white);
            button.transition = Selectable.Transition.SpriteSwap;
            button.spriteState = new SpriteState
            {
                pressedSprite = primary ? theme.primaryButtonPressed : theme.buttonPressed,
                disabledSprite = theme.buttonDisabled,
            };
            if (button.GetComponent<UiButtonJuice>() == null) button.gameObject.AddComponent<UiButtonJuice>();
        }

        private static void SkinScreenBackground(Image image, UiTheme theme)
        {
            if (theme.lobbyBackground != null)
            {
                image.sprite = theme.lobbyBackground;
                image.type = Image.Type.Simple;
                image.color = Color.white;
                // Fill the screen at any aspect (1366x768, ultrawide) without stretching the picture.
                var fitter = image.GetComponent<AspectRatioFitter>();
                if (fitter == null) fitter = image.gameObject.AddComponent<AspectRatioFitter>();
                fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fitter.aspectRatio = theme.lobbyBackground.rect.width / theme.lobbyBackground.rect.height;
            }
            else
            {
                image.color = theme.screenBackground;
            }

            EnsureVignette(image.transform, theme.lobbyVignette);
        }

        private static void EnsureVignette(Transform background, float strength)
        {
            Transform parent = background.parent;
            Transform vignette = parent.Find(VignetteName);
            if (vignette == null)
            {
                var go = new GameObject(VignetteName, typeof(RectTransform)) { layer = background.gameObject.layer };
                vignette = go.transform;
                vignette.SetParent(parent, false);
                var rect = (RectTransform)vignette;
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
                var raw = go.AddComponent<RawImage>();
                raw.raycastTarget = false;
                raw.color = Color.clear; // UiVignette sets its texture and strength in Awake; clear keeps the prefab view readable.
                go.AddComponent<UiVignette>();
            }

            vignette.SetSiblingIndex(background.GetSiblingIndex() + 1);
            var so = new SerializedObject(vignette.GetComponent<UiVignette>());
            so.FindProperty("_strength").floatValue = strength;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SkinText(TMP_Text text, PanelStyle style, UiTheme theme, Transform root)
        {
            TextSurface surface = SurfaceOf(text.transform, root, theme, out bool onWood);
            PanelStyle textStyle = onWood ? PanelStyle.Dark : style;
            if (UiSkinRules.TryMapTextColor(text.color, surface, theme.Palette(textStyle), theme.AppliedPalette(textStyle), out Color color))
                text.color = color;

            // Text straight on the map or the lobby picture needs an outline to stay readable.
            if (surface == TextSurface.World && text.font != null)
            {
                Material outline = LoadOrCreateOutlineMaterial(text.font, theme);
                if (outline != null) text.fontSharedMaterial = outline;
            }
        }

        /// <summary>Nearest thing behind a text: a layout button, a framed box, or nothing (the world / lobby picture).</summary>
        private static TextSurface SurfaceOf(Transform text, Transform root, UiTheme theme, out bool onWood)
        {
            onWood = false;
            for (Transform t = text.parent; t != null; t = t.parent)
            {
                Button button = t.GetComponent<Button>();
                if (button != null && IsLayoutButton(button))
                {
                    return UiSkinRules.IsPrimaryButton(t.name, theme.primaryButtonNames) ? TextSurface.PrimaryButton : TextSurface.Button;
                }

                // Bar text sits half on the coloured fill, half on the dark track: light text with an outline reads on both.
                if (t.Find("Track") != null && t.Find("Fill") != null) return TextSurface.World;

                bool framed = t.Find("Frame") != null || t.Find("RarityFrame") != null;
                Transform background = t.Find("Background");
                if (framed && background != null) return TextSurface.Panel;
                if (background != null && t.GetComponent<Canvas>() == null && background.GetComponent<Image>() != null)
                {
                    onWood = true; // A Background without frame is skinned as a solo wood strip (TopBar).
                    return TextSurface.Panel;
                }

                if (t == root || t.GetComponent<Canvas>() != null) break;
            }

            return TextSurface.World;
        }

        private static Material LoadOrCreateOutlineMaterial(TMP_FontAsset font, UiTheme theme)
        {
            if (OutlineMaterials.TryGetValue(font, out Material cached)) return cached;
            if (font.material == null) return null;

            string path = $"{OutlineMaterialFolder}/{font.name}_Outline.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(font.material) { name = font.name + "_Outline" };
                AssetDatabase.CreateAsset(material, path);
            }

            material.EnableKeyword("OUTLINE_ON");
            material.SetFloat("_OutlineWidth", 0.18f);
            material.SetColor("_OutlineColor", theme.worldOutline);
            material.EnableKeyword("UNDERLAY_ON");
            material.SetColor("_UnderlayColor", new Color(0f, 0f, 0f, 0.6f));
            material.SetFloat("_UnderlayOffsetY", -0.6f);
            material.SetFloat("_UnderlaySoftness", 0.4f);
            EditorUtility.SetDirty(material);
            OutlineMaterials[font] = material;
            return material;
        }

        // ---------- Helpers ----------

        private static void SetSliced(Image image, Sprite sprite, Color color)
        {
            if (sprite == null) return;
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.color = color;
        }

        private static void Inset(RectTransform rect, float inset)
        {
            // Only boxes that fill their parent (every Frame/Background pair of the layout builders).
            if (rect.anchorMin != Vector2.zero || rect.anchorMax != Vector2.one) return;
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
        }
    }
}
