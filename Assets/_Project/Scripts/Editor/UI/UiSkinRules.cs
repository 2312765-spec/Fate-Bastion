using UnityEngine;

namespace FateBastion.Editor.UI
{
    /// <summary>Panel look of one prefab: parchment on wood for menus, dark wood for the in-match HUD (less glare over the map).</summary>
    public enum PanelStyle { Light, Dark }

    /// <summary>What the UI skin does with one Image of a layout prefab (see <see cref="UiSkinRules.ClassifyImage"/>).</summary>
    public enum ImageRole
    {
        None,
        ButtonFace,
        ButtonFill,
        PanelFrame,
        PanelFill,
        SoloPanel,
        RarityFrame,
        SelectedFrame,
        BarFrame,
        BarTrack,
        ScreenBackground,
        Checkmark,
    }

    /// <summary>What a text sits on, which decides its colour after skinning.</summary>
    public enum TextSurface { Panel, Button, PrimaryButton, World }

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
        /// <summary>A sibling is named Frame or RarityFrame.</summary>
        public bool HasFrameSibling;
    }

    /// <summary>Colours the skin writes into the prefabs; built from <see cref="UiTheme"/>.</summary>
    public struct SkinPalette
    {
        public Color PanelText;
        public Color PanelMuted;
        public Color ButtonText;
        public Color PrimaryButtonText;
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
        private const float ColorTolerance = 0.02f;

        public static ImageRole ClassifyImage(ImageContext c)
        {
            if (c.IsFilled) return ImageRole.None; // Bar fills and cooldown overlays keep their white Filled sprite.
            if (c.Name == "RarityFrame") return ImageRole.RarityFrame;
            if (c.Name == "SelectedFrame") return ImageRole.SelectedFrame;
            if (c.Name == "Checkmark") return ImageRole.Checkmark;
            if (c.IsButtonFace) return ImageRole.ButtonFace;
            if (c.ParentIsButtonFace && c.Name == "Background") return ImageRole.ButtonFill;
            if (c.ParentIsBar && c.Name == "Frame") return ImageRole.BarFrame;
            if (c.ParentIsBar && c.Name == "Track") return ImageRole.BarTrack;
            if (c.ParentName == "Slider" && c.Name == "Background") return ImageRole.BarTrack;
            if (c.Name == "Background" && c.ParentIsCanvas) return ImageRole.ScreenBackground;
            if (c.Name == "Frame") return ImageRole.PanelFrame;
            if (c.Name == "Background") return c.HasFrameSibling ? ImageRole.PanelFill : ImageRole.SoloPanel;
            return ImageRole.None;
        }

        /// <summary>Button names that get the accent (blue) face: the main action of each screen.</summary>
        public static bool IsPrimaryButton(string name, string[] primaryNames)
        {
            if (primaryNames == null) return false;
            for (int i = 0; i < primaryNames.Length; i++)
                if (name == primaryNames[i]) return true;
            return false;
        }

        /// <summary>
        /// New colour for a text that still uses a layout colour; false (leave it) for any other colour.
        /// Muted texts on buttons take the button colour too: a grey label is unreadable on wood.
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
                isText |= Approximately(current, p.PanelText) || Approximately(current, p.ButtonText) ||
                          Approximately(current, p.PrimaryButtonText) || Approximately(current, p.WorldText);
                isMuted |= !isText && (Approximately(current, p.PanelMuted) || Approximately(current, p.WorldMuted));
            }

            mapped = current;
            if (!isText && !isMuted) return false;

            switch (surface)
            {
                case TextSurface.Button: mapped = palette.ButtonText; break;
                case TextSurface.PrimaryButton: mapped = palette.PrimaryButtonText; break;
                case TextSurface.World: mapped = isText ? palette.WorldText : palette.WorldMuted; break;
                default: mapped = isText ? palette.PanelText : palette.PanelMuted; break;
            }

            return true;
        }

        private static bool Approximately(Color a, Color b) =>
            Mathf.Abs(a.r - b.r) < ColorTolerance && Mathf.Abs(a.g - b.g) < ColorTolerance &&
            Mathf.Abs(a.b - b.b) < ColorTolerance && Mathf.Abs(a.a - b.a) < ColorTolerance;
    }
}
