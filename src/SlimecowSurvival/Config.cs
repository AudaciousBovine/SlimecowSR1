using SRML.Config.Attributes;

namespace SlimecowSurvival
{
    // Public static fields = entries, initializers = defaults.
    [ConfigFile("settings", "CONFIG")]
    internal static class Config
    {
        // [CHANGED] Debug logging toggle, read by this module's ModLog.
        public static bool debugLogging = false;

        // [CHANGED] Crouch. Key: "Crouch" in the controls menu (default Left Ctrl).
        public static bool crouchEnabled = true;
        public static bool crouchHoldMode = false;          // false = press to toggle, true = hold
        public static float crouchSpeedMultiplier = 0.75f;  // move speed while crouched
        public static float crouchCameraHeight = 0.5f;      // camera height while crouched, fraction of normal
    }
}
