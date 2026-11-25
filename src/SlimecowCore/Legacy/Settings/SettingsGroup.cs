using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace SlimecowCore.Settings
{
    // [CHANGED] One module's settings and its JSON file (SRML/Config/<mod id>/settings.json).
    // [SOURCE] Newtonsoft.Json (ships with SRML) as JObject, so unknown keys survive a save.
    // [PERFORMANCE] File read once at Load and written only on Save (UI close / quit). Nothing per frame.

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

        public string ModId { get; }
        public string FilePath { get; }
        public IReadOnlyList<Setting> All => _settings;

        /// <summary>[CHANGED] Main-tab name in the settings window; null = derived from the mod id.</summary>
        public string DisplayName { get; set; }

        /// <summary>
        /// [CHANGED] True for groups mirroring the game's own options (all settings bound to the game): never read
        /// from or written to JSON, listed before the mod tabs.
        /// </summary>
        public bool IsGameBacked { get; }

        /// <summary>[CHANGED] A bound setting changed since the last <see cref="ClearGameChanged"/> (the game must save).</summary>
        public bool GameChanged { get; private set; }

        internal SettingsGroup(string modId, string directory, ModLog log, bool gameBacked = false)
        {
            ModId = modId;
            FilePath = Path.Combine(Path.Combine(directory, modId), FileName);
            _log = log;
            IsGameBacked = gameBacked;
        }

        // ---- Game-backed settings -----------------------------------------------------------------------------------

        /// <summary>[CHANGED] Re-reads every bound setting from the game (e.g. when the settings window opens).</summary>
        public void PullFromGame(bool notify)
        {
            foreach (var s in _settings) s.PullFromGame(notify);
        }

        internal void OnGameSettingChanged(Setting source)
        {
            GameChanged = true;
            PullFromGame(true); // other options may have moved with it (e.g. master quality → every quality level)
        }

        internal void ClearGameChanged() => GameChanged = false;

        /// <summary>[CHANGED] The game's options were changed outside a bound setting (e.g. Apply resolution): save them.</summary>
        internal void MarkGameChanged() => GameChanged = true;

        // ---- Factories ------------------------------------------------------------------------------------------

        public BoolSetting Bool(string key, bool def, string label = null, string description = null, string category = null, Func<bool> legacy = null)
            => Add(new BoolSetting(key, def, label, description, category, legacy));

        public IntSetting Int(string key, int def, int min = int.MinValue, int max = int.MaxValue, string label = null, string description = null, string category = null, Func<int> legacy = null)
            => Add(new IntSetting(key, def, min, max, label, description, category, legacy));

        public FloatSetting Float(string key, float def, float min = float.MinValue, float max = float.MaxValue, float step = 0f, string label = null, string description = null, string category = null, Func<float> legacy = null)
            => Add(new FloatSetting(key, def, min, max, step, label, description, category, legacy));

        public StringSetting String(string key, string def, string label = null, string description = null, string category = null, Func<string> legacy = null)
            => Add(new StringSetting(key, def, label, description, category, legacy));

        public EnumSetting<TEnum> Enum<TEnum>(string key, TEnum def, string label = null, string description = null, string category = null, Func<TEnum> legacy = null) where TEnum : struct, Enum
            => Add(new EnumSetting<TEnum>(key, def, label, description, category, legacy));

        public ColorSetting Color(string key, Color def, string label = null, string description = null, string category = null, Func<Color> legacy = null)
            => Add(new ColorSetting(key, def, label, description, category, legacy));

        /// <summary>[CHANGED] A full-width button row showing <paramref name="label"/>; <paramref name="onClick"/> runs when pressed.</summary>
        public ActionSetting Action(string key, Action onClick, string label = null, string description = null, string category = null)
            => Add(new ActionSetting(key, onClick, label, description, category));

        /// <summary>
        /// [CHANGED] A key binding row for a rebindable action (resolved lazily; see KeyBindSetting.Named for SRML ids).
        /// </summary>
        public KeyBindSetting KeyBind(string key, Func<InControl.PlayerAction> action, string label = null,
                                      string description = null, string category = null)
            => Add(new KeyBindSetting(key, action, label, description, category));

        /// <summary>
        /// [CHANGED] Adds a setting later (e.g. rows for other mods' keys found when the window opens), placed before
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
            setting.Group = this;
            _settings.Add(setting);
            _byKey[setting.Key] = setting;
            return setting;
        }

        // ---- Load / save ----------------------------------------------------------------------------------------

        /// <summary>
        /// Loads the file (no change events fire). If it doesn't exist yet, legacy import values or defaults are used
        /// and the file is created. A corrupt file is backed up to settings.json.bak, defaults are used for the session,
        /// and the file is not overwritten (so the player can fix it).
        /// </summary>
        public void Load()
        {
            if (IsGameBacked) return; // [CHANGED] the game owns these values
            // [CHANGED] File access through the shared JsonFile helper (same rules as before).
            _readOnly = false;
            var result = JsonFile.TryRead(FilePath, _log, out _raw);
            if (result == JsonReadResult.Missing)
            {
                foreach (var s in _settings) s.LoadInitial();
                _log?.Info($"No {FileName} yet; created from current values.");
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

            foreach (var s in _settings)
            {
                if (!s.Stored) continue; // [CHANGED] button rows
                if (!_raw.TryGetValue(s.Key, out JToken token)) { s.LoadInitial(); continue; }
                if (s.TryLoad(token, out string error))
                {
                    if (error != null) _log?.Warn($"Setting '{s.Key}': {error}.");
                    continue;
                }
                s.ResetSilently();
                _log?.Warn($"Setting '{s.Key}': {error}; using the default.");
            }
            _log?.Debug($"Loaded {_settings.Count} settings from {FilePath}.");
        }

        /// <summary>Writes all settings to the file (atomic replace). Unknown keys from the loaded file are kept.</summary>
        public void Save()
        {
            if (IsGameBacked) return; // [CHANGED] the game saves these (CoreSettings.SaveGameProfileIfChanged)
            if (_readOnly)
            {
                _log?.Warn($"{FileName} was unreadable at startup, so it is not overwritten (changes this session are " +
                           $"not saved). Fix the file (or delete it to reset) and restart.");
                return;
            }

            foreach (var s in _settings)
                if (s.Stored) _raw[s.Key] = s.ToJson(); // [CHANGED] button rows have nothing to save
            if (JsonFile.WriteAtomic(FilePath, _raw, _log)) _log?.Debug($"Saved settings to {FilePath}.");
        }
    }
}
