using UnityEngine;
using UnityEngine.UI;

namespace SlimecowCore.UI.Kit
{
    // [CHANGED] Single source of every UI kit look value (tints, text colours, sizes, vanilla hover / press).
    // [SOURCE] Tints and button colours read from the game's UI (Slimecow UI dumps + the close button's ColorBlock,
    //          2026-11-21). Text colour approximated from screenshots (the dump doesn't record text colours).
    // [PERFORMANCE] Constants only.

    /// <summary>Look constants for the Slimecow UI kit. Change the look here, not in controls.</summary>
    public static class UiStyle
    {
        // ---- Tints (sprites are white / grey, so these are the final colours) -----------------------------------
        public static readonly Color WindowBlue = new Color32(0x36, 0xC2, 0xEC, 0xFF);   // window_layer00 in Options
        public static readonly Color PanelBlue = new Color32(0xBA, 0xEB, 0xF4, 0xFF);    // window_layer01
        public static readonly Color SlotTint = new Color32(0xDC, 0xFB, 0xF5, 0xFF);     // window_layer02 (New Game)
        public static readonly Color Pink = new Color32(0xEA, 0x61, 0x91, 0xFF);         // pink buttons, close button
        public static readonly Color TabIdle = new Color32(0x7F, 0xFD, 0xC9, 0xFF);      // tab_capsule
        public static readonly Color TabSelected = new Color32(0xFF, 0xF1, 0x38, 0xFF);  // tab SelectedImage
        public static readonly Color DropdownBlue = new Color32(0x61, 0x8B, 0xEA, 0xFF); // dropdowns
        public static readonly Color ScrollTrack = new Color32(0x08, 0xAB, 0xDB, 0xFF);  // scroll_back
        public static readonly Color ScrollHandle = new Color32(0x5C, 0xB5, 0xFF, 0xFF); // scroll_slider
        public static readonly Color MenuWhite = Color.white;                             // menu buttons, fields
        // [CHANGED] Slimepedia device (Mistress): yellow body, a blue glowing screen, lighter blue panels on it.
        public static readonly Color DeviceYellow = new Color32(0xFF, 0xD2, 0x3F, 0xFF);
        public static readonly Color DeviceScreen = new Color32(0x45, 0xBD, 0xEB, 0xFF); // was C6EEFF: read as white
        public static readonly Color DevicePanel = new Color32(0xA8, 0xE4, 0xF8, 0xFF);
        // [CHANGED] Device buttons (Mistress): orange at rest, green glow on hover, dark green pressed / selected.
        public static readonly Color FrameOrange = new Color32(0xFF, 0xA5, 0x3A, 0xFF);
        public static readonly Color FrameHover = new Color32(0x86, 0xE6, 0x7A, 0xFF);
        public static readonly Color FramePressed = new Color32(0x3E, 0x9E, 0x5A, 0xFF);
        // [CHANGED] Filter modes (Mistress): Exclude red, Off orange (FrameOrange), Include yellow, Contains green.
        public static readonly Color ModeOff = new Color32(0x7E, 0xD2, 0xF5, 0xFF);      // [CHANGED] blue (Mistress)
        public static readonly Color FilterFrame = new Color32(0x45, 0xBD, 0xEB, 0xFF);  // [CHANGED] the chips' own frame
        public static readonly Color DeviceCard = new Color32(0xD8, 0xF4, 0xFD, 0xFF);   // [CHANGED] page section cards
        public static readonly Color TileSelected = new Color32(0x2B, 0x5C, 0xA8, 0xFF); // [CHANGED] selected entry: dark blue
        public static readonly Color IntroHint = Color.white;                             // [CHANGED] "Hold Any Key To Skip"
        public static readonly Color IntroHintFill = new Color32(0x6E, 0x6E, 0x6E, 0xFF); // [CHANGED] its hold fill (darker)
        public static readonly Color TrendUp = new Color32(0x2E, 0x9E, 0x4A, 0xFF);       // [CHANGED] market: price rose
        public static readonly Color TrendDown = new Color32(0xD9, 0x43, 0x3F, 0xFF);     // [CHANGED] market: price fell
        public static readonly Color MapCard = new Color32(0x0F, 0x3B, 0x4F, 0xB3);      // [CHANGED] map info card: the map's sea, ~70 % (Mistress)
        public static readonly Color ModeExclude = new Color32(0xF0, 0x55, 0x55, 0xFF);
        public static readonly Color ModeInclude = new Color32(0xFF, 0xE1, 0x4D, 0xFF);
        public static readonly Color ModeContains = new Color32(0x72, 0xDD, 0x66, 0xFF);
        public static readonly Color SliderTrack = new Color32(0xD5, 0xDE, 0xE2, 0xFF);
        public static readonly Color SliderFill = Pink; // [CHANGED] slime pink (Mistress)
        // [CHANGED] Colour picker channel sliders (Mistress): each fill in its channel's colour.
        public static readonly Color ChannelRed = new Color32(0xE5, 0x39, 0x35, 0xFF);
        public static readonly Color ChannelGreen = new Color32(0x43, 0xA0, 0x47, 0xFF);
        public static readonly Color ChannelBlue = new Color32(0x1E, 0x88, 0xE5, 0xFF);
        public static readonly Color ChannelAlpha = new Color32(0x9E, 0x9E, 0x9E, 0xFF);
        public static readonly Color ModalShade = new Color(0f, 0f, 0f, 0.35f); // behind popups; click it to close

