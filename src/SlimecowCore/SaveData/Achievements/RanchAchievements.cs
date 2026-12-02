using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using SRML.SR;
using SRML.SR.SaveSystem;
using SRML.SR.SaveSystem.Data;
using UnityEngine.SceneManagement;
using Slimecow.Core.Foundation;
using Achievement = AchievementsDirector.Achievement;
using BoolStat = AchievementsDirector.BoolStat;
using EnumStat = AchievementsDirector.EnumStat;
using IntStat = AchievementsDirector.IntStat;

namespace Slimecow.Core.SaveData
{
    // [CHANGED] 2026-12-02: new (Mistress, Career slice 6: Ranch achievements). The loaded save's (ranch's) achievements:
    // the ones it earned and its own copy of the career's achievement counters (the game's profile stats: plorts sold,
    // food types fed, …), so a ranch counts only its own progress. The per-save game stats (gadgets, sleep times) are the
    // game's own already. Stored inside the save (SRML's per-mod world data, one JSON string), so it travels with it.
    // A save from before this slice (or a new game) starts empty (Mistress). Reset on every main menu visit; active only
    // while a game is loaded.
    // Format: { version, earned: [names], ints: { name: n }, bools: [names], enums: { name: ["Type:Value"] } }. Unknown
    // names are skipped (a game update or removed mod), so old data keeps loading.
    // [SOURCE] SRML SaveRegistry.RegisterWorldDataLoadDelegate / SaveDelegate + CompoundDataPiece (read from SRML.dll);
    //          ProfileAchievesModel's three stat dictionaries (reflection, 2026-12-02).
    // [PERFORMANCE] One small JSON write per game save, one read per load. The dictionaries are reused.

    /// <summary>The loaded ranch's achievements and counters.</summary>
    internal static class RanchAchievements
    {
        private const string DataKey = "ranchAchievements";
        private const string KeyVersion = "version", KeyEarned = "earned", KeyInts = "ints", KeyBools = "bools", KeyEnums = "enums";
        private const int FormatVersion = 1;
        private const char EnumSeparator = ':';

        /// <summary>The achievements this ranch earned.</summary>
        internal static readonly HashSet<Achievement> Earned = new HashSet<Achievement>();
        /// <summary>The ranch's copy of the career's counters (swapped into the game's model while checking).</summary>
        internal static Dictionary<IntStat, int> Ints = new Dictionary<IntStat, int>();
        internal static Dictionary<BoolStat, bool> Bools = new Dictionary<BoolStat, bool>();
        internal static Dictionary<EnumStat, HashSet<Enum>> Enums = new Dictionary<EnumStat, HashSet<Enum>>();

        /// <summary>True while a game is loaded (not on the main menu).</summary>
        internal static bool Active { get; private set; }

        /// <summary>Hooks SRML's save / load and the main menu (whole session). Call once from Main.PreLoad.</summary>
        internal static void Init()
        {
            SaveRegistry.RegisterWorldDataLoadDelegate(Read);
            SaveRegistry.RegisterWorldDataSaveDelegate(Write);
            SRCallbacks.OnSaveGameLoaded += _ => OnGameLoaded();
            SceneManager.sceneLoaded += (scene, _) => { if (scene.name == VanillaTitle.SceneName) Reset(); };
        }

        // [CHANGED] 2026-12-02 (Mistress's test): SRML hands a new game the world data of the last loaded save (its load
        // delegate ran with 9 counters for a new game), so a new game starts empty here (runs after the load delegate).
        private static void OnGameLoaded()
        {
            try
            {
                if (SRSingleton<GameContext>.Instance.AutoSaveDirector.IsNewGame())
                {
                    Reset();
                    Main.Log.Debug("RanchAchievements: new game, starting empty.");
                }
            }
            catch (Exception e) { Reset(); Main.Log.Error("RanchAchievements: checking for a new game failed (starting empty): " + e); }
            Active = true;
        }

        private static void Reset()
        {
            Active = false;
            Earned.Clear();
            Ints.Clear();
            Bools.Clear();
            Enums.Clear();
        }

        // ---- Save / load ---------------------------------------------------------------------------------------------

        private static void Write(CompoundDataPiece data)
        {
            try
            {
                var earned = new JArray();
                foreach (var a in Earned) earned.Add(a.ToString());
                var ints = new JObject();
                foreach (var pair in Ints) ints[pair.Key.ToString()] = pair.Value;
                var bools = new JArray();
                foreach (var pair in Bools) if (pair.Value) bools.Add(pair.Key.ToString());
                var enums = new JObject();
                foreach (var pair in Enums)
                {
                    var values = new JArray();
                    foreach (var value in pair.Value) values.Add(value.GetType().FullName + EnumSeparator + value);
                    enums[pair.Key.ToString()] = values;
                }
                var json = new JObject
                {
                    [KeyVersion] = FormatVersion, [KeyEarned] = earned, [KeyInts] = ints, [KeyBools] = bools, [KeyEnums] = enums,
                };
                data.SetPiece(DataKey, json.ToString(Newtonsoft.Json.Formatting.None));
            }
            catch (Exception e) { Main.Log.Error("RanchAchievements: writing the ranch's achievements failed: " + e); }
        }

        private static void Read(CompoundDataPiece data)
        {
            Reset();
            try
            {
                if (!data.HasPiece(DataKey)) { Main.Log.Debug("RanchAchievements: this save has none yet."); return; }
                var json = JObject.Parse(data.GetValue<string>(DataKey));
                if (json[KeyEarned] is JArray earned)
                    foreach (var token in earned) if (TryParse(token, out Achievement a)) Earned.Add(a);
                if (json[KeyInts] is JObject ints)
                    foreach (var pair in ints) if (TryParse(pair.Key, out IntStat s) && pair.Value.Type == JTokenType.Integer) Ints[s] = (int)pair.Value;
                if (json[KeyBools] is JArray bools)
                    foreach (var token in bools) if (TryParse(token, out BoolStat s)) Bools[s] = true;
                if (json[KeyEnums] is JObject enums)
                    foreach (var pair in enums) if (TryParse(pair.Key, out EnumStat s) && pair.Value is JArray values) Enums[s] = ReadEnums(values);
                Main.Log.Debug($"RanchAchievements: loaded {Earned.Count} achievements, {Ints.Count + Bools.Count + Enums.Count} counters.");
            }
            catch (Exception e) { Reset(); Main.Log.Error("RanchAchievements: reading the ranch's achievements failed (starting empty): " + e); }
        }

        private static HashSet<Enum> ReadEnums(JArray values)
        {
            var set = new HashSet<Enum>();
            var assembly = typeof(AchievementsDirector).Assembly;
            foreach (var token in values)
            {
                string text = token.Type == JTokenType.String ? (string)token : null;
                int cut = text?.LastIndexOf(EnumSeparator) ?? -1;
                if (cut <= 0) continue;
                var type = assembly.GetType(text.Substring(0, cut)) ?? Type.GetType(text.Substring(0, cut));
                string name = text.Substring(cut + 1);
                if (type != null && type.IsEnum && Enum.IsDefined(type, name)) set.Add((Enum)Enum.Parse(type, name));
            }
            return set;
        }

        private static bool TryParse<T>(JToken token, out T value) where T : struct
        {
            value = default(T);
            return token.Type == JTokenType.String && TryParse((string)token, out value);
        }

        private static bool TryParse<T>(string name, out T value) where T : struct
        {
            value = default(T);
            if (string.IsNullOrEmpty(name) || !Enum.IsDefined(typeof(T), name)) return false;
            value = (T)Enum.Parse(typeof(T), name);
            return true;
        }
    }
}
