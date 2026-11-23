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
            Log = new ModLog(ConsoleInstance, false); // debug flag comes from settings, loaded next

            // [CHANGED] JSON settings: load, then apply debug logging and the live feature toggle.
            ModSettings.Group.Load();
            Settings.ColorPresets.Load(); // [CHANGED] the player's own colour presets
            Settings.MainSettings.Init();     // [CHANGED] the game's own options as settings tabs (tab order = this order)
            Settings.GameplaySettings.Init();
            Settings.ControlSettings.Init();
            Log.DebugEnabled = ModSettings.DebugLogging.Value;
            Log.Debug("Debug logging enabled.");
            ModSettings.DebugLogging.Changed += on => { Log.DebugEnabled = on; Features.Refresh(); }; // UiDump follows debug
            ModSettings.FpsEnabled.Changed += _ => Features.Refresh();

            UI.MenuButtons.Init(); // [CHANGED] before the main menu scene finishes loading
            MenuKeys.Register();   // [CHANGED] Menu Back / Menu Proceed keybinds (PreLoad only)
            Saves.SaveInfo.Init(); // [CHANGED] per-game info for the Save Manager (SRML save callback; PreLoad)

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
