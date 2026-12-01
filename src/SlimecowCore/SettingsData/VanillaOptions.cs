using System;

namespace Slimecow.Core.SettingsData
{
    // Actions on the game's own options (its "profile": quality, options, key bindings, language). We store nothing:
    // these tell the game to save or reset its own profile, so the defaults always come from the game.
    // [CHANGED] 2026-11-29: the whole-profile reset is gone (Mistress: Reset to Defaults resets one tab).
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

    }
}
