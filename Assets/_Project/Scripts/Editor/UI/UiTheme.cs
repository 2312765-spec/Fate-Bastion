using UnityEngine;

namespace FateBastion.Editor.UI
{
    /// <summary>
    /// Sprites and colours of the UI skin (leather, metal and gems: MELLE's Fantasy GUI, CC0). Read only by
    /// Tools > UI > Apply UI Skin; C tweaks it in the Inspector and applies again. Layout look, not balance numbers.
    /// </summary>
    [CreateAssetMenu(menuName = "Fate Bastion/UI Theme", fileName = "UiTheme")]
    public class UiTheme : ScriptableObject
    {
        [Header("Boxes (9-slice)")]
        [Tooltip("Leather box with a metal rim: every framed panel, and the HUD cards.")]
        public Sprite panel;
        [Tooltip("Inside the rarity rim of lobby cards (hero card).")]
        public Sprite parchment;
        [Tooltip("Strip without a frame (lobby TopBar).")]
        public Sprite titleBar;
        [Tooltip("Gap between a card's rarity rim and its fill, in canvas units.")]
        public float rarityRim = 5f;

        [Header("Buttons (9-slice gems; *Hi = hover/pressed face)")]
        public Sprite button;
        public Sprite buttonHi;
        public Sprite primaryButton;
        public Sprite primaryButtonHi;
        public Sprite dangerButton;
        public Sprite dangerButtonHi;
        public Sprite buttonDisabled;
        [Tooltip("Button names (GameObject) with the gold face: the main action of a screen.")]
        public string[] primaryButtonNames =
        {
            "PlayButton", "StartButton", "Pull1Button", "Pull10Button", "ConfirmButton", "ResumeButton", "UltimateButton",
        };
        [Tooltip("Button names with the red face: leave, cancel, sell.")]
        public string[] dangerButtonNames = { "QuitButton", "CancelButton", "SellButton", "LobbyButton" };

        [Header("Small pieces")]
        public Sprite barFrame;          // slider_track: metal pill around bars and sliders.
        public Sprite sliderHandle;
        public Sprite checkBox;
        public Sprite checkmark;
        public Sprite star;
        [Tooltip("White rounded box; tinted by rarity (B), by the accent colour or as a bar track. Generated when empty.")]
        public Sprite roundedFrame;

        [Header("Lobby background")]
        [Tooltip("Rendered by Tools > UI > Render Lobby Background. Empty = dark colour only.")]
        public Sprite lobbyBackground;
        [Tooltip("Multiplied into the picture: darker and warmer so the leather boxes stand out.")]
        public Color lobbyTint = new Color32(0xB8, 0xA8, 0x98, 0xFF);
        [Range(0f, 1f)] public float lobbyVignette = 0.75f;

        [Header("Colours")]
        public Color leatherText = new Color32(0xFF, 0xEB, 0xC8, 0xFF);
        public Color leatherMuted = new Color32(0xD2, 0xB4, 0x8C, 0xFF);
        public Color parchmentText = new Color32(0x3B, 0x2A, 0x1A, 0xFF);
        public Color parchmentMuted = new Color32(0x6E, 0x5A, 0x43, 0xFF);
        public Color buttonText = Color.white;
        public Color worldText = new Color32(0xFF, 0xF1, 0xD6, 0xFF);
        public Color worldMuted = new Color32(0xE8, 0xD8, 0xB8, 0xFF);
        public Color outline = new Color32(0x1E, 0x12, 0x0A, 0xFF);
        public Color accent = new Color32(0xF2, 0xB5, 0x1F, 0xFF);
        public Color barTrack = new Color32(0x1C, 0x14, 0x10, 0xFF);
        [Tooltip("Castle HP bar fill: deep enough for the light bar text to read on it (the layout's pastel green was not).")]
        public Color castleBarFill = new Color32(0x3E, 0x8E, 0x3A, 0xFF);
        public Color starOff = new Color32(0x3A, 0x30, 0x2A, 0xFF);
        [Tooltip("Empty icon slots (hero/enemy icons, banner art) until B fills them.")]
        public Color iconPlaceholder = new Color(0f, 0f, 0f, 0.35f);
        [Tooltip("Outline thickness of text on gems, the map and the lobby picture (TMP units, 0-1).")]
        [Range(0f, 0.5f)] public float outlineWidth = 0.26f;
        public Color screenBackground = new Color32(0x2B, 0x21, 0x18, 0xFF);

        [Header("Deck icons (heroes were hard to see at the layout's 64/72 px)")]
        [Tooltip("Hero icon side in the HUD DeckSlot, px. The slot's texts move right to make room.")]
        [Min(32f)] public float deckSlotIconSize = 80f;
        [Tooltip("Hero icon side in the Level Select deck preview, px.")]
        [Min(32f)] public float deckPreviewIconSize = 104f;
        [Tooltip("Parchment strip behind the Level Select deck preview, so dark heroes stand out from the leather.")]
        public Color deckPreviewBacking = new Color(1f, 1f, 1f, 0.9f);

        [HideInInspector] public bool hasAppliedPalette;
        [HideInInspector] public SkinPaletteData applied;

        public SkinPalette Palette => new SkinPalette
        {
            LeatherText = leatherText, LeatherMuted = leatherMuted,
            ParchmentText = parchmentText, ParchmentMuted = parchmentMuted,
            ButtonText = buttonText, WorldText = worldText, WorldMuted = worldMuted,
        };

        /// <summary>Palette written by the last apply, so texts already skinned can be recoloured.</summary>
        public SkinPalette? AppliedPalette => hasAppliedPalette ? applied.ToPalette() : (SkinPalette?)null;

        public void RememberAppliedPalette()
        {
            hasAppliedPalette = true;
            applied = SkinPaletteData.From(Palette);
        }
    }

    /// <summary>Serializable copy of <see cref="SkinPalette"/> kept in the theme asset.</summary>
    [System.Serializable]
    public struct SkinPaletteData
    {
        public Color leatherText, leatherMuted, parchmentText, parchmentMuted, buttonText, worldText, worldMuted;

        public static SkinPaletteData From(SkinPalette p) => new SkinPaletteData
        {
            leatherText = p.LeatherText, leatherMuted = p.LeatherMuted, parchmentText = p.ParchmentText,
            parchmentMuted = p.ParchmentMuted, buttonText = p.ButtonText, worldText = p.WorldText, worldMuted = p.WorldMuted,
        };

        public SkinPalette ToPalette() => new SkinPalette
        {
            LeatherText = leatherText, LeatherMuted = leatherMuted, ParchmentText = parchmentText,
            ParchmentMuted = parchmentMuted, ButtonText = buttonText, WorldText = worldText, WorldMuted = worldMuted,
        };
    }
}
