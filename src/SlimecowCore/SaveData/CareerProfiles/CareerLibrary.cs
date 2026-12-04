using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json.Linq;
using UnityEngine.SceneManagement;
using Slimecow.Core.Foundation;
using Slimecow.Core.Lang;
using Slimecow.Core.SettingsData;

namespace Slimecow.Core.SaveData
{
    // [CHANGED] 2026-12-01: new (Mistress, Career profiles v1). Every Career profile and which one is current.
    // - Beatrix is built in: the vanilla profile (existing saves and progress), always first, never stored, renamed or
    //   deleted.
    // - The player's profiles and the current one live in "careers.json" in Core's config folder (Mistress: next to the
    //   settings, safe from mod updates). An unreadable file is backed up and never overwritten this session.
    // - Which profile a save belongs to is stored with the save (SaveInfo.Profile; none = Beatrix), so a save's owner
    //   travels with it and vanilla saves are Beatrix's by themselves.
    // [SOURCE] Our ColorPresetLibrary (file handling, read-only guard, Changed event).
    // [PERFORMANCE] One small read at startup (Main.PreLoad), one small write per change. Nothing per frame.

    /// <summary>The Career profiles and the current one.</summary>
    public static class CareerLibrary
    {
        /// <summary>The built-in Beatrix profile's id (also what a save without an owner belongs to).</summary>
        public const string BeatrixId = "beatrix";

        private const string FileName = "careers.json";
        private const string KeyVersion = "version", KeyCurrent = "current", KeyProfiles = "profiles";
        private const int FormatVersion = 1;
        private const string IdPrefix = "career-";
        private const int IdLength = 8; // hex digits of a new GUID: plenty for a handful of profiles

        // [CHANGED] 2026-12-02 (Mistress): her full name "Beatrix LeBeau" (was "Beatrix"); never stored, so nothing to migrate.
        private static readonly CareerProfile Beatrix =
            new CareerProfile(BeatrixId, "Beatrix LeBeau", "Beatrix", "LeBeau", "", null, true);

        private static readonly List<CareerProfile> All = new List<CareerProfile> { Beatrix };
        private static CareerProfile _current = Beatrix;
        private static bool _readOnly;

        /// <summary>Every profile, Beatrix first, then the player's in creation order. Don't modify.</summary>
        public static IReadOnlyList<CareerProfile> Profiles => All;

        /// <summary>The current profile (never null; Beatrix when none was picked).</summary>
        public static CareerProfile Current => _current;

        /// <summary>The built-in Beatrix profile.</summary>
        public static CareerProfile BeatrixProfile => Beatrix;

        /// <summary>Fires after a profile is created, renamed, deleted or selected. Handler errors are logged.</summary>
        public static event Action Changed;

        private static string FilePath =>
            Path.GetFullPath(Path.Combine(SettingsRegistry.ConfigDirectory, CoreSettings.ModId, FileName));

        /// <summary>Loads the profiles. Call once (Main.PreLoad). Invalid entries are skipped (logged).</summary>
        internal static void Load()
        {
            var result = JsonFile.TryRead(FilePath, Main.Log, out var json);
            _readOnly = result == JsonReadResult.Unreadable;
            if (result != JsonReadResult.Ok) { Main.Log.Debug($"Career: {All.Count} profile (Beatrix), current Beatrix."); return; }

            if (json[KeyProfiles] is JArray profiles)
                foreach (var token in profiles)
                {
                    var profile = token is JObject entry ? CareerProfile.FromJson(entry) : null;
                    if (profile == null || Find(profile.Id) != null) { Main.Log.Warn($"{FileName}: skipped an invalid profile entry."); continue; }
                    All.Add(profile);
                }
            string current = json[KeyCurrent]?.Type == JTokenType.String ? (string)json[KeyCurrent] : null;
            _current = Find(current) ?? Beatrix;
            Main.Log.Debug($"Career: {All.Count} profiles from {FilePath}, current '{_current.Name}'.");
        }

        /// <summary>The profile with <paramref name="id"/>, or null.</summary>
        public static CareerProfile Find(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (var p in All) if (p.Id == id) return p;
            return null;
        }

        /// <summary>The profile a save's owner id points to: Beatrix for none or an unknown (deleted) one. Never null.</summary>
        public static CareerProfile OwnerOf(string profileId) => Find(profileId) ?? Beatrix;

        /// <summary>
        /// [CHANGED] 2026-12-03 (Mistress: a quick profile): the first "Rancher N" (N from 1) no profile uses as its first
        /// or profile name.
        /// </summary>
        public static string NextRancherName()
        {
            for (int n = 1; ; n++)
            {
                string candidate = CoreUITexts.CareerDefaultFirstName.Format(n);
                if (!Taken(candidate)) return candidate;
            }
        }

