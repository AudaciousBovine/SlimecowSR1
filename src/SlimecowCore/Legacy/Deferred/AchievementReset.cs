// Deferred (Mistress, 2026-11-25): achievement reset comes back later as a feature, not in settings.
// Taken from the old CoreSettings.cs unchanged. Legacy/ isn't compiled.

using System;

namespace SlimecowCore.Settings
{
    public static class CoreSettings
    {
        /// <summary>True when achievements can be reset (in a game: they live in the SceneContext).</summary>
        internal static bool CanResetAchievements => SRSingleton<SceneContext>.Instance != null;

        /// <summary>Resets the achievements and saves the profile. Does nothing outside a game (logged).</summary>
        internal static void ResetAchievements()
        {
            if (!CanResetAchievements) { Main.Log.Warn("Achievements can only be reset in a game."); return; }
            try
            {
                SRSingleton<SceneContext>.Instance.AchievementsDirector.ResetProfile();
                SRSingleton<GameContext>.Instance.AutoSaveDirector.SaveProfile();
            }
            catch (Exception e) { Main.Log.Error("Resetting achievements failed: " + e); }
        }
    }
}
