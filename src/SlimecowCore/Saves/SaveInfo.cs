using System;
using System.IO;
using Newtonsoft.Json.Linq;
using SlimecowCore.Settings;
using SRML.SR;
using SRML.SR.SaveSystem;
using UnityEngine;

namespace SlimecowCore.Saves
{
    // [CHANGED] Slimecow's small per-game info file for the Save Manager's cards (Mistress): created date, play time,
    // ranch expansions, zones, slimes in corrals. "<game>.slimecow.json" next to the game's saves, keyed by the game's
    // name (the game rotates its save files: Game1_3, Game1_4, …). Written whenever the game saves, from SRML's save
    // callback (no patch); read on the main menu, where SRML's own per-save data isn't readable. Slimecow's in-game state
    // will use SRML's world data instead (it travels with each save). Only new / played saves get a file; older ones show
    // "–" until saved once (Mistress).
    // - Play time: Unity's game clock (Time.time) between load and each save; it stops while paused (Mistress: paused
    //   time doesn't count).
    // - Ranch expansions: the game's purchase flags (ProgressDirector). Zones: Slimepedia entries unlocked on first
    //   entry (Mistress's idea), minus the two unlocked from the start. Discoveries: entries beyond the starting ones.
    // - Slimes: every slime actor (largos included) inside a corral (CorralRegion.IsWithin, as the corral achievements).
    // Missing fields read as unknown, unknown fields are ignored (older / newer files keep loading).
    // [SOURCE] SRML SaveRegistry.RegisterWorldDataSaveDelegate / SRCallbacks.OnSaveGameLoaded (read from SRML.dll);
    //          PediaDirector.IsUnlocked, GameModel.AllActors, Identifiable.IsSlime, CorralRegion.IsWithin (game DLL);
    //          FileStorageProvider.SavePath (decompile).
    // [PERFORMANCE] Per save: one pass over the actors plus a tiny JSON write. Per Save Manager card: one small read.

    /// <summary>Per-game info shown on the Save Manager's cards. Null values = unknown.</summary>
    internal sealed class SaveInfo
    {
        private const string Extension = ".slimecow.json";
        private const string KeyVersion = "version", KeyCreated = "created", KeyPlaySeconds = "playSeconds",
            KeyExpansions = "ranchExpansions", KeyZones = "zones", KeyCorralSlimes = "corralSlimes", KeyDiscoveries = "discoveries";
        private const int FormatVersion = 1;
        // [CHANGED] Ranch and zones read like levels: a new game is 1 (the home ranch), each expansion / zone adds one
        // (Mistress). Discoveries and slimes start at 0.
        private const int StartLevel = 1;

        // [CHANGED] Ranch expansions = the game's purchase flags (their Slimepedia entries start unlocked, Mistress).
        private static readonly ProgressDirector.ProgressType[] ExpansionProgress =
        {
            ProgressDirector.ProgressType.UNLOCK_OVERGROWTH, ProgressDirector.ProgressType.UNLOCK_GROTTO,
            ProgressDirector.ProgressType.UNLOCK_DOCKS, ProgressDirector.ProgressType.UNLOCK_LAB,
        };
        // Zones = Slimepedia entries unlocked on first entry; world zones only, not characters' homes. The Ranch and
        // the Slime Sea are left out: unlocked from the start (Mistress).
        private static readonly PediaDirector.Id[] ZoneEntries =
        {
            PediaDirector.Id.REEF, PediaDirector.Id.QUARRY, PediaDirector.Id.MOSS,
            PediaDirector.Id.DESERT, PediaDirector.Id.RUINS, PediaDirector.Id.WILDS,
            PediaDirector.Id.VALLEY,
        };

        public DateTimeOffset? Created;
        public double? PlaySeconds;
        public int? RanchExpansions;
        public int? Zones;
        public int? CorralSlimes;
        public int? Discoveries; // [CHANGED] Slimepedia entries beyond the starting ones

        private static float _playMark; // Time.time when the current game was loaded or last saved

        /// <summary>Hooks SRML's load / save callbacks. Call once from PreLoad.</summary>
        internal static void Init()
        {
            SRCallbacks.OnSaveGameLoaded += _ => _playMark = Time.time;
            SaveRegistry.RegisterWorldDataSaveDelegate(_ => OnGameSaved());
        }

