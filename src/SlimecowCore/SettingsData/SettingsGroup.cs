using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Slimecow.Core.Foundation;
using Slimecow.Core.UI;

namespace Slimecow.Core.SettingsData
{
    // One module's settings and where they're stored: SRML/Config/<mod id>/settings.json, or the game's own options
    // for game-backed groups.
    // [CHANGED] Restructure (2026-11-25): moved to SettingsData, namespace SlimecowCore. Dead legacy import removed
    // from the factories (a missing file now just uses the defaults). Listens to each setting's AppliedToGame instead
    // of settings holding the group. Docs added; no old-window wording.
    // [SOURCE] Newtonsoft.Json (ships with SRML) as JObject, so unknown keys survive a save.
    // [PERFORMANCE] File read once at Load and written only on Save (menu close / quit). Nothing per frame.

    /// <summary>
    /// Creates a module's settings and loads / saves them. Declare all settings first, then call <see cref="Load"/>.
    /// Backward compatible: missing keys use defaults, unknown keys are kept, invalid values reset with a warning.
    /// </summary>
    public sealed class SettingsGroup
    {
        private const string FileName = "settings.json";

        private readonly List<Setting> _settings = new List<Setting>();
        private readonly Dictionary<string, Setting> _byKey = new Dictionary<string, Setting>();
        private readonly ModLog _log;
        private JObject _raw = new JObject(); // last loaded file, keeps keys we don't know
        private bool _readOnly;                // file was unreadable: don't overwrite it this session
        private bool _writeFailed;             // [CHANGED] the last write failed: retry on the next save

        /// <summary>The owning module's id (also the settings folder name).</summary>
        public string ModId { get; }
        /// <summary>Full path of the settings file (unused for game-backed groups).</summary>
        public string FilePath { get; }
        /// <summary>All settings, in declaration order.</summary>
        public IReadOnlyList<Setting> All => _settings;

        /// <summary>Main-tab name in the settings menu; null = derived from the mod id.</summary>
        public string DisplayName { get; set; }

        /// <summary>
        /// [CHANGED] 2026-12-01 (Mistress): an input legend the Settings window shows in its footer while this tab is
        /// selected (e.g. Controls: left click Rebind, right click Clear, Esc Cancel). Empty = none. Fill at startup.
        /// </summary>
        public List<UILegend.Item> Legend { get; } = new List<UILegend.Item>();

        /// <summary>
        /// True for groups mirroring the game's own options (all settings bound to the game): never read from or
        /// written to JSON, listed before the mod tabs.
        /// </summary>
        public bool IsGameBacked { get; }

        /// <summary>A game option changed since the last <see cref="ClearGameChanged"/> (the game must save).</summary>
        public bool GameChanged { get; private set; }

        /// <summary>Created by <c>SettingsRegistry.For</c>.</summary>
        internal SettingsGroup(string modId, string directory, ModLog log, bool gameBacked = false)
        {
            ModId = modId;
            FilePath = Path.Combine(Path.Combine(directory, modId), FileName);
            _log = log;
            IsGameBacked = gameBacked;
            TextPrefix = (gameBacked ? CoreModule : ShortId(modId)) + SettingsArea + ShortId(modId) + ".";
        }

        // ---- Texts ([CHANGED] 2026-12-01, Localization slice 2; docs/plan.md → "Localization") -------------------------
        // Every text the Settings window shows for this tab has a key "<module>.ui.settings.<tab>.…" (module = the
        // owning module; the game's own pages are Core's) with the English given in code as its fallback. Built on
        // first use and cached, so a page build does one dictionary lookup per text.

        private const string ModIdPrefix = "slimecow_";
        private const string CoreModule = "core";
        private const string SettingsArea = ".ui.settings.";
        internal const string SettingPart = "setting.";
        private const string TabPart = "tab", TabSettingsPart = "tab_settings";
        private const string CategoryPart = "category.", SectionPart = "section.";
        private const string GeneralCategory = "General"; // subtab name for settings without a category
        private const string SettingsSuffix = " Settings";

        private LanguageEntry _tab, _tabSettings;
        private readonly Dictionary<string, LanguageEntry> _categories = new Dictionary<string, LanguageEntry>();
        private readonly Dictionary<string, LanguageEntry> _sections = new Dictionary<string, LanguageEntry>();

        /// <summary>"&lt;module&gt;.ui.settings.&lt;tab&gt;.": the start of every text key of this tab.</summary>
        internal string TextPrefix { get; }

        /// <summary>The main tab's name in the current language (English: <see cref="DisplayName"/>, else from the mod id).</summary>
        public string TabLabel => (_tab ?? (_tab = LanguageLibrary.Ensure(TextPrefix + TabPart, TabEnglish))).Value;

        /// <summary>
        /// The tab as "… Settings" (e.g. for "Reset {0}"), in the current language. English: "Main Settings" stays,
        /// "Core" → "Core Settings", "Controls" → "Control Settings".
        /// </summary>
        public string TabSettingsLabel =>
            (_tabSettings ?? (_tabSettings = LanguageLibrary.Ensure(TextPrefix + TabSettingsPart, SettingsName(TabEnglish)))).Value;

