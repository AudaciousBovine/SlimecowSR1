namespace SlimecowCore
{
    // Core's settings group (SRML/Config/slimecow_core/settings.json) and Core-wide settings. Each feature / screen
    // declares its own settings next to its code, in this group (e.g. the FPS counter's), so removing it removes them.
    // [CHANGED] Restructure (2026-11-25): renamed from ModSettings (modules name theirs after themselves), moved to
    // SettingsData. Only the group and Debug logging remain here; the other settings come back with their owners.
    // Settings not declared yet stay in the file untouched (the group keeps unknown keys).
    // [PERFORMANCE] Static fields, created once; reading .Value is a field read.

    internal static class CoreSettings
    {
        /// <summary>Core's SRML mod id; also its settings folder name.</summary>
        internal const string ModId = "slimecow_core";

        /// <summary>Subtab for troubleshooting settings.</summary>
        internal const string DebugTab = "Debug";

        // Explicit static constructor: removes `beforefieldinit`, so the fields below initialise exactly on first use
        // (after Main.Log exists) instead of whenever the runtime likes (Mono did it before PreLoad ran).
        static CoreSettings() { }

        // Group must be declared first: static fields initialise in order.
        internal static readonly SettingsGroup Group = SettingsRegistry.For(ModId, Main.Log);

        internal static readonly BoolSetting DebugLogging = Group.Bool("debugLogging", false,
            "Debug logging", "Extra log lines for troubleshooting.", DebugTab);

        // [TEMPORARY] 2026-11-27: test settings for the Settings window's slider rows; remove this block once the real
        // pages are back (their keys then stay in settings.json untouched, which is harmless).
        internal static readonly IntSetting TestWhole = Group.Int("testWhole", 50, 0, 100,
            "Test whole number", "Temporary: a 0–100 slider.", "Test");
        internal static readonly FloatSetting TestDecimal = Group.Float("testDecimal", 1f, 0f, 2f, 0.05f,
            "Test decimal", "Temporary: a 0–2 slider in 0.05 steps.", "Test");
        internal static readonly StringSetting TestChoice = Group.String("testChoice", "Pink",
            "Test choice", "Temporary: a dropdown.", "Test")
            .WithChoices(new[] { "Pink", "Rock", "Tabby", "Phosphor", "Honey", "Boom", "Rad" });
        internal static readonly StringSetting TestText = Group.String("testText", "Hello Rancher",
            "Test text", "Temporary: a text box.", "Test");
        internal static readonly ColorSetting TestColor = Group.Color("testColor", new UnityEngine.Color32(0xFF, 0x73, 0x91, 0xFF),
            "Test colour", "Temporary: a colour row.", "Test");
        internal static readonly KeyBindSetting TestKey = Group.KeyBind("testKey", () => MenuKeyLibrary.Delete,
            "Test key (Menu Delete)", "Temporary: a key binding row.", "Test");
        // [TEMPORARY] end
    }
}
