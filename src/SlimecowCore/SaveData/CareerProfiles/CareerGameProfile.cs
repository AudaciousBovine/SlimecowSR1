using System;
using System.IO;
using MonomiPark.SlimeRancher;
using MonomiPark.SlimeRancher.Persist;

namespace Slimecow.Core.SaveData
{
    // [CHANGED] 2026-12-02: new (Mistress, Career profiles slice 5: Career achievements). Each Career profile has its own
    // game profile, the game's slimerancher.prf: its achievements (earned + progress counters), Continue's last played
    // game, and the installed DLC list. Beatrix keeps the game's own file; the others have one in their save folder
    // (CareerSaveFolder redirects that one file). The settings (slimerancher.cfg) stay shared.
    // The game loads the .prf once at startup (already redirected: our patches go in at PreLoad). Switching profiles on
    // the main menu: the old profile is saved the game's way (AutoSaveDirector.SaveProfile) into its own folder, then the
    // new one is read and handed to the game the way it does at startup (achievements into the game's model, Continue's
    // name). A profile without a file starts empty, keeping the DLC list (Mistress), so the game doesn't treat the DLC as
    // new. A deleted profile's file goes with it (Mistress: its achievements are lost). Steam only receives achievements
    // from the game, so it never fills a new profile.
    // [SOURCE] AutoSaveDirector.LoadProfile / SaveProfile, SavedProfile.LoadProfile / Push / PushAchievements,
    //          FileStorageProvider (reflection, 2026-12-02).
    // [PERFORMANCE] Per profile switch: one small file written and one read. Reading another profile's count: one small
    //               file read. Nothing per frame.

    /// <summary>The game profile (achievements, Continue) of each Career profile.</summary>
    internal static class CareerGameProfile
    {
        private const string BackupExtension = ".bak";
        private static CareerProfile _loaded; // whose game profile the game holds now

        /// <summary>Call once from CareerSaveFolder.Init (PreLoad): the game will load the current profile's file.</summary>
        internal static void Init() => _loaded = CareerLibrary.Current;

        /// <summary>Saves the held game profile into its owner's folder (the redirect still points there). Skipped if that profile was deleted.</summary>
        internal static void SaveLoaded()
        {
            var director = SRSingleton<GameContext>.Instance?.AutoSaveDirector;
            if (director == null || director.ProfileManager == null || _loaded == null) return;
            if (CareerLibrary.Find(_loaded.Id) == null) { Main.Log.Debug($"CareerGameProfile: '{_loaded.Name}' was deleted; not saved."); return; }
            try { director.SaveProfile(); }
            catch (Exception e) { Main.Log.Error($"CareerGameProfile: saving the game profile of '{_loaded.Name}' failed: {e}"); }
        }

        /// <summary>Gives the game the current profile's game profile (its file, or an empty one). Call after the redirect changed.</summary>
        internal static void LoadCurrent()
        {
            var current = CareerLibrary.Current;
            var director = SRSingleton<GameContext>.Instance?.AutoSaveDirector;
            var manager = director?.ProfileManager;
            if (manager == null || director.StorageProvider == null) { _loaded = current; return; } // startup: the game loads it
            try
            {
                var old = manager.currentProfile;
                var stream = new MemoryStream();
                // [CHANGED] 2026-12-02: no file yet = no read (the game logged "File not found" for it, here and later)
                string path = FileIn(CareerSaveFolder.FolderOf(current) ?? CareerSaveFolder.GameFolder());
                bool exists = path != null && File.Exists(path);
                if (exists) director.StorageProvider.GetProfileData(stream);
                if (stream.Length > 0)
                {
                    stream.Seek(0, SeekOrigin.Begin);
                    manager.LoadProfile(stream); // the game's own; on failure it logs and keeps the old one
                }
                if (manager.currentProfile == old)
                {
                    if (stream.Length > 0) BackUp(current);
                    manager.currentProfile = Empty(old);
                }
                manager.continueGameName = manager.currentProfile.continueGameName;
                manager.PushAchievements(manager.currentProfile.achievements);
                _loaded = current;
                if (!exists) director.SaveProfile(); // [CHANGED] 2026-12-02: a new profile gets its file now (after the push, so it saves empty)
                Main.Log.Debug($"CareerGameProfile: '{current.Name}' has {manager.currentProfile.achievements.earnedAchievements.Count} achievements" +
                               (stream.Length > 0 ? "." : " (new game profile)."));
            }
            catch (Exception e) { Main.Log.Error($"CareerGameProfile: loading the game profile of '{current.Name}' failed: {e}"); }
        }