        /// <summary>[CHANGED] A darker shade of a tint (hold-button fill and keycap), same factor as vanilla "pressed".</summary>
        public static Color Darker(Color tint) => new Color(tint.r * Pressed.r, tint.g * Pressed.g, tint.b * Pressed.b, tint.a);

        // ---- Text ------------------------------------------------------------------------------------------------
        public const string FontName = "OpenSans SDF";                                      // the game's UI font
        public static readonly Color TextDark = new Color32(0x2D, 0x48, 0x55, 0xFF);        // labels, titles
        public static readonly Color TextLight = Color.white;                               // on pink / blue
        public const float TitleSize = 40f;
        public const float HeaderSize = 34f;
        public const float BodySize = 24f;
        public const float SmallSize = 20f;

        // ---- Vanilla button colours (ColorTint, multiplied with the tint) ---------------------------------------
        public static readonly Color Hover = new Color32(0xC8, 0xC8, 0xC8, 0xFF);    // 78.4 %
        public static readonly Color Pressed = new Color32(0xB0, 0xB0, 0xB0, 0xFF);  // 69 %
        public static readonly Color Disabled = new Color32(0x80, 0x80, 0x80, 0xFF); // 50 %
        public const float FadeSeconds = 0.1f;

        // ---- Motion (KitBounce / KitStagger) ---------------------------------------------------------------------
        // [CHANGED] Mistress: hover 1.05, press 0.95; intro = fade in while growing from 0.9, 0.04 s apart.
        public const float BounceHover = 1.05f;
        public const float BouncePress = 0.95f;
        public const float BounceIntroScale = 0.9f;
        public const float BounceIntroFade = 0.15f;
        public const float StaggerStep = 0.04f;
        public const float CascadeStep = 1f / 60f; // [CHANGED] replayed cascades: about one frame apart, like the build

        // ---- Draw order ------------------------------------------------------------------------------------------
        // [CHANGED] TMP_Dropdown gives open lists their own canvas at 30000; tooltips must be above them.
        public const int TooltipSorting = 30001;

        // ---- Sizes -----------------------------------------------------------------------------------------------
        public const float WindowTitleStrip = 76f; // [CHANGED] window title area: label height and drag strip
        public const float RowHeight = 50f;
        public const float ControlWidth = 300f;
        public const float CheckboxSize = 32f;
        public const float CheckmarkScale = 1.5f;                              // tick size vs. box (overflows)
        public static readonly Vector2 CheckmarkOffset = new Vector2(3f, 4f);  // nudge up-right
        public static readonly Vector2 IconButtonSize = new Vector2(54f, 36f); // e.g. the reset undo arrow
        public const float SliderTrackHeight = 20f;
        public const float SliderHandleWidth = 22f;
        public const float ScrollbarWidth = 30f;
        public const float Spacing = 16f;

        /// <summary>
        /// Corner size multipliers: the source sprites are large (28 px corners), so small controls scale their
        /// corners down via Image.pixelsPerUnitMultiplier (higher = smaller corners).
        /// </summary>
        public const float CornersLarge = 1f;   // windows, panels
        public const float CornersSmall = 2.5f; // checkboxes, fields, small panels
        public const float CornersCapsule = 3f; // capsule buttons at ~50 px height
        public const float CornersSliderFill = 2.8f; // [CHANGED] Slot's 28 px corners → 10 px = half the 20 px track: a capsule
        public const float CornersKeycap = 2f;
        public const float CornersBoxy = 0.5f; // [CHANGED] Boxy frames: their small art drawn at twice the size
        public const float BoxyArtMargin = 7f; // [CHANGED] Boxy art's transparent edge (px); ÷ corners = on screen

