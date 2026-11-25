using SRML;

namespace SlimecowCore
{
    // SlimecowCore entry point. Core loads before every module (they declare it as a dependency) and owns the
    // shared API and its own QoL features.
    // [CHANGED] Restructure (2026-11-25): starts bare so the game runs vanilla; each chunk brought back from Legacy/
    // registers here again. The old entry point is Legacy/Main.cs.
    // [SOURCE] ModEntryPoint lifecycle from the VacBack/BackpackMod decompile.
    // [PERFORMANCE] No Update override, so nothing runs per frame.
    public class Main : ModEntryPoint
    {
        /// <summary>Core's own logger (Core helpers log through it).</summary>
        internal static ModLog Log;

        public override void PreLoad()
        {
            // [CHANGED] Logging back first (Foundation/Logging).
            // [TEMPORARY] Debug on until SettingsData is back and reads the debugLogging setting again.
            Log = new ModLog(ConsoleInstance, true);
        }

        public override void PostLoad()
        {
            Log.Info("Loaded.");
            Log.Debug("Restructure: Foundation/Logging only.");
        }
    }
}
