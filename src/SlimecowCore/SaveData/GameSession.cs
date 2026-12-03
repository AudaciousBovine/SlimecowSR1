using System;
using UnityEngine;

namespace Slimecow.Core.SaveData
{
    // [CHANGED] 2026-11-30: new (Mistress: logic outside UI/). Ending the current game session, the way the game's own
    // Save & Quit does it, for actions the game doesn't have (Quit To Desktop).
    // [SOURCE] PauseMenu.Quit decompile (AutoSaveDirector.SaveAllNow, then SceneContext.OnSessionEnded, then it loads
    //          the main menu); the old MenuButtons.QuitToDesktop (Legacy).
    // [PERFORMANCE] Once per call (a full save).

    /// <summary>The current game session (in a game scene).</summary>
    public static class GameSession
    {
        /// <summary>
        /// Saves the game and ends the session, as the game's Save & Quit does before leaving. Returns false (nothing
        /// ended; logged) if there's no game or the save failed: the caller should stay in the game then.
        /// </summary>
        public static bool SaveAndEnd()
        {
            try
            {
                var game = SRSingleton<GameContext>.Instance;
                var scene = SRSingleton<SceneContext>.Instance;
                if (game == null || scene == null) { Main.Log.Warn("GameSession: no game to save."); return false; }
                if (!game.AutoSaveDirector.SaveAllNow()) { Main.Log.Warn("GameSession: saving failed; staying in the game."); return false; }
                scene.OnSessionEnded();
                return true;
            }
            catch (Exception e)
            {
                Main.Log.Error("GameSession: saving failed: " + e);
                return false;
            }
        }

        /// <summary>
        /// [CHANGED] 2026-12-02 (New Game window): starts a new game the way the game's own New Game window does
        /// (AutoSaveDirector.LoadNewGame: its loading screen, then the game scene). <paramref name="onError"/> runs if the
        /// game can't start it (as the game's window shows itself again). Returns false (logged) when it couldn't even
        /// begin; <paramref name="onError"/> isn't called then.
        /// </summary>
        // [SOURCE] NewGameUI.PlayNewGame decompile; the old SaveSetupWindow.Confirm (Legacy).
        public static bool StartNewGame(string name, Identifiable.Id icon, PlayerState.GameMode mode, Action onError)
        {
            var game = SRSingleton<GameContext>.Instance;
            if (game == null || game.AutoSaveDirector == null) { Main.Log.Warn("GameSession: the game isn't ready to start."); return false; }
            try
            {
                game.AutoSaveDirector.LoadNewGame(name, icon, mode, () =>
                {
                    Main.Log.Warn($"GameSession: the game couldn't start '{name}'.");
                    try { onError?.Invoke(); }
                    catch (Exception e) { Main.Log.Error("GameSession: the start error handler failed: " + e); }
                });
                Main.Log.Info($"Starting a new game: '{name}', {mode}, icon {icon}.");
                return true;
            }
            catch (Exception e)
            {
                Main.Log.Error("GameSession: starting the new game failed: " + e);
                return false;
            }
        }

        /// <summary>Saves, ends the session and closes the game. Stays in the game if saving fails.</summary>
        public static void QuitToDesktop()
        {
            if (!SaveAndEnd()) return;
            Main.Log.Info("Saved; quitting to the desktop.");
            Application.Quit();
        }
    }
}