        /// <summary>
        /// [CHANGED] 2026-12-04 (Mistress: Reset Achievements in the profile's edit window; back from Legacy/Deferred): clears
        /// <paramref name="profile"/>'s career achievements (earned + progress counters) and its times-earned counts; its
        /// Continue game and DLC list stay. Only for the profile the game holds now (the current one, on the main menu):
        /// a fresh list is pushed into the game and saved the game's way. Steam's achievements aren't touched. Returns
        /// false (logged) when it couldn't.
        /// </summary>
        // [SOURCE] SavedProfile.PushAchievements + AutoSaveDirector.SaveProfile (the switch's own path); the old in-game
        //          version used AchievementsDirector.ResetProfile (SceneContext, in game only).
        internal static bool ResetAchievements(CareerProfile profile)
        {
            var director = SRSingleton<GameContext>.Instance?.AutoSaveDirector;
            var manager = director?.ProfileManager;
            if (profile == null || profile != _loaded || manager?.currentProfile == null)
            {
                Main.Log.Warn($"CareerGameProfile: '{profile?.Name}' isn't the profile the game holds; achievements not reset.");
                return false;
            }
            try
            {
                manager.currentProfile.achievements = new PlayerAchievementsV03();
                manager.PushAchievements(manager.currentProfile.achievements);
                director.SaveProfile();
                AchievementCounts.DeleteFile(CareerSaveFolder.DataFolderOf(profile));
                Main.Log.Info($"CareerGameProfile: the achievements of '{profile.Name}' were reset.");
                return true;
            }
            catch (Exception e) { Main.Log.Error($"CareerGameProfile: resetting the achievements of '{profile.Name}' failed: {e}"); return false; }
        }

        // A fresh game profile with the DLC list of the one before (Mistress).
        private static ProfileV07 Empty(ProfileV07 before)
        {
            var profile = new ProfileV07();
            if (before?.DLC?.installed != null) profile.DLC.installed.AddRange(before.DLC.installed);
            return profile;
        }

        // An unreadable file is kept as .bak before the empty profile replaces it on the next save.
        private static void BackUp(CareerProfile profile)
        {
            string path = FileIn(CareerSaveFolder.FolderOf(profile) ?? CareerSaveFolder.GameFolder());
            if (path == null || !File.Exists(path)) return;
            File.Copy(path, path + BackupExtension, true);
            Main.Log.Warn($"CareerGameProfile: the game profile of '{profile.Name}' couldn't be read; kept as {path + BackupExtension}, starting empty.");
        }

        /// <summary>
        /// The achievements earned by <paramref name="profile"/>: the game's live list for the current one, else read
        /// from its file (none = 0). False if unreadable (logged).
        /// </summary>
        internal static bool EarnedAchievements(CareerProfile profile, out int earned)
        {
            earned = 0;
            try
            {
                if (profile == _loaded)
                {
                    var list = SRSingleton<GameContext>.Instance?.AutoSaveDirector?.ProfileManager?.currentProfile?.achievements?.earnedAchievements;
                    if (list == null) return false;
                    earned = list.Count;
                    return true;
                }
                string path = FileIn(CareerSaveFolder.FolderOf(profile) ?? CareerSaveFolder.GameFolder());
                if (path == null) return false;
                if (!File.Exists(path)) return true;
                var data = new ProfileV07();
                using (var stream = File.OpenRead(path)) data.Load(stream);
                earned = data.achievements.earnedAchievements.Count;
                return true;
            }
            catch (Exception e) { Main.Log.Warn($"CareerGameProfile: reading the achievements of '{profile?.Name}' failed: {e.Message}"); return false; }
        }

        /// <summary>Deletes the game profile (and its backup) in a profile's <paramref name="folder"/>. Never throws (logged).</summary>
        internal static void DeleteFiles(string folder)
        {
            try
            {
                string path = FileIn(folder);
                if (path == null) return;
                if (File.Exists(path)) File.Delete(path);
                if (File.Exists(path + BackupExtension)) File.Delete(path + BackupExtension);
            }
            catch (Exception e) { Main.Log.Warn($"CareerGameProfile: deleting the game profile in {folder} failed: {e.Message}"); }
        }

        private static string FileIn(string folder) =>
            folder != null ? Path.Combine(folder, FileStorageProvider.PROFILE_FILENAME) : null;
    }
}
