using SRML;
using Slimecow.Core.Foundation;
using Slimecow.Core.SettingsData;
using Slimecow.Core.UI;

namespace Slimecow.Core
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

        /// <summary>[CHANGED] 2026-11-30: Core's built-in English texts (Lang/en.json; LogicalName in the csproj).</summary>
        private const string EnglishFile = "SlimecowCore.Lang.en.json";

        public override void PreLoad()
        {
            Log = new ModLog(ConsoleInstance, false); // debug flag comes from settings, loaded next

            // Declare every setting before loading (owners' settings are declared here in tab order as they return).
            TitleButtons.DeclareSettings(); // [CHANGED] 2026-11-29: Hide Slime Rancher 2 advert
            CoreSettings.Group.Load();
            Log.DebugEnabled = CoreSettings.DebugLogging.Value;
            CoreSettings.DebugLogging.Changed += on => Log.DebugEnabled = on; // lives for the session
            // [CHANGED] 2026-11-29: Slimecow defaults follow their setting (whole session).
            SettingsRegistry.UseSlimecowDefaults = CoreSettings.UseSlimecowDefaults.Value;
            CoreSettings.UseSlimecowDefaults.Changed += on => SettingsRegistry.UseSlimecowDefaults = on;
            Log.Debug($"Loaded {CoreSettings.Group.All.Count} settings from {CoreSettings.Group.FilePath}.");
            LanguageLibrary.Register(typeof(Main).Assembly, EnglishFile); // [CHANGED] 2026-11-30: our own English texts
            MenuKeyLibrary.Register(); // [CHANGED] 2026-11-29: Menu Back / Proceed / Delete (SRML bindings: PreLoad only)
            ColorPresetLibrary.Load(); // [CHANGED] 2026-11-29: the player's colour presets
            MainSettings.Init();       // [CHANGED] 2026-11-29: the game's options page (Settings window)
            GameplaySettings.Init();   // [CHANGED] 2026-11-29: the game's interface / camera page
            DisplayResolution.Init();  // [CHANGED] 2026-11-29: the resolution list, rebuilt per Settings open
            ControlSettings.Init();    // [CHANGED] 2026-11-29: the game's controls page (+ other mods' keys per open)
        }

        public override void Load()
        {
            // [CHANGED] First visible piece: the title screen (transition, logo, add-ons, buttons, entrance). Load is the
            // earliest point with GameContext (it holds the loading picture's template). TitleSequence also replays it
            // on every return to the main menu (Mistress, 2026-11-26).
            LanguageLibrary.FollowGameLanguage(); // [CHANGED] 2026-11-30: our texts follow the game's language (live)
            TitleSequence.Start();
            GameplaySettings.ReadRanges();     // [CHANGED] 2026-11-29: slider ranges from the game's Options window
            UILoadingScreen.HookGameScreens(); // [CHANGED] 2026-11-27: the game's own loading screens (Continue, Load) show ours
            PauseScreen.Init(); // [CHANGED] 2026-11-30: the game's pause (paused state, Esc guard, closes our layers on unpause)
            UIPauseMenu.Init(); // [CHANGED] 2026-11-30: the pause menu's Options button opens our Settings window
        }

        public override void PostLoad()
        {
            Log.Info("Loaded.");
            Log.Debug("Restructure: Logging, Files, VanillaText, SettingsData, UIStyle, TitleTransition, UIBounce, TitleLogo, ColorPresetLibrary, TitleButtons, TitleAddOns, TitleEntrance.");
        }
    }
}
