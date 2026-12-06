using UnityEngine;

namespace FateBastion.Editor.UI
{
    /// <summary>Look of one prefab's rarity cards: parchment in the lobby menus, leather in the in-match HUD (less glare over the map).</summary>
    public enum PanelStyle { Light, Dark }

    /// <summary>What the UI skin does with one Image of a layout prefab (see <see cref="UiSkinRules.ClassifyImage"/>).</summary>
    public enum ImageRole
    {
        None,
        ButtonFace,
        ButtonFill,
        Panel,
        PanelFill,
        TitleBar,
        RarityFrame,
        CardFill,
        SelectedFrame,
        BarFrame,
        BarTrack,
        SliderHandle,
        SliderFill,
        IconPlaceholder,
        CheckBox,
        Checkmark,
        StarOff,
        StarOn,
        ScreenBackground,
    }

    /// <summary>What a text sits on, which decides its colour after skinning.</summary>
    public enum TextSurface { Leather, Parchment, Button, World }

    /// <summary>Facts about one Image that the applier reads from the prefab hierarchy.</summary>
    public struct ImageContext
    {
        public string Name;
        public string ParentName;
        public bool IsFilled;
        /// <summary>The Image is the target graphic of a Button that follows the BuildButtonVisual pattern (Frame + Background + Label).</summary>
        public bool IsButtonFace;
        /// <summary>The parent is such a button.</summary>
        public bool ParentIsButtonFace;
        /// <summary>The parent is a bar built by BuildBar (Frame + Track + Fill).</summary>
        public bool ParentIsBar;
        /// <summary>The parent holds the Canvas (screen-wide background).</summary>
        public bool ParentIsCanvas;
        /// <summary>A sibling is named Frame.</summary>
        public bool HasFrameSibling;
        /// <summary>A sibling is named RarityFrame (hero card, deck slot, hero info panel).</summary>
        public bool HasRaritySibling;
        /// <summary>The Image still has the layout's light grey icon placeholder colour (no icon assigned yet).</summary>
        public bool IsIconPlaceholder;
    }

    /// <summary>Colours the skin writes into the prefabs; built from <see cref="UiTheme"/>.</summary>
    public struct SkinPalette
    {
        public Color LeatherText;
        public Color LeatherMuted;
        public Color ParchmentText;
        public Color ParchmentMuted;
        public Color ButtonText;
        public Color WorldText;
        public Color WorldMuted;
    }

    /// <summary>
    /// Pure rules of Tools > UI > Apply UI Skin: which role each node of the C-11/C-12 layout prefabs plays, and which
    /// text colours it replaces. No Unity objects, so they are unit tested in EditMode.
    /// </summary>
    public static class UiSkinRules
    {
        // Colours of the plain layout (UiBuildKit.TextColor / MutedTextColor). Only texts still using them are recoloured,
        // so colours B sets on purpose (warnings, upgrade preview, badges) stay.
        public static readonly Color LayoutText = new Color32(0x22, 0x22, 0x22, 0xFF);
        public static readonly Color LayoutMuted = new Color32(0x77, 0x77, 0x77, 0xFF);
        /// <summary>UiBuildKit.IconPlaceholderColor: grey boxes where B later puts hero/enemy icons and the banner art.</summary>
        public static readonly Color LayoutIconPlaceholder = new Color32(0xD8, 0xD8, 0xD2, 0xFF);
        private const float ColorTolerance = 0.02f;

