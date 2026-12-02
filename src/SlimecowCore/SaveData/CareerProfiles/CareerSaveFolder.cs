using System;
using System.Collections.Generic;
using System.IO;
using HarmonyLib;
using Slimecow.Core.Foundation;
using Slimecow.Core.SettingsData;

namespace Slimecow.Core.SaveData
{
    // [CHANGED] 2026-12-01: new (Mistress, Career profiles slice 2, option C). Each Career profile has its own save
    // folder, and the game's save folder points at the current profile's:
    // - Beatrix: the game's own folder, untouched (the vanilla profile; with Slimecow removed, vanilla shows exactly
    //   her saves).
    // - Other profiles: SRML/Config/slimecow_core/Careers/<profile id>/ (Mistress: next to careers.json).
    // Continue, Load Game, New Game, autosaves, delete, SRML's modded data (.mod) and our SaveInfo all ask the game's file
    // storage for their paths, so they follow by themselves. Nothing is ever moved; switching only changes the folder
    // (main menu only, see CareerLibrary.Select).
    // Why patches: the game has no setting for its save folder, and SRML builds its .mod path from the game's own
    // FileStorageProvider (it casts to it), so a storage of our own isn't possible.
    // - While the game works with save files (GetFullFilePath: every save file, SRML's .mod, our SaveInfo;
    //   GetAvailableGames: the save list), SavePath means the current profile's folder.
    // - Everything else asking SavePath (the game profile slimerancher.prf and settings slimerancher.cfg, through ToPath)
    //   keeps the game's own folder. ToPath itself isn't patched: at 13 bytes of IL Mono may inline it, and a patch on an
    //   inlined method is silently skipped; the three patched methods are 28 / 46 / 74 bytes (above Mono's limit of 20).
    // The folder can't be made: the game's own folder (fail soft, logged). Switching refreshes the main menu's Continue.
    // [SOURCE] FileStorageProvider and SRML SaveHandler.GetModdedPath, read by reflection (2026-12-01): GetFullFilePath /
    //          GetAvailableGames call SavePath; LoadDataStream / StoreDataStream / FileExists go through ToPath.
    // [PERFORMANCE] Per save file call: a counter up and down and one check; no allocation. A folder is created once
    //               per switch. Nothing per frame.

    /// <summary>Points the game's save folder at the current Career profile's folder.</summary>
    internal static class CareerSaveFolder
    {
        private const string HarmonyId = "slimecow.core.careersavefolder";
        private const string FolderName = "Careers";

        private static string _redirect; // the current profile's folder; null = the game's own (Beatrix)
        private static int _saveFileCalls; // > 0 while the game works with save files (main thread only)

        /// <summary>The folder of a profile's saves: null for Beatrix (the game's own folder).</summary>
        internal static string FolderOf(CareerProfile profile)
        {
            if (profile == null || profile.Id == CareerLibrary.BeatrixId) return null;
            return Path.GetFullPath(Path.Combine(SettingsRegistry.ConfigDirectory, CoreSettings.ModId, FolderName, profile.Id));
        }

        /// <summary>
        /// [CHANGED] 2026-12-02 (slice 6): where Slimecow keeps a profile's own files (e.g. achievement counts): its save
        /// folder, or for Beatrix "Careers/beatrix" in Core's config (never the game's save folder). Never null.
        /// </summary>
        internal static string DataFolderOf(CareerProfile profile) =>
            FolderOf(profile) ?? Path.GetFullPath(Path.Combine(SettingsRegistry.ConfigDirectory, CoreSettings.ModId, FolderName, CareerLibrary.BeatrixId));