        private static bool Taken(string name)
        {
            foreach (var p in All)
                if (string.Equals(p.FirstName, name, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        /// <summary>
        /// Creates a profile. <paramref name="firstName"/> is required (null returned otherwise); the last name is
        /// optional; an empty <paramref name="name"/> becomes "First Last". Not
        /// selected; call <see cref="Select"/> for that.
        /// </summary>
        public static CareerProfile Create(string firstName, string lastName = null, string name = null, string icon = null)
        {
            if (string.IsNullOrEmpty(firstName?.Trim())) return null;
            var profile = new CareerProfile(NewId(), name?.Trim(), firstName.Trim(), lastName?.Trim(),
                                            icon, DateTimeOffset.Now, false);
            All.Add(profile);
            Saved();
            Main.Log.Debug($"Career: created '{profile.Name}' ({profile.Id}).");
            return profile;
        }

        /// <summary>
        /// [CHANGED] 2026-12-04 (Mistress: an Edit button; was Rename, unused): changes a player profile's names and icon,
        /// like <see cref="Create"/> (first name required; an empty <paramref name="name"/> becomes "First Last"). Its id,
        /// saves and achievements stay. False (nothing changed) for Beatrix, an unknown profile or no first name.
        /// </summary>
        public static bool Edit(CareerProfile profile, string firstName, string lastName, string name, string icon)
        {
            if (!IsEditable(profile) || string.IsNullOrEmpty(firstName?.Trim())) return false;
            profile.FirstName = firstName.Trim();
            profile.LastName = lastName?.Trim() ?? "";
            profile.Name = string.IsNullOrEmpty(name?.Trim()) ? CareerProfile.DefaultName(profile.FirstName, profile.LastName) : name.Trim();
            profile.Icon = icon ?? "";
            Saved();
            Main.Log.Debug($"Career: edited '{profile.Name}' ({profile.Id}).");
            return true;
        }

        /// <summary>
        /// Makes <paramref name="profile"/> the current one. False for an unknown profile, or outside the main menu
        /// ([CHANGED] 2026-12-01: the save folder follows the current profile, so never while a game is running; logged).
        /// </summary>
        public static bool Select(CareerProfile profile)
        {
            if (profile == null || !All.Contains(profile)) return false;
            if (profile == _current) return true;
            if (SceneManager.GetActiveScene().name != VanillaTitle.SceneName)
            {
                Main.Log.Warn($"Career: '{profile.Name}' can only be picked on the main menu.");
                return false;
            }
            _current = profile;
            Saved();
            Main.Log.Debug($"Career: current profile '{profile.Name}'.");
            return true;
        }

        /// <summary>
        /// Removes a player profile (Beatrix is never removed); if it was current, Beatrix becomes current. Its saves
        /// are the caller's to move or delete first (they'd fall back to Beatrix anyway: an unknown owner is Beatrix).
        /// </summary>
        public static bool Delete(CareerProfile profile)
        {
            if (!IsEditable(profile)) return false;
            All.Remove(profile);
            if (_current == profile) _current = Beatrix;
            Saved();
            Main.Log.Debug($"Career: deleted '{profile.Name}' ({profile.Id}).");
            return true;
        }

        private static bool IsEditable(CareerProfile profile) => profile != null && !profile.BuiltIn && All.Contains(profile);

        private static string NewId()
        {
            string id;
            do id = IdPrefix + Guid.NewGuid().ToString("N").Substring(0, IdLength);
            while (Find(id) != null);
            return id;
        }

        /// <summary>[CHANGED] 2026-12-04: tells listeners a profile's shown data changed (e.g. its achievements were reset).</summary>
        internal static void NotifyChanged()
        {
            try { Changed?.Invoke(); }
            catch (Exception e) { Main.Log.Error("CareerLibrary: a Changed handler failed: " + e); }
        }

        // Writes the file and tells listeners.
        private static void Saved()
        {
            WriteFile();
            try { Changed?.Invoke(); }
            catch (Exception e) { Main.Log.Error("CareerLibrary: a Changed handler failed: " + e); }
        }

        private static void WriteFile()
        {
            if (_readOnly)
            {
                Main.Log.Warn($"{FileName} was unreadable at startup, so it is not overwritten (profile changes this " +
                              "session are not saved). Fix or delete the file and restart.");
                return;
            }
            var profiles = new JArray();
            foreach (var p in All) if (!p.BuiltIn) profiles.Add(p.ToJson());
            var json = new JObject { [KeyVersion] = FormatVersion, [KeyCurrent] = _current.Id, [KeyProfiles] = profiles };
            JsonFile.WriteAtomic(FilePath, json, Main.Log);
        }
    }
}
