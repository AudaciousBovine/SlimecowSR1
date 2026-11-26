// [TEMPORARY] Restructure (2026-11-25): the parts of the old UI/Kit/UiStyle.cs that did not go into UI/UIStyle/UIStyle.cs.
// Not compiled (Legacy/). Each section waits for its owner (docs/plan.md → "Core folder structure" → "Colours and state
// colouring"); move a section out when its owner comes back, and delete this file once it is empty.
// Dropped as unused: IconButtonSize, SliderTrack, SliderFill, PhosphorGlowOuter. Dropped by decision: the SlimeColors
// struct (duplicated Unity's ColorBlock; Mistress, 2026-11-25).
// Legacy code still references these as UiStyle.X / SlimeColors.X: rewrite those uses as each owner comes back.

using UnityEngine;
using UnityEngine.UI;

namespace SlimecowCore.UI.Kit
{
    internal static class UiStyleLeftovers
    {
        // ==== → Colour presets (built-in, grouped; screen-only ones hidden from the picker) ========================
        // [SOURCE] Vanilla tints read from the game's UI (Slimecow UI dumps + the close button's ColorBlock, 2026-11-21).
        // Slime values are Mistress's.

        // -- Slimes (system theme roles: Pink = surfaces / actions, Phosphor = controls, Boom = danger)
        public static readonly Color PinkBase = new Color32(0xFF, 0x73, 0x91, 0xFF);     // Pink Regular (Mistress)
        public static readonly Color PhosphorBase = new Color32(0x86, 0x85, 0xCB, 0xFF); // Phosphor base (Mistress: 8685CB)
        public static readonly Color PhosphorGlowMiddle = new Color32(0xFC, 0xFD, 0x86, 0xFF); // Phosphor core: selected
        public static readonly Color BoomBase = new Color32(0xD8, 0x01, 0x00, 0xFF);     // Boom Regular (Mistress)
        public static readonly Color BoomCracks = new Color32(0xFF, 0xFF, 0x00, 0xFF);   // hold-button cracks
        // Surfaces: derived from the window colour by default (panel = Lighten 0.56, row = Lighten 0.78), theme can override.
        // Old: SurfaceWindow = PinkBase; SurfacePanel = FFC2CF; SurfaceRow = FFE0E7 (slots, cards, rows).
        // Old SlimeColors.Row = row pink at rest, Pink hover / pressed / disabled (dropdown items, key slots).

        // -- Text
        public static readonly Color TextDark = new Color32(0x5A, 0x12, 0x2A, 0xFF);     // plum on pink
        public static readonly Color DeviceText = new Color32(0x2D, 0x48, 0x55, 0xFF);   // device text (the old slate)
        public static readonly Color TextLight = Color.white;                            // on pink / blue

        // -- Vanilla (were the built-in presets "Window Blue", "Panel Blue", "Tab Green", "Tab Yellow", "Dropdown Blue")
        public static readonly Color WindowBlue = new Color32(0x36, 0xC2, 0xEC, 0xFF);   // window_layer00 in Options
        public static readonly Color PanelBlue = new Color32(0xBA, 0xEB, 0xF4, 0xFF);    // window_layer01
        public static readonly Color Pink = new Color32(0xEA, 0x61, 0x91, 0xFF);         // vanilla pink buttons, close button
        public static readonly Color TabIdle = new Color32(0x7F, 0xFD, 0xC9, 0xFF);      // tab_capsule
        public static readonly Color TabSelected = new Color32(0xFF, 0xF1, 0x38, 0xFF);  // tab SelectedImage
        public static readonly Color DropdownBlue = new Color32(0x61, 0x8B, 0xEA, 0xFF); // dropdowns
        public static readonly Color ScrollTrack = new Color32(0x08, 0xAB, 0xDB, 0xFF);  // scroll_back
        public static readonly Color ScrollHandle = new Color32(0x5C, 0xB5, 0xFF, 0xFF); // scroll_slider
        public static readonly Color MenuWhite = Color.white;                             // menu buttons, fields, tooltips

