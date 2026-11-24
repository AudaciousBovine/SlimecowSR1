using SlimecowCore.Settings;
using UnityEngine;

namespace SlimecowCore
{
    // [CHANGED] Core's settings in the JSON system (SRML/Config/slimecow_core/settings.json). The one-time import
    // from the old SRML settings.ini is done and removed; Config.cs is gone, so SRML no longer reads the ini.
    // [PERFORMANCE] Static fields, created once; reading .Value is a field read.

    internal static class ModSettings
    {
        internal const string ModId = "slimecow_core";
        private const string Debug = "Debug"; // [CHANGED] own subtab (Mistress)
        private const string Fps = "FPS Counter";
        private const string MainMenu = "Main Menu"; // [CHANGED]
        private const string Gameplay = "Gameplay"; // [CHANGED] subtab for in-game QoL (new game intro)
        private const string Interface = "Interface"; // [CHANGED] subtab for the UI's look (Mistress)

        // Explicit static constructor: removes `beforefieldinit`, so the fields below initialise exactly on first use
        // (after Main.Log exists) instead of whenever the runtime likes (Mono did it before PreLoad ran).
        static ModSettings() { }

        // Group must be declared first: static fields initialise in order.
        internal static readonly SettingsGroup Group = CoreSettings.For(ModId, Main.Log);

        internal static readonly BoolSetting FpsEnabled = Group.Bool("fpsCounterEnabled", true,
            "Show FPS counter", "Frames per second overlay, in menus and in game.", Fps).InSection("Display");

        internal static readonly EnumSetting<ScreenAnchor> FpsAnchor = Group.Enum("fpsAnchor", ScreenAnchor.TopLeft,
            "Position", "Screen corner or edge the counter sticks to.", Fps).InSection("Position");

        internal static readonly FloatSetting FpsPaddingX = Group.Float("fpsPaddingX", 10f, 0f, 500f, 1f,
            "Horizontal padding", "Pixels from the screen edge.", Fps).InSection("Position");

        internal static readonly FloatSetting FpsPaddingY = Group.Float("fpsPaddingY", 10f, 0f, 500f, 1f,
            "Vertical padding", "Pixels from the screen edge.", Fps).InSection("Position");

        internal static readonly FloatSetting FpsScale = Group.Float("fpsScale", 1f, 0.25f, 5f, 0.05f,
            "Text size", "Size multiplier.", Fps).InSection("Text");

        internal static readonly FloatSetting FpsUpdateInterval = Group.Float("fpsUpdateInterval", 0.5f, 0.1f, 5f, 0.1f,
            "Update interval", "Seconds between refreshes.", Fps).InSection("Display");

        internal static readonly BoolSetting FpsShowFrameTime = Group.Bool("fpsShowFrameTime", false,
            "Show frame time", "Also show milliseconds per frame.", Fps).InSection("Display");

        internal static readonly ColorSetting FpsColor = Group.Color("fpsColor", Color.white,
            "Text colour", null, Fps).InSection("Text");

        internal static readonly BoolSetting FpsBold = Group.Bool("fpsBold", true,
            "Bold", null, Fps).InSection("Text");

        internal static readonly FloatSetting FpsOutlineWidth = Group.Float("fpsOutlineWidth", 0.2f, 0f, 1f, 0.05f,
            "Outline width", "0 = no outline.", Fps).InSection("Outline");

        internal static readonly ColorSetting FpsOutlineColor = Group.Color("fpsOutlineColor", Color.white,
            "Outline colour", null, Fps).InSection("Outline");

        // [CHANGED] The toggle key, here and under Controls → Other (Mistress). The game saves it, not this file.
        internal static readonly KeyBindSetting FpsToggleKey = Group.KeyBind("fpsToggleKey",
                KeyBindSetting.Named(Features.FpsCounter.BindingId), Features.FpsCounter.BindingLabel,
                "Shows / hides the counter. Right-click a key to clear it.", Fps)
            .WithLabelKey(Features.FpsCounter.BindingLabelKey).InSection("Display")
            .ShowIn(CoreSettings.ControlsTab, ControlSettings.Other, ControlSettings.Shortcuts); // [CHANGED] header

        // [CHANGED] Dropdown of the game's fonts; stored as the font name, so existing files still load.
        internal static readonly StringSetting FpsFontName = Group.String("fpsFontName", GameFonts.OpenSans,
            "Font", "One of the game's fonts. Open Sans is the game's UI font.", Fps)
            .WithChoices(GameFonts.Names, GameFonts.Labels).InSection("Text");

