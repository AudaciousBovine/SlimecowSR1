using SRML;

namespace SlimecowCore
{
    // SlimecowCore entry point. Core loads before every module (they declare it as a dependency) and owns the
    // shared API and its own QoL features.
    // [CHANGED] Restructure (2026-11-25): starts bare so the game runs vanilla; each chunk brought back from Legacy/
    // registers here again. The old entry point is Legacy/Main.cs. Settings are back: debug logging follows the
    // debugLogging setting again.
    // [SOURCE] ModEntryPoint lifecycle from the VacBack/BackpackMod decompile.
    // [PERFORMANCE] No Update override, so nothing runs per frame.
    public class Main : ModEntryPoint
    {
        /// <summary>Core's own logger (Core helpers log through it).</summary>
        internal static ModLog Log;

        public override void PreLoad()
        {
            Log = new ModLog(ConsoleInstance, false); // debug flag comes from settings, loaded next

            // Declare every setting before loading (owners' settings are declared here in tab order as they return).
            CoreSettings.Group.Load();
            Log.DebugEnabled = CoreSettings.DebugLogging.Value;
            CoreSettings.DebugLogging.Changed += on => Log.DebugEnabled = on; // lives for the session
            Log.Debug($"Loaded {CoreSettings.Group.All.Count} settings from {CoreSettings.Group.FilePath}.");
        }

        public override void Load()
        {
            // [CHANGED] First visible piece: cover the screen with the game's loading picture until the main menu is
            // in. Load is the earliest point with GameContext (it holds the picture's template).
            TitleTransition.Show(); // TitleButtons hides it once the menu is ready
            TitleLogo.Apply(); // [CHANGED] the game's logo bounces on hover / press (the menu scene is loaded by now)
            TitleAddOns.Apply(); // [CHANGED] Slimecow / Reslimed next to the logo, hidden until the entrance
            TitleButtons.Apply(); // [CHANGED] the game's main menu buttons as bubbles with a bounce
            TitleEntrance.Start(); // [CHANGED] plays the parts in order once the transition has faded
        }

        public override void PostLoad()
        {
            Log.Info("Loaded.");
            Log.Debug("Restructure: Logging, Files, VanillaText, SettingsData, UIStyle, TitleTransition, UIBounce, TitleLogo, ColorPresetLibrary, TitleButtons, TitleAddOns, TitleEntrance.");
        }
    }
}