        // -- Device (Slimepedia; fixed in every theme)
        public static readonly Color DeviceYellow = new Color32(0xFF, 0xD2, 0x3F, 0xFF); // body
        public static readonly Color DeviceScreen = new Color32(0x45, 0xBD, 0xEB, 0xFF); // glowing screen (was C6EEFF: read as white)
        public static readonly Color DevicePanel = new Color32(0xA8, 0xE4, 0xF8, 0xFF);
        public static readonly Color DeviceCard = new Color32(0xD8, 0xF4, 0xFD, 0xFF);   // page section cards
        public static readonly Color FrameOrange = new Color32(0xFF, 0xA5, 0x3A, 0xFF);  // device buttons at rest
        public static readonly Color FrameHover = new Color32(0x86, 0xE6, 0x7A, 0xFF);   // green glow on hover
        public static readonly Color FramePressed = new Color32(0x3E, 0x9E, 0x5A, 0xFF); // dark green pressed / selected
        public static readonly Color TileSelected = new Color32(0x2B, 0x5C, 0xA8, 0xFF); // selected entry: dark blue
        public static readonly Color FilterFrame = new Color32(0x45, 0xBD, 0xEB, 0xFF);  // the chips' own frame (same value as DeviceScreen)
        // Filter modes (Mistress): Exclude red, Off blue, Include yellow, Contains green.
        public static readonly Color ModeExclude = new Color32(0xF0, 0x55, 0x55, 0xFF);
        public static readonly Color ModeOff = new Color32(0x7E, 0xD2, 0xF5, 0xFF);
        public static readonly Color ModeInclude = new Color32(0xFF, 0xE1, 0x4D, 0xFF);
        public static readonly Color ModeContains = new Color32(0x72, 0xDD, 0x66, 0xFF);
        public static readonly Color MapCard = new Color32(0x0F, 0x3B, 0x4F, 0xB3);      // map info card: the map's sea, ~70 % (Mistress)

        // -- Screen-only (hidden from the picker)
        public static readonly Color TrendUp = new Color32(0x2E, 0x9E, 0x4A, 0xFF);      // market: price rose
        public static readonly Color TrendDown = new Color32(0xD9, 0x43, 0x3F, 0xFF);    // market: price fell
        public static readonly Color IntroHint = Color.white;                             // "Hold Any Key To Skip"
        public static readonly Color IntroHintFill = new Color32(0x6E, 0x6E, 0x6E, 0xFF); // its hold fill (darker)
        public static readonly Color ChannelRed = new Color32(0xE5, 0x39, 0x35, 0xFF);   // colour picker channel sliders
        public static readonly Color ChannelGreen = new Color32(0x43, 0xA0, 0x47, 0xFF);
        public static readonly Color ChannelBlue = new Color32(0x1E, 0x88, 0xE5, 0xFF);
        public static readonly Color ChannelAlpha = new Color32(0x9E, 0x9E, 0x9E, 0xFF);
        public static readonly Color ModalShade = new Color(0f, 0f, 0f, 0.35f);          // behind popups; click it to close
        // Mouse icons (greyscale base + click overlay, tinted per menu; Mistress). System: Pink mouse, pressed part white.
        // Device: white mouse, pressed part in the device orange.
        public static readonly Color MouseSystemBase = new Color32(0xFF, 0x99, 0xAF, 0xFF); // = Pink derived hover (base art brightened at load)
        public static readonly Color MouseSystemClick = Color.white;
        public static readonly Color MouseDeviceBase = Color.white;
        public static readonly Color MouseDeviceClick = FrameOrange;

        // ==== → UIStateColoring (behavior) ==========================================================================
        // Vanilla button colours (ColorTint, multiplied with the tint): an explicit state set.
        public static readonly Color Hover = new Color32(0xC8, 0xC8, 0xC8, 0xFF);    // 78.4 %
        public static readonly Color Pressed = new Color32(0xB0, 0xB0, 0xB0, 0xFF);  // 69 %
        public static readonly Color Disabled = new Color32(0x80, 0x80, 0x80, 0xFF); // 50 %
        public const float FadeSeconds = 0.1f;

        // Derived states: one fixed set of amounts (Mistress). Lighten = blend toward white; Darken = toward black.
        // Values match the pink set Mistress approved (FF7391: hover FF99AF, pressed E06580, disabled 6B303D,
        // panel FFC2CF, row FFE0E7).
        public const float HighlightLighten = 0.27f; // hover / keyboard focus
        public const float PressedDarken = 0.12f;
        public const float DisabledDarken = 0.58f;
        public const float PanelLighten = 0.56f;     // inner panels (surfaces)
        public const float RowLighten = 0.78f;       // rows, cards, slots (surfaces)