        /// <summary>The info for a game (by its name, GameData.Summary.name), or null if it has none.</summary>
        internal static SaveInfo Load(string gameName)
        {
            string path = PathFor(gameName);
            if (path == null || JsonFile.TryRead(path, Main.Log, out JObject json) != JsonReadResult.Ok) return null;
            return new SaveInfo
            {
                Created = DateValue(json[KeyCreated]),
                PlaySeconds = (double?)json[KeyPlaySeconds],
                RanchExpansions = (int?)json[KeyExpansions],
                Zones = (int?)json[KeyZones],
                CorralSlimes = (int?)json[KeyCorralSlimes],
                Discoveries = (int?)json[KeyDiscoveries],
            };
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

        // ---- Writing (on every game save) -------------------------------------------------------------------------

        private static void OnGameSaved()
        {
            try
            {
                var director = SRSingleton<GameContext>.Instance.AutoSaveDirector;
                string gameName = director.SavedGame.GetName();
                if (string.IsNullOrEmpty(gameName)) return;

                var info = Load(gameName) ?? new SaveInfo();
                if (info.Created == null) info.Created = DateTimeOffset.Now; // first save of a new game
                info.PlaySeconds = (info.PlaySeconds ?? 0d) + Math.Max(0f, Time.time - _playMark);
                _playMark = Time.time;
                var scene = SRSingleton<SceneContext>.Instance;
                info.RanchExpansions = StartLevel + CountProgress(scene.ProgressDirector, ExpansionProgress);
                info.Zones = StartLevel + CountUnlocked(scene.PediaDirector, ZoneEntries);
                info.CorralSlimes = CountCorralSlimes(scene);
                info.Discoveries = NewDiscoveries(scene.PediaDirector);
                info.Write(gameName);
                if (Main.Log.DebugEnabled)
                    Main.Log.Debug($"Save info '{gameName}': played {info.PlaySeconds:0} s, expansions {info.RanchExpansions}, " +
                                   $"zones {info.Zones}, corral slimes {info.CorralSlimes}, discoveries {info.Discoveries}.");
            }
            catch (Exception e) { Main.Log.Error("SaveInfo: updating the save info failed: " + e); }
        }

        private void Write(string gameName)
        {
            string path = PathFor(gameName);
            if (path == null) return;
            var json = new JObject
            {
                [KeyVersion] = FormatVersion,
                [KeyCreated] = Created?.ToString("o"),
                [KeyPlaySeconds] = PlaySeconds,
                [KeyExpansions] = RanchExpansions,
                [KeyZones] = Zones,
                [KeyCorralSlimes] = CorralSlimes,
                [KeyDiscoveries] = Discoveries,
            };
            JsonFile.WriteAtomic(path, json, Main.Log);
        }

        private static int CountUnlocked(PediaDirector pedia, PediaDirector.Id[] ids)
        {
            int n = 0;
            foreach (var id in ids) if (pedia.IsUnlocked(id)) n++;
            return n;
        }

        private static int CountProgress(ProgressDirector progress, ProgressDirector.ProgressType[] types)
        {
            int n = 0;
            foreach (var type in types) if (progress.HasProgress(type)) n++;
            return n;
        }

        // Unlocked entries minus the ones every new game starts with (the game's own list).
        private static int NewDiscoveries(PediaDirector pedia)
        {
            int starting = 0;
            foreach (var _ in pedia.GetInitUnlocked()) starting++;
            return Math.Max(0, pedia.GetUnlockedCount() - starting);
        }

        private static int CountCorralSlimes(SceneContext scene)
        {
            int n = 0;
            foreach (var actor in scene.GameModel.AllActors().Values)
            {
                if (actor == null || actor.transform == null || !Identifiable.IsSlime(actor.ident)) continue;
                if (CorralRegion.IsWithin(actor.transform.position)) n++;
            }
            return n;
        }

        // ---- Helpers ----------------------------------------------------------------------------------------------

        // Next to the game's saves; null if saves aren't plain files here.
        private static string PathFor(string gameName)
        {
            if (string.IsNullOrEmpty(gameName)) return null;
            var storage = SRSingleton<GameContext>.Instance.AutoSaveDirector.StorageProvider as FileStorageProvider;
            return storage != null ? Path.Combine(storage.SavePath(), gameName + Extension) : null;
        }

        private static DateTimeOffset? DateValue(JToken token)
        {
            if (token == null || token.Type == JTokenType.Null) return null;
            if (token.Type == JTokenType.Date) return token.ToObject<DateTimeOffset>();
            return DateTimeOffset.TryParse((string)token, out var date) ? date : (DateTimeOffset?)null;
        }
    }
}
