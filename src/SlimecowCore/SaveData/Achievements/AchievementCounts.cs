using System;
using System.IO;
using Newtonsoft.Json.Linq;
using Slimecow.Core.Foundation;
using Achievement = AchievementsDirector.Achievement;

namespace Slimecow.Core.SaveData
{
    // [CHANGED] 2026-12-02: new (Mistress, Career slice 6). How many times each achievement was earned in a Career
    // profile: +1 per ranch (save) that earns it (Mistress). Shown later on the two Achievements pages (Career menu,
    // Slimepedia). One small file per profile, "achievement_counts.json" in its data folder (Beatrix's in Core's config,
    // never the game's save folder); it goes with a deleted profile. Achievements by name, so unknown ones are kept.
    // [SOURCE] Our CareerLibrary / JsonFile handling.
    // [PERFORMANCE] Read once per profile when first needed; one small write per ranch achievement earned.

    /// <summary>Times each achievement was earned, per Career profile.</summary>
    internal static class AchievementCounts
    {
        private const string FileName = "achievement_counts.json";
        private const string KeyVersion = "version", KeyCounts = "counts";
        private const int FormatVersion = 1;

        private static CareerProfile _loadedFor;
        private static JObject _counts = new JObject();

        /// <summary>Times <paramref name="achievement"/> was earned in <paramref name="profile"/> (0 if never).</summary>
        internal static int Get(CareerProfile profile, Achievement achievement)
        {
            Load(profile);
            var token = _counts[achievement.ToString()];
            return token != null && token.Type == JTokenType.Integer ? (int)token : 0;
        }

        /// <summary>Counts one more earn of <paramref name="achievement"/> in <paramref name="profile"/> and saves. Never throws (logged).</summary>
        internal static void Add(CareerProfile profile, Achievement achievement)
        {
            try
            {
                int count = Get(profile, achievement) + 1;
                _counts[achievement.ToString()] = count;
                string path = PathFor(profile);
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                JsonFile.WriteAtomic(path, new JObject { [KeyVersion] = FormatVersion, [KeyCounts] = _counts }, Main.Log);
                Main.Log.Debug($"AchievementCounts: '{profile.Name}' earned {achievement} {count} times.");
            }
            catch (Exception e) { Main.Log.Error($"AchievementCounts: counting {achievement} failed: {e}"); }
        }

        /// <summary>Deletes the counts file in a profile's <paramref name="folder"/>. Never throws (logged).</summary>
        internal static void DeleteFile(string folder)
        {
            try
            {
                string path = Path.Combine(folder, FileName);
                if (File.Exists(path)) File.Delete(path);
                if (_loadedFor != null && CareerSaveFolder.DataFolderOf(_loadedFor) == folder) _loadedFor = null;
            }
            catch (Exception e) { Main.Log.Warn($"AchievementCounts: deleting {folder}'s counts failed: {e.Message}"); }
        }

        private static void Load(CareerProfile profile)
        {
            if (profile == _loadedFor) return;
            _loadedFor = profile;
            _counts = JsonFile.TryRead(PathFor(profile), Main.Log, out var json) == JsonReadResult.Ok && json[KeyCounts] is JObject counts
                ? counts : new JObject();
        }

        private static string PathFor(CareerProfile profile) => Path.Combine(CareerSaveFolder.DataFolderOf(profile), FileName);
    }
}
