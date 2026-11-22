using System;
using System.Collections.Generic;
using System.IO;
using MonomiPark.SlimeRancher.Persist;

namespace SlimecowCore.Saves
{
    // [CHANGED] Changes a save's name, icon and game mode on disk (Mistress: Edit Save). Uses the game's own save classes:
    // read through the StorageProvider, load into GameV12, change the fields, write it back the way AutoSaveDirector
    // does (FileStorageProvider writes a .tmp first and swaps it in). Only the game's newest save file is edited (the
    // one the Save Manager shows); older autosaves keep the old values until the game rotates them out.
    // Before a mode change the save file is copied to "<save>.sav.bak" (Mistress: only then).
    // Allowed mode changes (Mistress): within the category, mostly only easier; Rush is locked.
    // [SOURCE] SavedGame (Load / Save / LoadSummary, Pull: summary.gameMode / iconId copied from the player data),
    //          AutoSaveDirector.SaveGame, FileStorageProvider (GetGameData, StoreGameData, GetFullFilePath) decompiles.
    // [PERFORMANCE] One read + one write of a save (a few MB) per Confirm. Nothing per frame.

    /// <summary>Save file edits and the game mode change rules.</summary>
    internal static class SaveEditor
    {
        private const string BackupExtension = ".bak";

        // What each mode may become. Future Slimecow modes (Survival, the Hardcore versions) add one line each:
        //   Survival → Adventure, Casual; Hardcore Survival → Survival, Hardcore Adventure, Adventure, Casual;
        //   Hardcore Adventure → Adventure, Casual.
        private static readonly Dictionary<PlayerState.GameMode, PlayerState.GameMode[]> AllowedChanges =
            new Dictionary<PlayerState.GameMode, PlayerState.GameMode[]>
            {
                { PlayerState.GameMode.CLASSIC, new[] { PlayerState.GameMode.CASUAL } },
                { PlayerState.GameMode.CASUAL, new[] { PlayerState.GameMode.CLASSIC } },
            };

        /// <summary>True if a save in <paramref name="from"/> may be switched to <paramref name="to"/> (same = true).</summary>
        public static bool CanChangeMode(PlayerState.GameMode from, PlayerState.GameMode to)
        {
            if (from == to) return true;
            return AllowedChanges.TryGetValue(from, out var allowed) && Array.IndexOf(allowed, to) >= 0;
        }

        /// <summary>
        /// Writes the new values into the save behind <paramref name="save"/>. Returns false (with
        /// <paramref name="error"/>) if anything failed; the save file is then unchanged.
        /// </summary>
        public static bool Apply(GameData.Summary save, string displayName, Identifiable.Id icon, PlayerState.GameMode mode,
                                 out string error)
        {
            error = null;
            try
            {
                var storage = SRSingleton<GameContext>.Instance.AutoSaveDirector.StorageProvider;
                var game = Read(storage, save.saveName);
                if (!CanChangeMode(game.player.gameMode, mode))
                {
                    error = $"'{game.player.gameMode}' can't be changed to '{mode}'.";
                    return false;
                }
                if (game.player.gameMode != mode) Backup(storage, save.saveName);

                game.displayName = displayName;
                game.player.gameIconId = icon;
                game.player.gameMode = mode;
                if (game.summary != null) // the copy the Save Manager reads
                {
                    game.summary.iconId = icon;
                    game.summary.gameMode = mode;
                }
                Write(storage, save.saveName, displayName, game);
                Main.Log.Info($"Save '{save.displayName}' edited: name '{displayName}', icon {icon}, mode {mode}.");
                return true;
            }
            catch (Exception e)
            {
                Main.Log.Error($"SaveEditor: editing '{save.displayName}' failed: {e}");
                error = e.Message;
                return false;
            }
        }

        private static GameV12 Read(StorageProvider storage, string saveName)
        {
            var game = new GameV12();
            using (var stream = new MemoryStream())
            {
                storage.GetGameData(saveName, stream);
                stream.Seek(0L, SeekOrigin.Begin);
                game.Load(stream);
            }
            return game;
        }

        private static void Write(StorageProvider storage, string saveName, string displayName, GameV12 game)
        {
            using (var stream = new MemoryStream())
            {
                game.Write(stream);
                stream.Seek(0L, SeekOrigin.Begin);
                storage.StoreGameData(storage.GetGameId(saveName), displayName, saveName, stream);
            }
            storage.Flush();
        }

        // A copy of the save file next to it (overwrites an older backup of the same file).
        private static void Backup(StorageProvider storage, string saveName)
        {
            if (!(storage is FileStorageProvider files))
            {
                Main.Log.Warn("SaveEditor: saves aren't plain files here; no backup made.");
                return;
            }
            string path = files.GetFullFilePath(saveName);
            File.Copy(path, path + BackupExtension, true);
            Main.Log.Info($"Save backed up to {path + BackupExtension}");
        }
    }
}