        /// <summary>A subtab's name in the current language (<paramref name="category"/> is its English; empty = General).</summary>
        public string CategoryLabel(string category) => Label(_categories, CategoryPart, string.IsNullOrEmpty(category) ? GeneralCategory : category);

        /// <summary>A section header in the current language (<paramref name="section"/> is its English). Empty stays empty.</summary>
        public string SectionLabel(string section) => string.IsNullOrEmpty(section) ? "" : Label(_sections, SectionPart, section);

        private string Label(Dictionary<string, LanguageEntry> cache, string part, string english)
        {
            LanguageEntry entry;
            if (!cache.TryGetValue(english, out entry))
                cache[english] = entry = LanguageLibrary.Ensure(TextPrefix + part + LanguageLibrary.KeyPart(english), english);
            return entry.Value;
        }

        private string TabEnglish => DisplayName ?? Capitalised(ShortId(ModId));

        // "slimecow_core" → "core".
        private static string ShortId(string modId) =>
            modId.StartsWith(ModIdPrefix, StringComparison.Ordinal) ? modId.Substring(ModIdPrefix.Length) : modId;

        private static string Capitalised(string name) =>
            name.Length == 0 ? name : char.ToUpperInvariant(name[0]) + name.Substring(1);

        // [CHANGED] Moved from UISettingsMenu (2026-12-01): "Core" → "Core Settings", "Controls" → "Control Settings".
        private static string SettingsName(string tabName)
        {
            if (tabName.EndsWith(SettingsSuffix, StringComparison.Ordinal)) return tabName;
            string single = tabName.Length > 3 && tabName.EndsWith("s", StringComparison.Ordinal) && !tabName.EndsWith("ss", StringComparison.Ordinal)
                ? tabName.Substring(0, tabName.Length - 1) : tabName;
            return single + SettingsSuffix;
        }

        // ---- Game-backed settings -----------------------------------------------------------------------------------

        /// <summary>Re-reads every bound setting from the game (e.g. when the settings menu opens).</summary>
        /// <param name="notify">Fire change events for values that differ (so displays update).</param>
        public void PullFromGame(bool notify)
        {
            foreach (var s in _settings) s.PullFromGame(notify);
        }

        // A setting wrote to the game: the game must save, and other options may have moved with it (e.g. the master
        // quality level sets every quality option).
        private void OnAppliedToGame(Setting _)
        {
            GameChanged = true;
            PullFromGame(true);
        }

        internal void ClearGameChanged() => GameChanged = false;

        /// <summary>The game's options were changed outside a bound setting (e.g. Apply resolution): save them.</summary>
        internal void MarkGameChanged() => GameChanged = true;

        // ---- Factories: create a setting and add it to this group (labels, descriptions, subtabs are optional) -----

        /// <summary>An on / off setting.</summary>
        public BoolSetting Bool(string key, bool def, string label = null, string description = null, string category = null)
            => Add(new BoolSetting(key, def, label, description, category));

        /// <summary>A whole-number setting clamped to [min, max].</summary>
        public IntSetting Int(string key, int def, int min = int.MinValue, int max = int.MaxValue, string label = null,
                              string description = null, string category = null)
            => Add(new IntSetting(key, def, min, max, label, description, category));

        /// <summary>A decimal-number setting clamped to [min, max]; <paramref name="step"/> is a UI hint (0 = free).</summary>
        public FloatSetting Float(string key, float def, float min = float.MinValue, float max = float.MaxValue,
                                  float step = 0f, string label = null, string description = null, string category = null)
            => Add(new FloatSetting(key, def, min, max, step, label, description, category));

        /// <summary>A text setting (add choices with <see cref="StringSetting.WithChoices"/>).</summary>
        public StringSetting String(string key, string def, string label = null, string description = null,
                                    string category = null)
            => Add(new StringSetting(key, def, label, description, category));

        /// <summary>Pick one value of <typeparamref name="TEnum"/>, stored by name.</summary>
        public EnumSetting<TEnum> Enum<TEnum>(string key, TEnum def, string label = null, string description = null,
                                              string category = null) where TEnum : struct, Enum
            => Add(new EnumSetting<TEnum>(key, def, label, description, category));

        /// <summary>A colour setting, stored as hex.</summary>
        public ColorSetting Color(string key, Color def, string label = null, string description = null, string category = null)
            => Add(new ColorSetting(key, def, label, description, category));

        /// <summary>A clickable action shown with the settings; <paramref name="onClick"/> runs when clicked. Stores nothing.</summary>
        public ActionSetting Action(string key, Action onClick, string label = null, string description = null,
                                    string category = null)
            => Add(new ActionSetting(key, onClick, label, description, category));

        /// <summary>A rebindable action (resolved on first use; see <see cref="KeyBindSetting.Named"/> for SRML ids).</summary>
        public KeyBindSetting KeyBind(string key, Func<InControl.PlayerAction> action, string label = null,
                                      string description = null, string category = null)
            => Add(new KeyBindSetting(key, action, label, description, category));

