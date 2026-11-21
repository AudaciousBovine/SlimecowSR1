using SRML;
using SlimecowCore;

namespace SlimecowSurvival
{
    // [CHANGED] Module entry point. Depends on SlimecowCore (modinfo dependency + load_after), which provides the
    // feature framework and logging.
    // [SOURCE] ModEntryPoint lifecycle from the VacBack/BackpackMod decompile.
    // [PERFORMANCE] No Update override, so nothing runs per frame.
    public class Main : ModEntryPoint
    {
        internal const string HarmonyPrefix = "slimecow.survival";

        /// <summary>This module's logger (own SRML tag, own debug toggle).</summary>
        internal static ModLog Log;
        internal static FeatureRegistry Features;

        public override void PreLoad()
        {
            Log = new ModLog(ConsoleInstance, false); // debug flag comes from settings, loaded next

            // [CHANGED] Core JSON settings: load, then apply debug logging and the live feature toggle.
            ModSettings.Group.Load();
            Log.DebugEnabled = ModSettings.DebugLogging.Value;
            Log.Debug("Debug logging enabled.");
            ModSettings.DebugLogging.Changed += on => Log.DebugEnabled = on;
            ModSettings.CrouchEnabled.Changed += _ => Features.Refresh();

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
