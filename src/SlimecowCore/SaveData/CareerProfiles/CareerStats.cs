using System;
using System.Collections.Generic;
using System.IO;

namespace Slimecow.Core.SaveData
{
    // [CHANGED] 2026-12-01: new (Mistress, Career slice 3a): the numbers a Career profile shows (the Career button, the
    // profile cards), kept out of the UI.
    // - Achievements: the game keeps them in its game profile (slimerancher.prf: ProfileV07.achievements.
    //   earnedAchievements); [CHANGED] 2026-12-02 (slice 5) each Career profile has its own (CareerGameProfile).
    //   Total = every achievement the game has (as AchievementsDirector.GetOverallProgress).
    // - Saves: games in the profile's save folder (each game has several rotating .sav files: "<game>_<n>.sav").
    // [SOURCE] AchievementsDirector.GetOverallProgress, SavedProfile.Profile, FileStorageProvider (reflection).
    // [PERFORMANCE] Per call: a list count, or one folder listing. Called when the button / menu builds or the profile
    //               changes, never per frame.

    /// <summary>The numbers shown for a Career profile.</summary>
    internal static class CareerStats
    {
        private const string SaveExtension = ".sav";

        /// <summary>
        /// The profile's achievements: true with earned / total, or false when it has none tracked yet (every profile
        /// but Beatrix until achievements are per profile) or the game's profile isn't loaded.
        /// </summary>
        internal static bool Achievements(CareerProfile profile, out int earned, out int total)
        {
            earned = total = 0;
            // [CHANGED] 2026-12-02 (slice 5): every profile has its own (CareerGameProfile).
            if (profile == null || !CareerGameProfile.EarnedAchievements(profile, out earned)) return false;
            total = Enum.GetValues(typeof(AchievementsDirector.Achievement)).Length;
            return true;
        }

        /// <summary>The number of games in the profile's save folder (0 if none or unreadable; logged).</summary>
        internal static int Saves(CareerProfile profile)
        {
            try
            {
                string folder = CareerSaveFolder.FolderOf(profile) ?? CareerSaveFolder.GameFolder();
                if (folder == null || !Directory.Exists(folder)) return 0;
                var games = new HashSet<string>();
                foreach (var path in Directory.GetFiles(folder, "*" + SaveExtension))
                {
                    if (!string.Equals(Path.GetExtension(path), SaveExtension, StringComparison.OrdinalIgnoreCase)) continue;
                    string name = Path.GetFileNameWithoutExtension(path);
                    int cut = name.LastIndexOf('_'); // "<game>_<n>"
                    games.Add(cut > 0 ? name.Substring(0, cut) : name);
                }
                return games.Count;
            }
            catch (Exception e) { Main.Log.Warn($"CareerStats: counting the saves of '{profile?.Name}' failed: {e.Message}"); return 0; }
        }
    }
}
