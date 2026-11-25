using System;

namespace SlimecowCore
{
    // Actions on the game's own options (its "profile": quality, options, key bindings, language). We store nothing:
    // these tell the game to save or reset its own profile, so the defaults always come from the game.
    // [CHANGED] Restructure (2026-11-25): split out of CoreSettings. SaveIfChanged was SaveGameProfileIfChanged (its
    // doc was misplaced); achievement reset is deferred (a feature later).
    // [SOURCE] OptionsUI.Close decompile (save on close); AutoSaveDirector.ResetProfile decompile (the game's
    //          "Reset Options & Achievements", split in two by Mistress: this is the options half).
    // [PERFORMANCE] Called on menu close / a reset click only. Nothing per frame.

    /// <summary>Saves or resets the game's own options.</summary>
    public static class VanillaOptions
    {
        /// <summary>
        /// If a game option changed through a game-backed setting, saves the game's profile (where vanilla keeps its
        /// options), like the game's Options window does when it closes. Does nothing otherwise.
        /// </summary>
        public static void SaveIfChanged()
        {
            bool changed = false;
            foreach (var g in SettingsRegistry.Groups)
            {
                if (!g.GameChanged) continue;
                changed = true;
                g.ClearGameChanged();
            }
            if (!changed) return;
            try { SRSingleton<GameContext>.Instance.AutoSaveDirector.SaveProfile(); }
            catch (Exception e) { Main.Log.Error("Saving the game's profile failed: " + e); }
        }

        /// <summary>
        /// Resets the game's options (quality, options, input incl. key bindings, language) to the game's defaults,
        /// saves the profile, and re-reads every game-backed setting so open displays show the defaults. Failures are
        /// logged.
        /// </summary>
        internal static void ResetGameOptions()
        {
            var game = SRSingleton<GameContext>.Instance;
            try
            {
                SRQualitySettings.ResetProfile();
                game.OptionsDirector.ResetProfile();
                game.InputDirector.ResetProfile();
                game.MessageDirector.SetCulture(game.MessageDirector.defaultLang);
                game.AutoSaveDirector.SaveProfile();
            }
            catch (Exception e) { Main.Log.Error("Resetting the game's options failed: " + e); }
            foreach (var g in SettingsRegistry.Groups)
                if (g.IsGameBacked) g.PullFromGame(true);
        }
    }
}
