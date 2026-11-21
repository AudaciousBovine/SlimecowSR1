using SRML.Config.Attributes;

namespace SlimecowEcology
{
    // Public static fields = entries, initializers = defaults.
    [ConfigFile("settings", "CONFIG")]
    internal static class Config
    {
        // [CHANGED] Debug logging toggle, read by this module's ModLog.
        public static bool debugLogging = false;

        // [CHANGED] Slime Scaling feature. Applied to prefabs at startup; existing actors keep their size.
        public static bool slimeScalingEnabled = true;
        public static float slimeScale = 0.9f;           // normal slimes (incl. Gold, Lucky; never Tarr or Gordos)
        public static float largoScale = 0.75f;
        public static float plortScale = 0.9f;
        public static bool plortMatchesSlimeScale = false; // true = plorts use slimeScale, plortScale ignored
        public static float minScale = 0.25f;             // clamp for all scales above
        public static float maxScale = 4f;
        public static float massExponent = 1f;            // mass x scale^exp: 0 = unchanged, 1 = linear, 3 = realistic
    }
}
