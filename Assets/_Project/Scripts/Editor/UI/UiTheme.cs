using UnityEngine;

namespace FateBastion.Editor.UI
{
    /// <summary>
    /// Sprites and colours of the UI skin (wood + parchment, Kenney UI Pack RPG Expansion). Read only by
    /// Tools > UI > Apply UI Skin; C tweaks it in the Inspector and applies again. Layout look, not balance numbers.
    /// </summary>
    [CreateAssetMenu(menuName = "Fate Bastion/UI Theme", fileName = "UiTheme")]
    public class UiTheme : ScriptableObject
    {
        [Header("Panels (9-slice)")]
        public Sprite panelFrame;        // panel_brown: wood frame of every box.
        public Sprite panelFillLight;    // panelInset_beige: parchment inside menu boxes.
        public Sprite panelFillDark;     // panelInset_brown: inside HUD boxes.
        [Tooltip("Gap between a box's wood frame and its parchment, in canvas units (matches the frame sprite border).")]
        public float panelFillInset = 10f;

        [Header("Buttons (9-slice)")]
        public Sprite button;            // buttonLong_brown
        public Sprite buttonPressed;     // buttonLong_brown_pressed
        public Sprite primaryButton;     // buttonLong_blue
        public Sprite primaryButtonPressed;
        public Sprite buttonDisabled;    // buttonLong_grey: shown when B turns the button off (not enough Gems...).
        [Tooltip("Button names (GameObject) that get the primary face: the main action of a screen.")]
        public string[] primaryButtonNames =
        {
            "PlayButton", "StartButton", "Pull1Button", "Pull10Button", "ConfirmButton", "ResumeButton", "UltimateButton",
        };

        [Header("Generated / other")]
        [Tooltip("White rounded box; tinted by rarity (B) or by the accent colour. Generated when empty.")]
        public Sprite roundedFrame;
        [Tooltip("Lobby background, rendered by Tools > UI > Render Lobby Background. Empty = dark colour only.")]
        public Sprite lobbyBackground;
        [Range(0f, 1f)] public float lobbyVignette = 0.75f;

        [Header("Colours")]
        public Color panelText = new Color32(0x3B, 0x2A, 0x1A, 0xFF);
        public Color panelMuted = new Color32(0x6E, 0x5A, 0x43, 0xFF);
        public Color darkPanelText = new Color32(0xFF, 0xF1, 0xD6, 0xFF);
        public Color darkPanelMuted = new Color32(0xD9, 0xC3, 0xA0, 0xFF);
        public Color buttonText = new Color32(0xFF, 0xF1, 0xD6, 0xFF);
        public Color primaryButtonText = Color.white;
        public Color worldText = new Color32(0xFF, 0xF1, 0xD6, 0xFF);
        public Color worldMuted = new Color32(0xE8, 0xD8, 0xB8, 0xFF);
        public Color worldOutline = new Color32(0x2A, 0x1A, 0x0E, 0xFF);
        public Color accent = new Color32(0xF2, 0xB5, 0x1F, 0xFF);
        public Color barFrame = new Color32(0x4A, 0x33, 0x22, 0xFF);
        public Color barTrack = new Color32(0x2B, 0x1E, 0x14, 0xFF);
        public Color screenBackground = new Color32(0x2B, 0x21, 0x18, 0xFF);

        [HideInInspector] public bool hasAppliedPalette;
        [HideInInspector] public Color appliedPanelText, appliedPanelMuted, appliedDarkText, appliedDarkMuted;
        [HideInInspector] public Color appliedButtonText, appliedPrimaryText, appliedWorldText, appliedWorldMuted;

        public SkinPalette Palette(PanelStyle style) => new SkinPalette
        {
            PanelText = style == PanelStyle.Dark ? darkPanelText : panelText,
            PanelMuted = style == PanelStyle.Dark ? darkPanelMuted : panelMuted,
            ButtonText = buttonText,
            PrimaryButtonText = primaryButtonText,
            WorldText = worldText,
            WorldMuted = worldMuted,
        };

        /// <summary>Palette written by the last apply, so texts already skinned can be recoloured.</summary>
        public SkinPalette? AppliedPalette(PanelStyle style)
        {
            if (!hasAppliedPalette) return null;
            return new SkinPalette
            {
                PanelText = style == PanelStyle.Dark ? appliedDarkText : appliedPanelText,
                PanelMuted = style == PanelStyle.Dark ? appliedDarkMuted : appliedPanelMuted,
                ButtonText = appliedButtonText,
                PrimaryButtonText = appliedPrimaryText,
                WorldText = appliedWorldText,
                WorldMuted = appliedWorldMuted,
            };
        }

        public void RememberAppliedPalette()
        {
            hasAppliedPalette = true;
            appliedPanelText = panelText;
            appliedPanelMuted = panelMuted;
            appliedDarkText = darkPanelText;
            appliedDarkMuted = darkPanelMuted;
            appliedButtonText = buttonText;
            appliedPrimaryText = primaryButtonText;
            appliedWorldText = worldText;
            appliedWorldMuted = worldMuted;
        }
    }
}