        /// <summary>Installs the patches and follows the current profile (whole session). Call once from Main.PreLoad, after CareerLibrary.Load.</summary>
        internal static void Init()
        {
            CareerGameProfile.Init();
            Follow();
            CareerLibrary.Changed += Follow;
            var harmony = new Harmony(HarmonyId);
            harmony.CreateClassProcessor(typeof(SavePathPatch)).Patch();
            harmony.CreateClassProcessor(typeof(FullFilePathPatch)).Patch();
            harmony.CreateClassProcessor(typeof(AvailableGamesPatch)).Patch();
            harmony.CreateClassProcessor(typeof(ProfileLoadPatch)).Patch();
            harmony.CreateClassProcessor(typeof(ProfileStorePatch)).Patch();
            Main.Log.Debug($"CareerSaveFolder: saves of '{CareerLibrary.Current.Name}' in {_redirect ?? "the game's folder"}.");
        }

        // The current profile's folder (created now, so the game can list and write it).
        private static void Follow()
        {
            try
            {
                string folder = FolderOf(CareerLibrary.Current);
                if (folder != null) Directory.CreateDirectory(folder);
                if (folder == _redirect) return;
                CareerGameProfile.SaveLoaded(); // [CHANGED] 2026-12-02 (slice 5): into the old folder, before it changes
                _redirect = folder;
                if (Main.Log.DebugEnabled) Main.Log.Debug($"CareerSaveFolder: now {folder ?? "the game's folder"}.");
                CareerGameProfile.LoadCurrent();
                RefreshMainMenu();
            }
            catch (Exception e)
            {
                _redirect = null;
                Main.Log.Error("CareerSaveFolder: the profile's folder couldn't be made; the game's folder is used: " + e);
            }
        }

        // ---- The main menu's Continue / Load Game ([CHANGED] 2026-12-01, Mistress's test) ---------------------------
        // The game's Continue is "the last played game" from its game profile (SavedProfile.ContinueGameName), shared by
        // every Career profile. When it isn't in the current profile's folder, it becomes that profile's newest save (or
        // none). Load Game is hidden while the profile has no saves (Mistress).
        // [SOURCE] AutoSaveDirector.GetSaveToContinue / HasContinue, MainMenuUI.MaybeShowContinue (reflection).
        // [PERFORMANCE] Per main menu visit and per switch: the game's own save list (reads each save's summary). Not per frame.

        /// <summary>Fixes the main menu's Continue and Load Game for the current profile. No-op off the main menu.</summary>
        internal static void RefreshMainMenu()
        {
            try
            {
                var menu = VanillaMainMenu.Menu();
                var director = SRSingleton<GameContext>.Instance?.AutoSaveDirector;
                if (menu == null || director == null || director.ProfileManager == null) return;
                var games = director.AvailableGamesByGameName();
                string current = director.ProfileManager.ContinueGameName;
                if (string.IsNullOrEmpty(current) || !games.ContainsKey(current))
                    director.ProfileManager.ContinueGameName = Newest(games) ?? "";
                menu.MaybeShowContinue(); // the game's own check
                if (menu.loadBtn != null) menu.loadBtn.gameObject.SetActive(games.Count > 0);
                if (Main.Log.DebugEnabled)
                    Main.Log.Debug($"CareerSaveFolder: {games.Count} games, continue '{director.ProfileManager.ContinueGameName}'.");
            }
            catch (Exception e) { Main.Log.Error("CareerSaveFolder: refreshing the main menu failed: " + e); }
        }

        // The game with the most recent save, or null.
        private static string Newest(Dictionary<string, List<GameData.Summary>> games)
        {
            string newest = null;
            var latest = DateTimeOffset.MinValue;
            foreach (var game in games)
                foreach (var summary in game.Value)
                    if (summary != null && summary.saveTimestamp > latest) { latest = summary.saveTimestamp; newest = game.Key; }
            return newest;
        }

        /// <summary>The game's own save folder (Beatrix's), or null without a game context. SavePath outside a save file call is never redirected.</summary>
        internal static string GameFolder()
        {
            var storage = SRSingleton<GameContext>.Instance?.AutoSaveDirector?.StorageProvider as FileStorageProvider;
            return storage != null ? Path.GetFullPath(storage.SavePath()) : null;
        }

        // ---- A deleted profile's saves ([CHANGED] 2026-12-02, Mistress, Career slice 3c) ------------------------------
        // A game is its rotating save files "<game>_<n>.sav", SRML's "<game>_<n>.mod" and our "<game>.slimecow.json"; the
        // game's name already starts with its creation time ("20261201194317_Game1"), so a clash with Beatrix's games only
        // happens for games started in the same second. Then the moved game's file name gets "-<profile id>" (Mistress,
        // option A: rename, never overwrite); the name shown in Load Game lives inside the save and stays.
        // Everything is checked before the first file moves; a failure leaves the profile in place (the caller keeps it).
        // [SOURCE] The save file names in the game's folder (2026-12-02); File.Move never overwrites.
        // [PERFORMANCE] Once per delete: two folder listings and a move per file. Not per frame.

        private const string SaveExtension = ".sav", ModExtension = ".mod";

        /// <summary>
        /// Moves every game of <paramref name="profile"/> into the game's own folder (Beatrix's), renaming a game whose
        /// name is taken, and marks them Beatrix's. Then removes the profile's folder (if nothing else is left in it).
        /// False if anything failed (logged); <paramref name="games"/> = games moved.
        /// </summary>
        internal static bool MoveToBeatrix(CareerProfile profile, out int games)
        {
            games = 0;
            string from = FolderOf(profile), to = GameFolder();
            if (from == null || to == null) return false;
            if (!Directory.Exists(from)) return true;
            try
            {
                var taken = GameNames(Directory.GetFiles(to));
                var targets = new Dictionary<string, string>(); // game → its name in Beatrix's folder
                var moves = new List<KeyValuePair<string, string>>();
                foreach (var path in Directory.GetFiles(from))
                {
                    string file = Path.GetFileName(path), game = GameNameOf(file);
                    if (game == null) continue; // not a save file: stays (the folder is kept then)
                    if (!targets.TryGetValue(game, out string target))
                    {
                        target = taken.Contains(game) ? FreeName(game, profile, taken) : game;
                        taken.Add(target);
                        targets[game] = target;
                    }
                    moves.Add(new KeyValuePair<string, string>(path, Path.Combine(to, target + file.Substring(game.Length))));
                }
                foreach (var move in moves)
                    if (File.Exists(move.Value)) { Main.Log.Error($"CareerSaveFolder: {move.Value} exists already; nothing moved."); return false; }

                foreach (var move in moves) File.Move(move.Key, move.Value);
                foreach (var target in targets.Values) SaveInfo.SetProfileInFile(Path.Combine(to, target + SaveInfo.Extension), null);
                games = targets.Count;
                Main.Log.Debug($"CareerSaveFolder: moved {games} games ({moves.Count} files) of '{profile.Name}' to the game's folder.");
                CareerGameProfile.DeleteFiles(from); // its achievements go with it (Mistress, slice 5)
                AchievementCounts.DeleteFile(from);  // and its counts (slice 6)
                RemoveIfEmpty(from);
                return true;
            }
            catch (Exception e) { Main.Log.Error($"CareerSaveFolder: moving the saves of '{profile.Name}' failed: {e}"); return false; }
        }

        /// <summary>Deletes <paramref name="profile"/>'s save folder and everything in it. False if it failed (logged). Never Beatrix's.</summary>
        internal static bool DeleteSaves(CareerProfile profile)
        {
            string folder = FolderOf(profile);
            if (folder == null) return false;
            try
            {
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
                Main.Log.Debug($"CareerSaveFolder: deleted the saves of '{profile.Name}' ({folder}).");
                return true;
            }
            catch (Exception e) { Main.Log.Error($"CareerSaveFolder: deleting the saves of '{profile.Name}' failed: {e}"); return false; }
        }

        // "<game>_<n>.sav" / "<game>_<n>.mod" / "<game>.slimecow.json" → "<game>"; anything else null.
        private static string GameNameOf(string file)
        {
            if (file.EndsWith(SaveInfo.Extension, StringComparison.OrdinalIgnoreCase))
                return file.Substring(0, file.Length - SaveInfo.Extension.Length);
            string ext = Path.GetExtension(file);
            if (!string.Equals(ext, SaveExtension, StringComparison.OrdinalIgnoreCase)
                && !string.Equals(ext, ModExtension, StringComparison.OrdinalIgnoreCase)) return null;
            string name = Path.GetFileNameWithoutExtension(file);
            int cut = name.LastIndexOf('_');
            return cut > 0 ? name.Substring(0, cut) : null;
        }

        private static HashSet<string> GameNames(string[] files)
        {
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var path in files)
            {
                string game = GameNameOf(Path.GetFileName(path));
                if (game != null) names.Add(game);
            }
            return names;
        }

        // "<game>-<profile id's hex>" (then "-2", "-3", … if even that is taken). Only file-name-safe characters.
        private static string FreeName(string game, CareerProfile profile, HashSet<string> taken)
        {
            string tag = profile.Id.Substring(profile.Id.LastIndexOf('-') + 1);
            string name = game + "-" + tag;
            for (int n = 2; taken.Contains(name); n++) name = game + "-" + tag + "-" + n;
            Main.Log.Debug($"CareerSaveFolder: '{game}' exists in the game's folder; moved as '{name}'.");
            return name;
        }

        private static void RemoveIfEmpty(string folder)
        {
            if (Directory.GetFileSystemEntries(folder).Length > 0)
            {
                Main.Log.Warn($"CareerSaveFolder: {folder} still holds other files; kept.");
                return;
            }
            Directory.Delete(folder);
        }

        // SavePath: the current profile's folder, but only while the game works with save files.
        [HarmonyPatch(typeof(FileStorageProvider), nameof(FileStorageProvider.SavePath))]
        private static class SavePathPatch
        {
            private static void Postfix(ref string __result)
            {
                if (_saveFileCalls > 0 && _redirect != null) __result = _redirect;
            }
        }

        // Every save file (the game's .sav, SRML's .mod, our SaveInfo).
        [HarmonyPatch(typeof(FileStorageProvider), nameof(FileStorageProvider.GetFullFilePath))]
        private static class FullFilePathPatch
        {
            private static void Prefix() => _saveFileCalls++;
            private static Exception Finalizer(Exception __exception) { _saveFileCalls--; return __exception; }
        }

        // The save list (Continue, Load Game, New Game's names).
        [HarmonyPatch(typeof(FileStorageProvider), nameof(FileStorageProvider.GetAvailableGames))]
        private static class AvailableGamesPatch
        {
            private static void Prefix() => _saveFileCalls++;
            private static Exception Finalizer(Exception __exception) { _saveFileCalls--; return __exception; }
        }

        // [CHANGED] 2026-12-02 (Mistress, Career slice 5): the game profile (slimerancher.prf: achievements, Continue's
        // game, DLC) is per Career profile too, so it's read / written in the profile's folder. Only that file: the
        // settings (slimerancher.cfg) go through the same methods and stay shared. HasProfile / GetProfileData /
        // StoreProfileData / FileExists are 12-13 bytes of IL (may be inlined), so the two stream methods (93 / 121)
        // are patched instead. [SOURCE] FileStorageProvider (reflection, 2026-12-02).
        // [PERFORMANCE] Per profile / settings read or write: one string compare.
        private static bool IsProfileFile(string fileName) => fileName == FileStorageProvider.PROFILE_FILENAME;

        [HarmonyPatch(typeof(FileStorageProvider), nameof(FileStorageProvider.LoadDataStream))]
        private static class ProfileLoadPatch
        {
            private static void Prefix(string fileName, out bool __state) { __state = IsProfileFile(fileName); if (__state) _saveFileCalls++; }
            private static Exception Finalizer(Exception __exception, bool __state) { if (__state) _saveFileCalls--; return __exception; }
        }

        [HarmonyPatch(typeof(FileStorageProvider), nameof(FileStorageProvider.StoreDataStream))]
        private static class ProfileStorePatch
        {
            private static void Prefix(string fileName, out bool __state) { __state = IsProfileFile(fileName); if (__state) _saveFileCalls++; }
            private static Exception Finalizer(Exception __exception, bool __state) { if (__state) _saveFileCalls--; return __exception; }
        }
    }
}
