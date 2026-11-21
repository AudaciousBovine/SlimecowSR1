using SRML;

namespace SlimecowCore
{
    // [CHANGED] SlimecowCore entry point (was SlimecowQoL). Core loads before every module (they declare it as a
    // dependency), owns the shared API and its own QoL features.
    // [SOURCE] ModEntryPoint lifecycle from the VacBack/BackpackMod decompile.
    // [PERFORMANCE] No Update override, so nothing runs per frame.
    public class Main : ModEntryPoint
    {
        internal const string HarmonyPrefix = "slimecow.core";

        /// <summary>Core's own logger (Core helpers like GameFonts log through it).</summary>
        internal static ModLog Log;
        internal static FeatureRegistry Features;

        public override void PreLoad()
        {
            Log = new ModLog(ConsoleInstance, Config.debugLogging);
            Features = new FeatureRegistry(HarmonyPrefix, typeof(Main).Assembly, Log);
            Features.PreLoadAll(); // keybinds and other PreLoad-only registrations
        }

        public override void PostLoad()
        {
            // Features apply here: GameContext and its LookupDirector exist from Load on.
            Features.ApplyAll();
            Log.Info("Loaded.");
        }
    }
}