        public static ImageRole ClassifyImage(ImageContext c)
        {
            if (c.IsFilled) return ImageRole.None; // Bar fills and cooldown overlays keep their white Filled sprite.
            if (c.Name == "RarityFrame") return ImageRole.RarityFrame;
            if (c.Name == "SelectedFrame") return ImageRole.SelectedFrame;
            if (c.Name == "Checkmark") return ImageRole.Checkmark;
            if (c.Name == "Box") return ImageRole.CheckBox;
            if (c.Name == "Handle") return ImageRole.SliderHandle;
            if (c.Name == "Fill" && c.ParentName == "FillArea") return ImageRole.SliderFill;
            if (c.IsIconPlaceholder) return ImageRole.IconPlaceholder;
            if (c.Name == "On" && c.ParentName.StartsWith("Star_")) return ImageRole.StarOn;
            if (c.Name.StartsWith("Star_") && c.ParentName == "Stars") return ImageRole.StarOff;
            if (c.IsButtonFace) return ImageRole.ButtonFace;
            if (c.ParentIsButtonFace && c.Name == "Background") return ImageRole.ButtonFill;
            if (c.ParentIsBar && c.Name == "Frame") return ImageRole.BarFrame;
            if (c.ParentIsBar && c.Name == "Track") return ImageRole.BarTrack;
            if (c.ParentName == "Slider" && c.Name == "Background") return ImageRole.BarFrame;
            if (c.Name == "Background" && c.ParentIsCanvas) return ImageRole.ScreenBackground;
            if (c.Name == "Frame") return ImageRole.Panel;
            if (c.Name != "Background") return ImageRole.None;
            if (c.HasRaritySibling) return ImageRole.CardFill;
            return c.HasFrameSibling ? ImageRole.PanelFill : ImageRole.TitleBar;
        }

        /// <summary>True when <paramref name="name"/> is in <paramref name="names"/> (primary / danger button lists of the theme).</summary>
        public static bool IsListed(string name, string[] names)
        {
            if (names == null) return false;
            for (int i = 0; i < names.Length; i++)
                if (name == names[i]) return true;
            return false;
        }

        /// <summary>
        /// New colour for a text that still uses a layout colour; false (leave it) for any other colour.
        /// Muted labels on buttons take the button colour too: grey is unreadable on a gem face.
        /// </summary>
        public static bool TryMapTextColor(Color current, TextSurface surface, SkinPalette palette, out Color mapped) =>
            TryMapTextColor(current, surface, palette, null, out mapped);

        /// <summary>
        /// Same, also recognising the colours of the <paramref name="previous"/> skin run, so changing a text colour in
        /// UiTheme and applying again updates texts that were already skinned.
        /// </summary>
        public static bool TryMapTextColor(Color current, TextSurface surface, SkinPalette palette, SkinPalette? previous, out Color mapped)
        {
            bool isText = Approximately(current, LayoutText);
            bool isMuted = Approximately(current, LayoutMuted);
            if (previous.HasValue)
            {
                SkinPalette p = previous.Value;
                isText |= Approximately(current, p.LeatherText) || Approximately(current, p.ParchmentText) ||
                          Approximately(current, p.ButtonText) || Approximately(current, p.WorldText);
                isMuted |= !isText && (Approximately(current, p.LeatherMuted) || Approximately(current, p.ParchmentMuted) ||
                                       Approximately(current, p.WorldMuted));
            }

            mapped = current;
            if (!isText && !isMuted) return false;

            switch (surface)
            {
                case TextSurface.Button: mapped = palette.ButtonText; break;
                case TextSurface.Parchment: mapped = isText ? palette.ParchmentText : palette.ParchmentMuted; break;
                case TextSurface.World: mapped = isText ? palette.WorldText : palette.WorldMuted; break;
                default: mapped = isText ? palette.LeatherText : palette.LeatherMuted; break;
            }

            return true;
        }

        /// <summary>True when <paramref name="color"/> is the layout icon placeholder grey or the skin's own placeholder colour.</summary>
        public static bool IsPlaceholderColor(Color color, Color skinPlaceholder) =>
            Approximately(color, LayoutIconPlaceholder) || Approximately(color, skinPlaceholder);

        private static bool Approximately(Color a, Color b) =>
            Mathf.Abs(a.r - b.r) < ColorTolerance && Mathf.Abs(a.g - b.g) < ColorTolerance &&
            Mathf.Abs(a.b - b.b) < ColorTolerance && Mathf.Abs(a.a - b.a) < ColorTolerance;
    }
}
