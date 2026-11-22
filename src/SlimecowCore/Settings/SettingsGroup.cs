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

        internal SettingsGroup(string modId, string directory, ModLog log)
        {
            ModId = modId;
            FilePath = Path.Combine(Path.Combine(directory, modId), FileName);
            _log = log;
        }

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

        private TSetting Add<TSetting>(TSetting setting) where TSetting : Setting
        {
            if (_byKey.ContainsKey(setting.Key))
            {
                _log?.Error($"Duplicate setting key '{setting.Key}' in {ModId}; the second one is not stored.");
                return setting;
            }
            setting.Log = _log;
            setting.ModId = ModId;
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
            if (!File.Exists(FilePath))
            {
                foreach (var s in _settings) s.LoadInitial();
                _log?.Info($"No {FileName} yet; created from current values.");
                Save();
                return;
            }

            _readOnly = false;
            if (!TryReadFile(out _raw))
            {
                foreach (var s in _settings) s.ResetSilently();
                _readOnly = true; // [CHANGED] never overwrite a file the player can still fix
                return;
            }

            foreach (var s in _settings)
            {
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
            if (_readOnly)
            {
                _log?.Warn($"{FileName} was unreadable at startup, so it is not overwritten (changes this session are " +
                           $"not saved). Fix the file (or delete it to reset) and restart.");
                return;
            }

            try
            {
                foreach (var s in _settings) _raw[s.Key] = s.ToJson();
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                string temp = FilePath + ".tmp";
                File.WriteAllText(temp, _raw.ToString(Formatting.Indented));
                if (File.Exists(FilePath)) File.Delete(FilePath);
                File.Move(temp, FilePath);
                _log?.Debug($"Saved settings to {FilePath}.");
            }
            catch (Exception e)
            {
                _log?.Error($"Could not save {FilePath}: {e.Message}");
            }
        }

        private bool TryReadFile(out JObject json)
        {
            try
            {
                json = JObject.Parse(File.ReadAllText(FilePath));
                return true;
            }
            catch (Exception e)
            {
                json = new JObject();
                try { File.Copy(FilePath, FilePath + ".bak", true); } catch { /* best effort */ }
                _log?.Error($"{FileName} is unreadable ({e.Message}); backed up to {FileName}.bak, using defaults " +
                            "for this session. The file is left untouched so it can be fixed.");
                return false;
            }
        }
    }
}
