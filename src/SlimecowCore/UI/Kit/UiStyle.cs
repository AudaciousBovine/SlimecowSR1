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
        // [CHANGED] System UI surfaces in the Pink slime (Mistress, 2026-11-24): window body = Pink Regular; panel and
        // row are lighter pinks derived from it (readable under text). The vanilla blues above stay as colour presets.
        public static readonly Color PinkBase = new Color32(0xFF, 0x73, 0x91, 0xFF);     // Pink Regular (Mistress)
        public static readonly Color BoomBase = new Color32(0xD8, 0x01, 0x00, 0xFF);     // Boom Regular (Mistress)
        public static readonly Color PhosphorBase = new Color32(0x86, 0x85, 0xCB, 0xFF); // Phosphor base (Mistress: 8685CB)
        public static readonly Color SurfaceWindow = PinkBase;
        public static readonly Color SurfacePanel = ColorStates.Lighten(PinkBase, ColorStates.PanelLighten);
        public static readonly Color SurfaceRow = ColorStates.Lighten(PinkBase, ColorStates.RowLighten); // slots, cards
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
        // [CHANGED] Mouse icons (greyscale base + click overlay, tinted per menu; Mistress). System: a Pink mouse with the
        // pressed part in white. Device: a white mouse with the pressed part in the device orange.
        public static readonly Color MouseSystemBase = new Color32(0xFF, 0x99, 0xAF, 0xFF); // Pink Highlighted (base art is brightened at load)
        public static readonly Color MouseSystemClick = Color.white; // [CHANGED] Mistress: the pressed part stays white
        public static readonly Color MouseDeviceBase = Color.white;
        public static readonly Color MouseDeviceClick = FrameOrange;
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
        public static readonly Color TextDark = new Color32(0x5A, 0x12, 0x2A, 0xFF);        // [CHANGED] plum on pink (was slate)
        public static readonly Color DeviceText = new Color32(0x2D, 0x48, 0x55, 0xFF);      // [CHANGED] device text (the old slate)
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
        public const float CloseKeyInset = 16f;   // [CHANGED] Esc key inside a window's top-right corner (Mistress)
        public const float WindowTitleStrip = 76f; // [CHANGED] window title area: label height and drag strip
        public const float RowHeight = 50f;
        public const float ControlWidth = 300f;
        public const float CheckboxSize = 48f;     // [CHANGED] big enough to hold the Pink slime (Mistress; was 32)
        public const float CheckmarkInset = 1f;    // [CHANGED] padding between the box edge and the (cropped) Pink slime (Mistress: fill the box)
        public static readonly Vector2 RevertIconSize = new Vector2(CheckboxSize - 2f * CheckmarkInset, CheckboxSize - 2f * CheckmarkInset); // [CHANGED] the Boom slime revert icon, same size as the checkbox slime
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
        public static readonly Color SelectedOutline = Color.white;  // [CHANGED] selected tab (Mistress)
        public const float SelectedOutlineWidth = 3f;
        public static readonly Color WindowOutline = Color.white;  // [CHANGED] solid outline around system windows (Mistress)
        public const float WindowOutlineWidth = 6f;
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

        /// <summary>A slime's states derived from one base colour by the <see cref="ColorStates"/> amounts.</summary>
        public static SlimeColors FromBase(Color regular) => new SlimeColors(regular,
            ColorStates.Lighten(regular, ColorStates.HighlightLighten),
            ColorStates.Darken(regular, ColorStates.PressedDarken),
            ColorStates.Darken(regular, ColorStates.DisabledDarken));

        // [CHANGED] Derived from their base colours (Mistress, 2026-11-24).
        public static readonly SlimeColors Pink = FromBase(UiStyle.PinkBase);
        public static readonly SlimeColors Phosphor = FromBase(UiStyle.PhosphorBase);
        public static readonly SlimeColors PhosphorCore = FromBase(UiStyle.PhosphorGlowMiddle); // selected (Mistress)
        /// <summary>[CHANGED] Rows you click inside a panel (dropdown items, key slots): row pink, Pink hover / press.</summary>
        public static readonly SlimeColors Row = new SlimeColors(UiStyle.SurfaceRow, Pink.Highlighted, Pink.Pressed, Pink.Disabled);

        public static readonly SlimeColors Boom = FromBase(UiStyle.BoomBase); // [CHANGED] derived (Mistress: D80100)
    }

    /// <summary>
    /// [CHANGED] How far each state / surface sits from a base colour (Mistress: one place for the amounts).
    /// Lighten = blend toward white by the amount; Darken = blend toward black (multiply by 1 - amount). Values match
    /// the pink set Mistress approved (FF7391: hover FF99AF, pressed E06580, disabled 6B303D, panel FFC2CF, row FFE0E7).
    /// </summary>
    public static class ColorStates
    {
        public const float HighlightLighten = 0.27f; // hover / keyboard focus
        public const float PressedDarken = 0.12f;
        public const float DisabledDarken = 0.58f;
        public const float PanelLighten = 0.56f;     // inner panels
        public const float RowLighten = 0.78f;       // rows, cards, slots

        public static Color Lighten(Color c, float amount) => Color.Lerp(c, Color.white, amount);

        public static Color Darken(Color c, float amount)
        {
            var d = Color.Lerp(c, Color.black, amount);
            d.a = c.a;
            return d;
        }
    }
}