        /// <summary>
        /// Adds a setting later (e.g. entries for other mods' keys found when the menu opens), placed before
        /// <paramref name="anchor"/> (appended if null or not in this group). Returns the setting.
        /// </summary>
        internal TSetting AddBefore<TSetting>(TSetting setting, Setting anchor) where TSetting : Setting
        {
            Add(setting);
            int at = anchor != null ? _settings.IndexOf(anchor) : -1;
            if (at < 0 || _settings[_settings.Count - 1] != setting) return setting;
            _settings.RemoveAt(_settings.Count - 1);
            _settings.Insert(at, setting);
            return setting;
        }

        private TSetting Add<TSetting>(TSetting setting) where TSetting : Setting
        {
            if (_byKey.ContainsKey(setting.Key))
            {
                _log?.Error($"Duplicate setting key '{setting.Key}' in {ModId}; the second one is not stored.");
                return setting;
            }
            setting.Log = _log;
            setting.ModId = ModId;
            // [CHANGED] 2026-12-01: its text keys; a "." in the setting key (SRML action names) becomes "_" so the text
            // key keeps its parts.
            setting.TextPrefix = TextPrefix + SettingPart + setting.Key.Replace('.', '_') + ".";
            // No unsubscribe needed: a setting and its group live and die together (both for the whole session).
            setting.AppliedToGame += OnAppliedToGame;
            _settings.Add(setting);
            _byKey[setting.Key] = setting;
            return setting;
        }

        // ---- Load / save ----------------------------------------------------------------------------------------

        /// <summary>
        /// Loads the file (no change events fire). If it doesn't exist yet, defaults are used and the file is created.
        /// A corrupt file is backed up to settings.json.bak, defaults are used for the session, and the file is not
        /// overwritten (so the player can fix it). Does nothing for game-backed groups.
        /// </summary>
        public void Load()
        {
            if (IsGameBacked) return; // the game owns these values
            _readOnly = false;
            var result = JsonFile.TryRead(FilePath, _log, out _raw);
            if (result == JsonReadResult.Missing)
            {
                foreach (var s in _settings) s.ResetSilently();
                _log?.Info($"No {FileName} yet; created from the defaults.");
                Save();
                return;
            }
            if (result == JsonReadResult.Unreadable)
            {
                foreach (var s in _settings) s.ResetSilently();
                _readOnly = true; // never overwrite a file the player can still fix
                _log?.Warn($"Using defaults for {ModId} this session.");
                return;
            }

            // No "loaded" debug line here: each module's debug toggle lives in this file, so it isn't on yet. The
            // module's Main logs it after applying the toggle.
            foreach (var s in _settings) LoadOne(s);
        }

        private void LoadOne(Setting s)
        {
            if (!s.Stored) return; // e.g. actions have nothing to load
            if (!_raw.TryGetValue(s.Key, out JToken token)) { s.ResetSilently(); return; }
            if (s.TryLoad(token, out string error))
            {
                if (error != null) _log?.Warn($"Setting '{s.Key}': {error}.");
                return;
            }
            s.ResetSilently();
            _log?.Warn($"Setting '{s.Key}': {error}; using the default.");
        }

        /// <summary>
        /// Writes all settings to the file (atomic replace) when a value differs from the file's, or the file is missing.
        /// Unknown keys from the loaded file are kept. Does nothing for game-backed groups (the game saves those) or when
        /// the file was unreadable at startup (logged).
        /// </summary>
        // [CHANGED] 2026-11-27 (Mistress): only writes when something changed (closing Settings and quitting both saved
        // the same values).
        // [PERFORMANCE] One JSON compare per setting per save (menu close / quit); a write only on a real change.
        /// <summary>
        /// [CHANGED] 2026-12-02: a retired key's stored value as text (to carry an old choice over to new settings), then
        /// forgets it (gone from the file on the next save). Null when the file has none. Call after <see cref="Load"/>.
        /// </summary>
        public string TakeRetired(string key)
        {
            if (!_raw.TryGetValue(key, out JToken token)) return null;
            _raw.Remove(key);
            return token.Type == JTokenType.String ? (string)token : token.ToString();
        }

        public void Save()
        {
            if (IsGameBacked) return;
            if (_readOnly)
            {
                _log?.Warn($"{FileName} was unreadable at startup, so it is not overwritten (changes this session are " +
                           "not saved). Fix the file (or delete it to reset) and restart.");
                return;
            }

            bool changed = _writeFailed || !File.Exists(FilePath);
            foreach (var s in _settings)
            {
                if (!s.Stored) continue;
                var value = s.ToJson();
                if (_raw.TryGetValue(s.Key, out JToken old) && JToken.DeepEquals(old, value)) continue;
                _raw[s.Key] = value;
                changed = true;
            }
            if (!changed) return;
            _writeFailed = !JsonFile.WriteAtomic(FilePath, _raw, _log);
            if (!_writeFailed) _log?.Debug($"Saved settings to {FilePath}.");
        }
    }
}
