using System;
using System.IO;
using Newtonsoft.Json.Linq;
using Slimecow.Core.Foundation;

namespace Slimecow.Core.SaveData
{
    // Slimecow's small per-game info file (Mistress): "<game>.slimecow.json" next to the game's saves, keyed by the game's
    // name (the game rotates its save files: Game1_3, Game1_4, …, the game's name stays). Read on the main menu, where
    // SRML's own per-save data isn't readable; written by SaveInfoCollector whenever the game saves. Slimecow's in-game
    // state will use SRML's world data instead (it travels inside each save). Older saves have no file until played
    // once.
    // Missing fields read as unknown (null), unknown fields are kept when the file is written again (older / newer files
    // keep loading and keep their data).
    // [CHANGED] Restructure (2026-12-01): back from Legacy/Saves/SaveInfo.cs, split in two (one job each): this file is
    // the data + file; SaveInfoCollector fills it on each game save. New field Profile (Mistress, Career profiles: the
    // Career profile the save belongs to; null = Beatrix).
    // [SOURCE] Our old SaveInfo; FileStorageProvider.SavePath (decompile).
    // [PERFORMANCE] One small read per lookup, one small write per game save.

    /// <summary>Per-game info: Career owner and the Save Manager's card values. Null values = unknown.</summary>
    internal sealed class SaveInfo
    {
        /// <summary>The info file's ending: "&lt;game&gt;.slimecow.json".</summary>
        internal const string Extension = ".slimecow.json";
        private const string KeyVersion = "version", KeyProfile = "profile", KeyCreated = "created",
            KeyPlaySeconds = "playSeconds", KeyExpansions = "ranchExpansions", KeyZones = "zones",
            KeyCorralSlimes = "corralSlimes", KeyDiscoveries = "discoveries";
        private const int FormatVersion = 1;

        /// <summary>The Career profile's id this save belongs to (null = Beatrix, the vanilla profile).</summary>
        public string Profile;
        public DateTimeOffset? Created;
        public double? PlaySeconds;
        public int? RanchExpansions;
        public int? Zones;
        public int? CorralSlimes;
        public int? Discoveries; // Slimepedia entries beyond the starting ones

        private JObject _json; // as read (unknown fields are written back unchanged)

        /// <summary>The info for a game (its name, GameData.Summary.name), or null if it has none (or no game context yet).</summary>
        internal static SaveInfo Load(string gameName)
        {
            string path = PathFor(gameName);
            if (path == null || JsonFile.TryRead(path, Main.Log, out JObject json) != JsonReadResult.Ok) return null;
            return new SaveInfo
            {
                _json = json,
                Profile = json[KeyProfile]?.Type == JTokenType.String ? (string)json[KeyProfile] : null,
                Created = DateValue(json[KeyCreated]),
                PlaySeconds = (double?)json[KeyPlaySeconds],
                RanchExpansions = (int?)json[KeyExpansions],
                Zones = (int?)json[KeyZones],
                CorralSlimes = (int?)json[KeyCorralSlimes],
                Discoveries = (int?)json[KeyDiscoveries],
            };
        }

        /// <summary>Writes this info for <paramref name="gameName"/>. Returns false if it couldn't (logged).</summary>
        internal bool Write(string gameName)
        {
            string path = PathFor(gameName);
            if (path == null) return false;
            var json = _json ?? new JObject();
            json[KeyVersion] = FormatVersion;
            json[KeyProfile] = Profile;
            json[KeyCreated] = Created?.ToString("o");
            json[KeyPlaySeconds] = PlaySeconds;
            json[KeyExpansions] = RanchExpansions;
            json[KeyZones] = Zones;
            json[KeyCorralSlimes] = CorralSlimes;
            json[KeyDiscoveries] = Discoveries;
            _json = json;
            return JsonFile.WriteAtomic(path, json, Main.Log);
        }

        /// <summary>
        /// [CHANGED] 2026-12-02 (Career slice 3c): sets the owner in the info file at <paramref name="path"/> (any folder;
        /// null = Beatrix), keeping its other fields. No file: nothing to do. Never throws (logged).
        /// </summary>
        internal static void SetProfileInFile(string path, string profileId)
        {
            try
            {
                if (!File.Exists(path) || JsonFile.TryRead(path, Main.Log, out JObject json) != JsonReadResult.Ok) return;
                json[KeyProfile] = profileId;
                JsonFile.WriteAtomic(path, json, Main.Log);
            }
            catch (Exception e) { Main.Log.Warn($"SaveInfo: setting the owner in {path} failed: {e.Message}"); }
        }

        /// <summary>Removes a game's info (its save was deleted). Never throws.</summary>
        internal static void Delete(string gameName)
        {
            try
            {
                string path = PathFor(gameName);
                if (path != null && File.Exists(path)) File.Delete(path);
            }
            catch (Exception e) { Main.Log.Warn($"SaveInfo: deleting the info of '{gameName}' failed: {e.Message}"); }
        }

        // Next to the game's saves; null if there's no game context yet or saves aren't plain files.
        // [CHANGED] 2026-12-01: built from the game's own save file path (as SRML builds its .mod path), so it follows the
        // Career profile's save folder (CareerSaveFolder). Game names have no dots, so only ".sav" is replaced.
        private static string PathFor(string gameName)
        {
            if (string.IsNullOrEmpty(gameName)) return null;
            var game = SRSingleton<GameContext>.Instance;
            var storage = game != null ? game.AutoSaveDirector.StorageProvider as FileStorageProvider : null;
            return storage != null ? Path.GetFullPath(Path.ChangeExtension(storage.GetFullFilePath(gameName), Extension)) : null;
        }

        private static DateTimeOffset? DateValue(JToken token)
        {
            if (token == null || token.Type == JTokenType.Null) return null;
            if (token.Type == JTokenType.Date) return token.ToObject<DateTimeOffset>();
            return DateTimeOffset.TryParse((string)token, out var date) ? date : (DateTimeOffset?)null;
        }
    }
}
