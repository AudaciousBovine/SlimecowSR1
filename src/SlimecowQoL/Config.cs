using Slimecow.Shared;
using SRML.Config.Attributes;

namespace SlimecowQoL
{
    // Public static fields = entries, initializers = defaults.
    [ConfigFile("settings", "CONFIG")]
    internal static class Config
    {
        // [CHANGED] Debug logging toggle, read by Shared/Log.
        public static bool debugLogging = false;

        // [CHANGED] FPS counter. Toggle key is unbound by default (set it in the game's controls menu).
        public static bool fpsCounterEnabled = true;
        public static ScreenAnchor fpsAnchor = ScreenAnchor.TopLeft;
        public static float fpsPaddingX = 10f;          // pixels from the screen edge
        public static float fpsPaddingY = 10f;
        public static float fpsScale = 1f;              // text size multiplier
        public static float fpsUpdateInterval = 0.5f;   // seconds between text refreshes
        public static bool fpsShowFrameTime = false;    // also show frame time in ms
        public static string fpsColor = "#FFFFFF";      // [CHANGED] hex #RRGGBB or #RRGGBBAA (alpha); invalid = white
        public static bool fpsBold = true;              // [CHANGED]
        public static float fpsOutlineWidth = 0.2f;     // [CHANGED] 0 = no outline, 1 = maximum
        public static string fpsOutlineColor = "#FFFFFF"; // [CHANGED] hex, like fpsColor
        public static string fpsFontName = "FLOPDesignFont SDF"; // [CHANGED] game font; empty = auto-detect
    }
}
