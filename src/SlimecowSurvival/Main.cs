using SRML;
using Slimecow.Shared;

namespace SlimecowSurvival
{
    // [CHANGED] Empty SRML entry point (scaffold); features register via FeatureRegistry.
    // [SOURCE] ModEntryPoint lifecycle from the VacBack/BackpackMod decompile.
    // [PERFORMANCE] No Update override, so nothing runs per frame.
    public class Main : ModEntryPoint
    {
        internal static FeatureRegistry Features;

        public override void PreLoad()
        {
            Log.Init(ConsoleInstance, Config.debugLogging);
            Features = new FeatureRegistry("slimecow.survival");
            Features.PreLoadAll(); // [CHANGED] keybinds and other PreLoad-only registrations
        }

        public override void Load() { }

        public override void PostLoad()
        {
            // [CHANGED] Features apply here: GameContext and its LookupDirector exist from Load on.
            Features.ApplyAll();
            Log.Info("Loaded.");
        }
    }
}