        public static Color Lighten(Color c, float amount) => Color.Lerp(c, Color.white, amount);

        public static Color Darken(Color c, float amount)
        {
            var d = Color.Lerp(c, Color.black, amount);
            d.a = c.a;
            return d;
        }

        /// <summary>A darker shade of a tint (hold-button fill and keycap), same factor as vanilla "pressed".</summary>
        public static Color Darker(Color tint) => new Color(tint.r * Pressed.r, tint.g * Pressed.g, tint.b * Pressed.b, tint.a);

        // Old ApplySlimeTransition: ColorTint with normal / highlighted / selected (= highlighted) / pressed / disabled,
        // colorMultiplier 1, FadeSeconds. The target graphic is white so the colours are exact.
        // Old ApplyVanillaTransition: the same with white / Hover / Hover / Pressed / Disabled.
        public static void ApplyTransition(Selectable selectable, Color normal, Color hover, Color pressed, Color disabled)
        {
            selectable.transition = Selectable.Transition.ColorTint;
            var colors = selectable.colors;
            colors.normalColor = normal;
            colors.highlightedColor = hover;
            colors.selectedColor = hover; // keyboard / gamepad focus reads as hover
            colors.pressedColor = pressed;
            colors.disabledColor = disabled;
            colors.colorMultiplier = 1f;
            colors.fadeDuration = FadeSeconds;
            selectable.colors = colors;
        }

        // ==== → UIOutline (add-on) ==================================================================================
        public static readonly Color WindowOutline = Color.white;   // solid outline around system windows (Mistress)
        public const float WindowOutlineWidth = 6f;
        public static readonly Color SelectedOutline = Color.white; // selected tab (Mistress)
        public const float SelectedOutlineWidth = 3f;

        // ==== → Elements / behaviors ================================================================================
        // Window
        public const float CloseKeyInset = 16f;    // Esc key inside a window's top-right corner (Mistress)
        public const float WindowTitleStrip = 76f; // window title area: label height and drag strip
        // Checkbox
        public const float CheckboxSize = 48f;     // big enough to hold the Pink slime (Mistress; was 32)
        public const float CheckmarkInset = 1f;    // box edge to the (cropped) Pink slime (Mistress: fill the box)
        // Revert icon: the Boom slime, same size as the checkbox slime
        public static readonly Vector2 RevertIconSize = new Vector2(CheckboxSize - 2f * CheckmarkInset, CheckboxSize - 2f * CheckmarkInset);
        // Slider
        public const float SliderTrackHeight = 20f;
        public const float SliderHandleWidth = 22f;
        public const float CornersSliderFill = 2.8f; // Slot's 28 px corners → 10 px = half the 20 px track: a capsule
        // Scrollbar
        public const float ScrollbarWidth = 30f;
        // Keycaps (Mistress: fixed so every keycap of a size looks identical)
        public const float KeycapHeight = 52f;      // window close keys and standalone keys
        public const float KeycapFontSize = 20f;
        public const float KeycapSmallHeight = 36f; // keys inside buttons (e.g. hold-to-delete)
        public const float KeycapSmallFontSize = 14f;
        public const float ButtonKeycapInset = 18f; // keycap inside a button: from the button's left end
        public const float ButtonKeycapGap = 10f;   // keycap inside a button: space before the button's text
        // Tooltip: TMP_Dropdown gives open lists their own canvas at 30000; tooltips must be above them.
        public const int TooltipSorting = 30001;
        // Bounce / stagger / cascade (Mistress: hover 1.05, press 0.95; intro = fade in while growing from 0.9, 0.04 s apart)
        public const float BounceHover = 1.05f;
        public const float BouncePress = 0.95f;
        public const float BounceIntroScale = 0.9f;
        public const float BounceIntroFade = 0.15f;
        public const float StaggerStep = 0.04f;
        public const float CascadeStep = 1f / 60f; // replayed cascades: about one frame apart, like the build

        // ==== → VanillaFonts ========================================================================================
        public const string FontName = "OpenSans SDF"; // the game's UI font
    }
}
