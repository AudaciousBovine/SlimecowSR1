using System;
using SRML.SR;
using SRML.SR.SaveSystem;
using UnityEngine;

namespace Slimecow.Core.SaveData
{
    // Fills each game's SaveInfo whenever the game saves (SRML's save callback, no patch).
    // - Owner ([CHANGED] 2026-12-01, Mistress, Career profiles): decided when a game is loaded. A new game (the game's
    //   AutoSaveDirector.IsNewGame) belongs to the current Career profile; any other keeps what its file says (none =
    //   Beatrix: existing / vanilla saves are Beatrix's).
    // - Play time: Unity's game clock (Time.time) between load and each save; it stops while paused (Mistress: paused
    //   time doesn't count).
    // - Ranch expansions: the game's purchase flags (ProgressDirector). Zones: Slimepedia entries unlocked on first
    //   entry (Mistress's idea), minus the two unlocked from the start. Discoveries: entries beyond the starting ones.
    // - Slimes: every slime actor (largos included) inside a corral (CorralRegion.IsWithin, as the corral achievements).
    // [CHANGED] Restructure (2026-12-01): split out of the old SaveInfo (Legacy/Saves/SaveInfo.cs); the owner is new.
    // [SOURCE] SRML SaveRegistry.RegisterWorldDataSaveDelegate / SRCallbacks.OnSaveGameLoaded (read from SRML.dll);
    //          AutoSaveDirector.IsNewGame, PediaDirector.IsUnlocked, GameModel.AllActors, Identifiable.IsSlime,
    //          CorralRegion.IsWithin (game DLL, by reflection).
    // [PERFORMANCE] Per game save: one pass over the actors plus a tiny JSON read and write. Nothing per frame.

    /// <summary>Writes each game's SaveInfo when the game saves.</summary>
    internal static class SaveInfoCollector
    {
        // Ranch and zones read like levels: a new game is 1 (the home ranch), each expansion / zone adds one (Mistress).
        // Discoveries and slimes start at 0.
        private const int StartLevel = 1;

        // Ranch expansions = the game's purchase flags (their Slimepedia entries start unlocked, Mistress).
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

        private static float _playMark;      // Time.time when the current game was loaded or last saved
        private static string _newGameOwner; // the Career profile a new game goes to (null: not a new game)

        /// <summary>Hooks SRML's load / save callbacks (whole session). Call once from Main.PreLoad.</summary>
        internal static void Init()
        {
            SRCallbacks.OnSaveGameLoaded += _ => OnGameLoaded();
            SaveRegistry.RegisterWorldDataSaveDelegate(_ => OnGameSaved());
        }

        private static void OnGameLoaded()
        {
            _playMark = Time.time;
            try
            {
                bool isNew = SRSingleton<GameContext>.Instance.AutoSaveDirector.IsNewGame();
                _newGameOwner = isNew ? CareerLibrary.Current.Id : null;
                if (Main.Log.DebugEnabled)
                    Main.Log.Debug($"SaveInfo: game loaded ({(isNew ? "new, for '" + CareerLibrary.Current.Name + "'" : "existing")}).");
            }
            catch (Exception e) { _newGameOwner = null; Main.Log.Error("SaveInfo: reading the loaded game failed: " + e); }
        }

        private static void OnGameSaved()
        {
            try
            {
                var director = SRSingleton<GameContext>.Instance.AutoSaveDirector;
                string gameName = director.SavedGame.GetName();
                if (string.IsNullOrEmpty(gameName)) return;

                var info = SaveInfo.Load(gameName) ?? new SaveInfo();
                if (_newGameOwner != null) { info.Profile = _newGameOwner; _newGameOwner = null; } // once: then it's stored
                if (info.Created == null) info.Created = DateTimeOffset.Now; // first save of a new game
                info.PlaySeconds = (info.PlaySeconds ?? 0d) + Math.Max(0f, Time.time - _playMark);
                _playMark = Time.time;
                CollectProgress(info, SRSingleton<SceneContext>.Instance);
                info.Write(gameName);
                if (Main.Log.DebugEnabled)
                    Main.Log.Debug($"SaveInfo '{gameName}': profile '{CareerLibrary.OwnerOf(info.Profile).Name}', played {info.PlaySeconds:0} s, " +
                                   $"expansions {info.RanchExpansions}, zones {info.Zones}, corral slimes {info.CorralSlimes}, discoveries {info.Discoveries}.");
            }
            catch (Exception e) { Main.Log.Error("SaveInfo: updating the save info failed: " + e); }
        }

        private static void CollectProgress(SaveInfo info, SceneContext scene)
        {
            info.RanchExpansions = StartLevel + CountProgress(scene.ProgressDirector, ExpansionProgress);
            info.Zones = StartLevel + CountUnlocked(scene.PediaDirector, ZoneEntries);
            info.CorralSlimes = CountCorralSlimes(scene);
            info.Discoveries = NewDiscoveries(scene.PediaDirector);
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
    }
}
