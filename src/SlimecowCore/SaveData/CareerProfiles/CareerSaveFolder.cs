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

        /// <summary>Installs the patches and follows the current profile (whole session). Call once from Main.PreLoad, after CareerLibrary.Load.</summary>
        internal static void Init()
        {
            Follow();
            CareerLibrary.Changed += Follow;
            var harmony = new Harmony(HarmonyId);
            harmony.CreateClassProcessor(typeof(SavePathPatch)).Patch();
            harmony.CreateClassProcessor(typeof(FullFilePathPatch)).Patch();
            harmony.CreateClassProcessor(typeof(AvailableGamesPatch)).Patch();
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
                _redirect = folder;
                if (Main.Log.DebugEnabled) Main.Log.Debug($"CareerSaveFolder: now {folder ?? "the game's folder"}.");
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
    }
}
