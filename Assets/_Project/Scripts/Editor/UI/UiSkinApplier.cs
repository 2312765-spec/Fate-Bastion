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
    /// Tools > UI > Apply UI Skin: dresses the plain C-11/C-12 layout prefabs in leather, metal and gems (MELLE's Fantasy
    /// GUI, CC0) without rebuilding them, so the view scripts B attached stay. Only Image sprites/colours, Button
    /// transitions, text colours/materials and a few decoration objects (vignette, UiButtonJuice) change. Safe to run again.
    /// </summary>
    public static class UiSkinApplier
    {
        public const string ThemePath = "Assets/_Project/Art/UI/UiTheme.asset";
        public const string RoundedFramePath = "Assets/_Project/Art/UI/UI_RoundedFrame.png";
        public const string OutlineMaterialFolder = "Assets/_Project/Art/UI";
        private const string PrefabFolder = "Assets/_Project/Prefabs/UI/";
        private const string VignetteName = "Vignette";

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

        // Sprite file names in UiPackImportRules.PackFolder the theme is filled from when its slots are empty.
        private static readonly (string Field, string File)[] PackSprites =
        {
            (nameof(UiTheme.panel), "panel"), (nameof(UiTheme.parchment), "parchment"), (nameof(UiTheme.titleBar), "title_bar"),
            (nameof(UiTheme.button), "button_purple"), (nameof(UiTheme.buttonHi), "button_purple_hi"),
            (nameof(UiTheme.primaryButton), "button_gold"), (nameof(UiTheme.primaryButtonHi), "button_gold_hi"),
            (nameof(UiTheme.dangerButton), "button_red"), (nameof(UiTheme.dangerButtonHi), "button_red_hi"),
            (nameof(UiTheme.buttonDisabled), "button_grey"), (nameof(UiTheme.barFrame), "slider_track"),
            (nameof(UiTheme.sliderHandle), "slider_handle"), (nameof(UiTheme.checkBox), "check_empty"),
            (nameof(UiTheme.checkmark), "check_on"), (nameof(UiTheme.star), "star"),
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

        /// <summary>
        /// Batch entry (Editor closed): -executeMethod FateBastion.Editor.UI.UiSkinApplier.ApplyBatch.
        /// Creates the theme, renders the lobby background, skins every prefab, then renders the UI preview.
        /// </summary>
        public static void ApplyBatch()
        {
            if (LoadOrCreateTheme() == null) return;
            MapPreviewRenderer.RenderLobbyBackgroundFromMenu();
            ApplyFromMenu();
            UiPreviewRenderer.RenderBatch();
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

        /// <summary>Loads the theme, creating it on first use and filling empty sprite slots from the skin sprite folder.</summary>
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
                Debug.LogError($"[Apply UI Skin] Missing sprites ({string.Join(", ", missing)}) in {UiPackImportRules.PackFolder}. " +
                               $"Run Source~/slice_fantasy_gui.py there, or drag other sprites into {ThemePath}.");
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

                ApplyDeckIconLayout(root.transform, theme);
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
                HasFrameSibling = parent != null && self.name != "Frame" && parent.Find("Frame") != null,
                HasRaritySibling = parent != null && self.name != "RarityFrame" && parent.Find("RarityFrame") != null,
            };
        }

        /// <summary>A button made by UiBuildKit.BuildButtonVisual: Frame (target) + Background + Label.</summary>
        private static bool IsLayoutButton(Button button) =>
            button.transform.Find("Label") != null && button.transform.Find("Background") != null &&
            button.targetGraphic != null && button.targetGraphic.name == "Frame";

        private static void SkinImage(Image image, PanelStyle style, UiTheme theme)
        {
            ImageContext context = ContextOf(image);
            // Icons that already show art are white; only the grey (or already skinned) empty slots match.
            context.IsIconPlaceholder = UiSkinRules.IsPlaceholderColor(image.color, theme.iconPlaceholder);
            if (context.IsFilled && context.Name == "Fill" && context.ParentName == "CastleBar")
                image.color = theme.castleBarFill;
            switch (UiSkinRules.ClassifyImage(context))
            {
                case ImageRole.IconPlaceholder:
                    SetSliced(image, theme.roundedFrame, theme.iconPlaceholder);
                    break;
                case ImageRole.SliderFill:
                    SetSliced(image, theme.roundedFrame, theme.accent);
                    break;
                case ImageRole.ButtonFace:
                    SkinButton(image, theme);
                    break;
                case ImageRole.ButtonFill:
                case ImageRole.PanelFill:
                    image.enabled = false; // The gem / leather sprite already has its own face.
                    break;
                case ImageRole.Panel:
                    SetSliced(image, theme.panel, Color.white);
                    break;
                case ImageRole.TitleBar:
                    SetSliced(image, theme.titleBar, Color.white);
                    break;
                case ImageRole.CardFill:
                    SetSliced(image, style == PanelStyle.Dark ? theme.panel : theme.parchment, Color.white);
                    Inset((RectTransform)image.transform, theme.rarityRim);
                    break;
                case ImageRole.RarityFrame:
                    SetSliced(image, theme.roundedFrame, image.color); // B tints it by rarity at runtime.
                    break;
                case ImageRole.SelectedFrame:
                    SetSliced(image, theme.roundedFrame, theme.accent);
                    break;
                case ImageRole.BarFrame:
                    SetSliced(image, theme.barFrame, Color.white);
                    break;
                case ImageRole.BarTrack:
                    SetSliced(image, theme.roundedFrame, theme.barTrack);
                    break;
                case ImageRole.SliderHandle:
                    SetSimple(image, theme.sliderHandle, Color.white);
                    break;
                case ImageRole.CheckBox:
                    SetSimple(image, theme.checkBox, Color.white);
                    break;
                case ImageRole.Checkmark:
                    SetSimple(image, theme.checkmark, Color.white);
                    Inset((RectTransform)image.transform, 0f); // The pack's ticked box covers the empty one exactly.
                    break;
                case ImageRole.StarOff:
                    SetSimple(image, theme.star, theme.starOff);
                    break;
                case ImageRole.StarOn:
                    SetSimple(image, theme.star, Color.white);
                    break;
                case ImageRole.ScreenBackground:
                    SkinScreenBackground(image, theme);
                    break;
            }
        }

        private static void SkinButton(Image face, UiTheme theme)
        {
            Button button = face.transform.parent.GetComponent<Button>();
            Sprite normal = theme.button, hi = theme.buttonHi;
            if (UiSkinRules.IsListed(button.name, theme.primaryButtonNames)) { normal = theme.primaryButton; hi = theme.primaryButtonHi; }
            else if (UiSkinRules.IsListed(button.name, theme.dangerButtonNames)) { normal = theme.dangerButton; hi = theme.dangerButtonHi; }

            SetSliced(face, normal, Color.white);
            button.transition = Selectable.Transition.SpriteSwap;
            // Selected stays on the normal face: a clicked button keeps the selection and would otherwise stay lit.
            button.spriteState = new SpriteState { highlightedSprite = hi, pressedSprite = hi, disabledSprite = theme.buttonDisabled };
            if (button.GetComponent<UiButtonJuice>() == null) button.gameObject.AddComponent<UiButtonJuice>();
        }

        private static void SkinScreenBackground(Image image, UiTheme theme)
        {
            if (theme.lobbyBackground != null)
            {
                image.sprite = theme.lobbyBackground;
                image.type = Image.Type.Simple;
                image.color = theme.lobbyTint;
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
            TextSurface surface = SurfaceOf(text.transform, root, style);
            if (UiSkinRules.TryMapTextColor(text.color, surface, theme.Palette, theme.AppliedPalette, out Color color))
                text.color = color;

            // Text on the busy gem faces, straight on the map or on the lobby picture needs an outline to stay readable.
            if ((surface == TextSurface.World || surface == TextSurface.Button) && text.font != null)
            {
                Material outline = LoadOrCreateOutlineMaterial(text.font, theme);
                if (outline != null) text.fontSharedMaterial = outline;
            }
        }

        /// <summary>Nearest thing behind a text: a layout button, a leather box, a card, or nothing (the world / lobby picture).</summary>
        private static TextSurface SurfaceOf(Transform text, Transform root, PanelStyle style)
        {
            for (Transform t = text.parent; t != null; t = t.parent)
            {
                Button button = t.GetComponent<Button>();
                if (button != null && IsLayoutButton(button)) return TextSurface.Button;

                // Bar text sits half on the coloured fill, half on the dark track: light text with an outline reads on both.
                if (t.Find("Track") != null && t.Find("Fill") != null) return TextSurface.World;

                if (t.Find("Background") != null && t.GetComponent<Canvas>() == null)
                {
                    if (t.Find("RarityFrame") != null) return style == PanelStyle.Dark ? TextSurface.Leather : TextSurface.Parchment;
                    return TextSurface.Leather; // Leather box (Frame + Background) or title bar (Background alone).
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
            material.SetFloat("_OutlineWidth", theme.outlineWidth);
            material.SetFloat("_FaceDilate", theme.outlineWidth * 0.4f); // Keeps thin glyphs from being eaten by the outline.
            material.SetColor("_OutlineColor", theme.outline);
            material.EnableKeyword("UNDERLAY_ON");
            material.SetColor("_UnderlayColor", new Color(0f, 0f, 0f, 0.6f));
            material.SetFloat("_UnderlayOffsetY", -0.6f);
            material.SetFloat("_UnderlaySoftness", 0.4f);
            EditorUtility.SetDirty(material);
            OutlineMaterials[font] = material;
            return material;
        }

        // ---------- Deck icons ----------

        private const float DeckSlotIconLeft = 10f;
        private const float DeckSlotIconRaise = 4f; // centre of the icon above the slot centre, clear of the bottom rim
        private const float DeckSlotGap = 10f;      // icon to texts
        private const float DeckPreviewPadding = 12f; // gap between the "Deck" label and the first icon

        /// <summary>
        /// Bigger deck icons: the HUD DeckSlot icon (texts beside it move right) and the Level Select deck preview, which
        /// also gets a parchment strip behind it. Absolute values from the theme, so running the skin again is stable.
        /// </summary>
        private static void ApplyDeckIconLayout(Transform root, UiTheme theme)
        {
            if (root.name == "DeckSlot" && root.Find("Icon") is RectTransform icon)
            {
                float size = theme.deckSlotIconSize;
                icon.sizeDelta = new Vector2(size, size);
                icon.anchoredPosition = new Vector2(DeckSlotIconLeft, DeckSlotIconRaise);
                float textLeft = DeckSlotIconLeft + size + DeckSlotGap;
                foreach (string name in new[] { "NameText", "PriceText", "CountText" })
                {
                    if (!(root.Find(name) is RectTransform text)) continue;
                    if (text.anchorMin.x != 0f || text.anchorMax.x != 1f) continue; // only texts stretched across the slot
                    text.offsetMin = new Vector2(textLeft, text.offsetMin.y);
                }
            }

            Transform preview = root.Find("Footer/DeckPreview");
            if (preview == null) return;

            float side = theme.deckPreviewIconSize;
            for (int i = 0; i < preview.childCount; i++)
            {
                if (!preview.GetChild(i).name.StartsWith("DeckIcon_")) continue;
                var element = preview.GetChild(i).GetComponent<LayoutElement>();
                if (element == null) continue;
                element.preferredWidth = side;
                element.preferredHeight = side;
            }

            // Icons sit straight on the wooden footer (no parchment strip), evenly spaced and centred vertically.
            var layout = preview.GetComponent<HorizontalLayoutGroup>();
            if (layout != null)
            {
                int pad = Mathf.RoundToInt(DeckPreviewPadding);
                layout.padding = new RectOffset(pad, pad, 0, 0);
                layout.spacing = theme.deckPreviewSpacing;
                layout.childAlignment = TextAnchor.MiddleCenter;
            }

            var backing = preview.GetComponent<Image>();
            if (backing != null) Object.DestroyImmediate(backing, true);
        }

        // ---------- Helpers ----------

        private static void SetSliced(Image image, Sprite sprite, Color color)
        {
            if (sprite == null) return;
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.color = color;
        }

        private static void SetSimple(Image image, Sprite sprite, Color color)
        {
            if (sprite == null) return;
            image.sprite = sprite;
            image.type = Image.Type.Simple;
            image.preserveAspect = true;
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
