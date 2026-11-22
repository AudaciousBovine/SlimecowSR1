using SlimecowCore.Settings;

namespace SlimecowSurvival
{
    // [CHANGED] Survival's settings in Core's JSON system (SRML/Config/slimecow_survival/settings.json).
    // Replaces the SRML Config class; starts from defaults (no import from the old ini).
    // [PERFORMANCE] Static fields, created once; reading .Value is a field read (CrouchController reads per frame).

    internal static class ModSettings
    {
        internal const string ModId = "slimecow_survival";
        private const string Debug = "Debug"; // [CHANGED] own subtab (Mistress)
        private const string Movement = "Movement"; // [CHANGED] subtab; crouch settings are a section in it
        // [CHANGED] Where Core's Controls tab shows our rows: subtab + section headers (Core's names; its constants are
        // internal to Core).
        private const string ControlsMovement = "Movement", ControlsBehavior = "Behavior", ControlsKeys = "Controls";

        // Explicit static constructor: fields initialise on first use, after Main.Log exists (see CLAUDE.md lessons).
        static ModSettings() { }

        internal static readonly SettingsGroup Group = CoreSettings.For(ModId, Main.Log);

        internal static readonly BoolSetting CrouchEnabled = Group.Bool("crouchEnabled", true,
            "Crouch", "Re-enables the game's crouch. Key: \"Crouch\" in the controls menu (default Left Ctrl).", Movement).InSection("Crouch");

        internal static readonly BoolSetting CrouchHoldMode = Group.Bool("crouchHoldMode", false,
            "Hold to crouch", "Off = press to toggle, on = hold the key.", Movement).InSection("Crouch")
            .ShowIn(CoreSettings.ControlsTab, ControlsMovement, ControlsBehavior); // [CHANGED] Controls → Movement (Mistress)

        // [CHANGED] The crouch key, here and under Controls → Movement (Mistress). The game saves it, not this file.
        internal static readonly KeyBindSetting CrouchKey = Group.KeyBind("crouchKey",
                KeyBindSetting.Named(Features.Crouch.BindingId), Features.Crouch.BindingLabel,
                "Right-click a key to clear it.", Movement)
            .WithLabelKey(Features.Crouch.BindingLabelKey).InSection("Crouch")
            .ShowIn(CoreSettings.ControlsTab, ControlsMovement, ControlsKeys);

        internal static readonly FloatSetting CrouchSpeedMultiplier = Group.Float("crouchSpeedMultiplier", 0.75f, 0.1f, 1f, 0.05f,
            "Crouch speed", "Movement speed while crouched, as a fraction of normal.", Movement).InSection("Crouch");

        internal static readonly FloatSetting CrouchCameraHeight = Group.Float("crouchCameraHeight", 0.5f, 0.1f, 1f, 0.05f,
            "Crouch camera height", "Camera height while crouched, as a fraction of normal.", Movement).InSection("Crouch");

        // [CHANGED] Declared last so Debug is the last subtab (Mistress).
        internal static readonly BoolSetting DebugLogging = Group.Bool("debugLogging", false,
            "Debug logging", "Extra log lines for troubleshooting.", Debug);
    }
}
