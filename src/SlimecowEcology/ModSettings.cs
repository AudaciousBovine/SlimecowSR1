using SlimecowCore.Settings;

namespace SlimecowEcology
{
    // [CHANGED] Ecology's settings in Core's JSON system (SRML/Config/slimecow_ecology/settings.json).
    // Replaces the SRML Config class; starts from defaults (no import from the old ini). The old minScale / maxScale
    // clamp entries are replaced by each scale setting's own range (0.25–4), which the settings UI uses for sliders.
    // [PERFORMANCE] Static fields, created once; reading .Value is a field read.

    internal static class ModSettings
    {
        internal const string ModId = "slimecow_ecology";
        private const string Debug = "Debug"; // [CHANGED] own subtab (Mistress)
        private const string Scaling = "Slime Scaling";
        private const float MinScale = 0.25f;
        private const float MaxScale = 4f;

        // Explicit static constructor: fields initialise on first use, after Main.Log exists (see CLAUDE.md lessons).
        static ModSettings() { }

        internal static readonly SettingsGroup Group = CoreSettings.For(ModId, Main.Log);

        internal static readonly BoolSetting ScalingEnabled = Group.Bool("slimeScalingEnabled", true,
            "Slime scaling", "Resize slimes, largos and plorts. Tarr and Gordos are never resized.", Scaling).InSection("Sizes");

        internal static readonly FloatSetting SlimeScale = Group.Float("slimeScale", 0.9f, MinScale, MaxScale, 0.05f,
            "Slime size", "Normal slimes, including Gold and Lucky.", Scaling).InSection("Sizes");

        internal static readonly FloatSetting LargoScale = Group.Float("largoScale", 0.75f, MinScale, MaxScale, 0.05f,
            "Largo size", null, Scaling).InSection("Sizes");

        internal static readonly FloatSetting PlortScale = Group.Float("plortScale", 0.9f, MinScale, MaxScale, 0.05f,
            "Plort size", "Ignored while \"Plorts match slime size\" is on.", Scaling).InSection("Sizes");

        internal static readonly BoolSetting PlortMatchesSlimeScale = Group.Bool("plortMatchesSlimeScale", false,
            "Plorts match slime size", "Plorts use the slime size instead of their own.", Scaling).InSection("Sizes");

        internal static readonly FloatSetting MassExponent = Group.Float("massExponent", 1f, 0f, 3f, 0.5f,
            "Mass scaling", "Mass × size^value: 0 = unchanged, 1 = linear, 3 = realistic.", Scaling).InSection("Physics");

        // [CHANGED] Declared last so Debug is the last subtab (Mistress).
        internal static readonly BoolSetting DebugLogging = Group.Bool("debugLogging", false,
            "Debug logging", "Extra log lines for troubleshooting.", Debug);
    }
}
