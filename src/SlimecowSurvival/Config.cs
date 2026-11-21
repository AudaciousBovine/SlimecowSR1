using SRML.Config.Attributes;

namespace SlimecowSurvival
{
    // Public static fields = entries, initializers = defaults.
    [ConfigFile("settings", "CONFIG")]
    internal static class Config
    {
        // [CHANGED] Debug logging toggle, read by Shared/Log.
        public static bool debugLogging = false;
    }
}
