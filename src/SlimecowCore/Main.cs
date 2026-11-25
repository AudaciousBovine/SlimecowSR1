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
        public override void PreLoad()
        {
        }

        public override void PostLoad()
        {
            // [TEMPORARY] Until Foundation/Logging (ModLog) is back: shows the bare mod loaded.
            ConsoleInstance.Log("Loaded (restructure: vanilla start).");
        }
    }
}