        // [CHANGED] Main menu (Mistress). Off by default: the SR2 announcement is only removed if the player chooses
        // to (out of respect for Monomi Park's new game). Also shown under Main Settings → General.
        // [CHANGED] Slimecow's pink bubble buttons on the main menu (Mistress; default on). Off = the game's own.
        internal static readonly BoolSetting BubbleMenuButtons = Group.Bool("bubbleMenuButtons", true,
            "Main Menu Buttons", "Pink bubble buttons on the main menu. Off: the game's original buttons.", MainMenu)
            .ShowIn(CoreSettings.MainTab, "General", MainMenu);

        // [CHANGED] Main menu logo (Mistress): the game's or one of the Slimecow versions. Stored as the sprite name
        // ("" = the game's own), so more versions are one entry each in MenuButtons.TitleNames / TitleLabels.
        internal static readonly StringSetting Title = Group.String("title", UI.UiSprites.TitleLogo,
            "Title", "The logo on the main menu.", MainMenu)
            .WithChoices(UI.MenuButtons.TitleNames, UI.MenuButtons.TitleLabels)
            .ShowIn(CoreSettings.MainTab, "General", MainMenu);

        // [CHANGED] Main menu background (Mistress): the 3D scene, or only the loading image (no 3D rendered). Live.
        // [CHANGED] Now a list of images (Mistress); stored as names, "Static" = Slime Rancher (older files still load).
        internal static readonly StringSetting MenuBackground = Group.String("menuBackground", UI.MenuBackgrounds.Animated,
                "Menu Background",
                "Animated: the 3D scene. The others: a still picture only (lighter on the graphics card). Random: a new " +
                "one each time. Day Sync: the ranch at your local time of day.", MainMenu)
            .WithChoices(UI.MenuBackgrounds.Values, UI.MenuBackgrounds.Labels)
            .ShowIn(CoreSettings.MainTab, "General", MainMenu);

        // [CHANGED] Bounce on hover / press and a staggered intro for the menu buttons and language selector (Mistress).
        internal static readonly BoolSetting MenuAnimations = Group.Bool("menuAnimations", true,
            "Menu Animations", "Buttons bounce when hovered or pressed and appear one after another.", MainMenu)
            .ShowIn(CoreSettings.MainTab, "General", MainMenu);

        // [CHANGED] Shown under Main Settings → General in a "Main Menu" section; short labels (Mistress).
        internal static readonly BoolSetting HideSr2Advert = Group.Bool("hideSr2Advert", false,
            "Hide Advertisement", "Hides the Slime Rancher 2 announcement (\"Available Now!\") on the main menu.", MainMenu)
            .ShowIn(CoreSettings.MainTab, "General", MainMenu);

        internal static readonly BoolSetting HideMenuLinks = Group.Bool("hideMenuLinks", false,
            "Hide Links", "Hides the media links (forum and support) on the main menu.", MainMenu)
            .ShowIn(CoreSettings.MainTab, "General", MainMenu);

        // [CHANGED] Movable button column and language selector (Mistress): Core tab only (no ShowIn). The language
        // selector's placement applies in every menu (it is shared).
        internal static readonly UI.PlacementSettings MenuButtonsPlacement =
            new UI.PlacementSettings(Group, "menuButtons", "Menu Buttons", MainMenu, UI.HorizontalAnchor.Center);
        internal static readonly UI.PlacementSettings LanguagePlacement =
            new UI.PlacementSettings(Group, "languageSelector", "Language Selector", MainMenu, UI.HorizontalAnchor.Left);

        // [CHANGED] New game intro (Mistress): always skippable (hold any key); this skips it entirely.
        // [CHANGED] Checkbox / revert icons (Mistress): the slimes (Pink = on, Boom = revert, with cracks) or plain icons
        // (green tick, arrow into a box; no cracks). Applies live (KitIconStyle).
        internal const string IconsSlimes = "Slimes", IconsPlain = "Icons";
        internal static readonly StringSetting SettingIcons = Group.String("settingIcons", IconsSlimes,
                "Setting Icons", "Slimes: a Pink slime for on, a Boom slime to revert. Icons: a tick and an arrow.", Interface)
            .WithChoices(new[] { IconsSlimes, IconsPlain }, new[] { "Slimes", "Icons" });

        internal static readonly BoolSetting SkipIntro = Group.Bool("skipNewGameIntro", false,
            "Skip New Game Intro", "Skips the opening text of a new game. Off: it plays, and holding any key skips it.", Gameplay);

        // [CHANGED] Declared last so Debug is the last subtab (Mistress).
        internal static readonly BoolSetting DebugLogging = Group.Bool("debugLogging", false,
            "Debug logging", "Extra log lines for troubleshooting.", Debug);
    }
}
