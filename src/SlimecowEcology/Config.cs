using SRML.Config.Attributes;

namespace SlimecowEcology
{
    // Public static fields = entries, initializers = defaults.
    [ConfigFile("settings", "CONFIG")]
    internal static class Config
    {
        // [CHANGED] Debug logging toggle, read by Shared/Log.
        public static bool debugLogging = false;
    }
}