        // [CHANGED] Keycap sizes (Mistress: fixed constants so every keycap of a size looks identical).
        public const float KeycapHeight = 52f;          // window close keys and standalone keys
        public const float KeycapFontSize = 20f;
        public const float KeycapSmallHeight = 36f;     // keys inside buttons (e.g. hold-to-delete)
        public const float KeycapSmallFontSize = 14f;
        public const float ButtonKeycapInset = 18f;     // keycap inside a button: from the button's left end
        public const float ButtonKeycapGap = 10f;       // keycap inside a button: space before the button's text  // [CHANGED] keycaps: 8 px corners (16 px source looked round)

        /// <summary>Applies vanilla hover / press / disabled colours to a control.</summary>
        // [CHANGED] Phosphor slime's glow (Mistress's values): the selected core of Phosphor elements.
        public static readonly Color PhosphorGlowMiddle = new Color32(0xFC, 0xFD, 0x86, 0xFF);
        public static readonly Color PhosphorGlowOuter = new Color32(0xB2, 0xB2, 0xA1, 0xFF);
        public static readonly Color BoomCracks = new Color32(0xFF, 0xFF, 0x00, 0xFF);

        /// <summary>
        /// [CHANGED] Colour-tint transition in a slime's own state colours (system UI slime roles). The target graphic
        /// should be white (the colours are exact, not multiplied over a tint).
        /// </summary>
        public static void ApplySlimeTransition(Selectable selectable, SlimeColors slime)
        {
            selectable.transition = Selectable.Transition.ColorTint;
            var colors = selectable.colors;
            colors.normalColor = slime.Regular;
            colors.highlightedColor = slime.Highlighted;
            colors.selectedColor = slime.Highlighted; // keyboard / gamepad focus reads as hover
            colors.pressedColor = slime.Pressed;
            colors.disabledColor = slime.Disabled;
            colors.colorMultiplier = 1f;
            colors.fadeDuration = FadeSeconds;
            selectable.colors = colors;
        }

        public static void ApplyVanillaTransition(Selectable selectable)
        {
            selectable.transition = Selectable.Transition.ColorTint;
            var colors = selectable.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = Hover;
            colors.selectedColor = Hover;
            colors.pressedColor = Pressed;
            colors.disabledColor = Disabled;
            colors.colorMultiplier = 1f;
            colors.fadeDuration = FadeSeconds;
            selectable.colors = colors;
        }
    }

    /// <summary>
    /// [CHANGED] A slime's state colours for system UI (Mistress's slime roles, docs/plan.md): Pink = surfaces,
    /// Phosphor = actions / selected, Boom = danger. Values are Mistress's.
    /// </summary>
    public readonly struct SlimeColors
    {
        public readonly Color Regular, Highlighted, Pressed, Disabled;

        public SlimeColors(Color regular, Color highlighted, Color pressed, Color disabled)
        {
            Regular = regular; Highlighted = highlighted; Pressed = pressed; Disabled = disabled;
        }

        public static readonly SlimeColors Pink = new SlimeColors(
            new Color32(0xDB, 0x2E, 0x49, 0xFF), new Color32(0xFF, 0x73, 0x91, 0xFF),
            new Color32(0xE7, 0x4B, 0x73, 0xFF), new Color32(0x65, 0x01, 0x0D, 0xFF));

        public static readonly SlimeColors Phosphor = new SlimeColors(
            new Color32(0x86, 0x84, 0xCB, 0xFF), new Color32(0xC2, 0xBA, 0xE9, 0xFF),
            new Color32(0x5D, 0x5A, 0xB5, 0xFF), new Color32(0x3F, 0x3D, 0x79, 0xFF));

        public static readonly SlimeColors Boom = new SlimeColors(
            new Color32(0xDB, 0x01, 0x00, 0xFF), new Color32(0xFF, 0x5C, 0x00, 0xFF),
            new Color32(0xA5, 0x00, 0x00, 0xFF), new Color32(0x70, 0x00, 0x00, 0xFF));
    }
}
