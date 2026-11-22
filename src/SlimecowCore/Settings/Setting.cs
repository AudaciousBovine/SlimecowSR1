using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace SlimecowCore.Settings
{
    // [CHANGED] Typed settings with metadata (label, description, category, range) and change events.
    // [SOURCE] General mod-settings pattern, e.g. BepInEx ConfigEntry<T>: typed entries + metadata + change events.
    // [PERFORMANCE] Value is a plain field read, safe in hot paths. Change events fire only on real changes.

    /// <summary>Untyped view of a setting, used by the settings group (load/save) and later the settings UI.</summary>
    public abstract class Setting
    {
        /// <summary>JSON key, unique within the module. Never rename once shipped (breaks saved files).</summary>
        public string Key { get; }
        public string Label { get; }
        public string Description { get; }
        /// <summary>The settings UI subtab this setting appears on.</summary>
        public string Category { get; }

        /// <summary>[CHANGED] Optional header within the subtab (set with <see cref="SettingExtensions.InSection"/>).</summary>
        public string Section { get; internal set; } = "";

        /// <summary>
        /// UI hint: minimum seconds between live applies while dragging (0 = every change). For costly reactions.
        /// </summary>
        public float ThrottleSeconds { get; set; }

        /// <summary>Fires after any change of the value, whatever its type.</summary>
        public event Action AnyChanged;

        internal ModLog Log;

        /// <summary>[CHANGED] Id of the module whose group holds this setting (set when added to a group).</summary>
        public string ModId { get; internal set; } = "";

        protected Setting(string key, string label, string description, string category)
        {
            Key = key;
            Label = string.IsNullOrEmpty(label) ? key : label;
            Description = description ?? "";
            Category = category ?? "";
        }

        /// <summary>Resets to the default value (fires change events if it differs).</summary>
        public abstract void Reset();

        /// <summary>[CHANGED] True while the value equals its default (e.g. to hide reset buttons).</summary>
        public abstract bool IsDefault { get; }

        internal abstract JToken ToJson();

        /// <summary>Loads a stored value without firing events. Returns false (and an error) if it was unusable.</summary>
        internal abstract bool TryLoad(JToken token, out string error);

        /// <summary>Applies the legacy import value (if any) or the default, without firing events.</summary>
        internal abstract void LoadInitial();

        /// <summary>Sets the default value without firing events (used when a stored value is unusable).</summary>
        internal abstract void ResetSilently();

        protected void RaiseAnyChanged()
        {
            try { AnyChanged?.Invoke(); }
            catch (Exception e) { Log?.Error($"Setting '{Key}': change handler failed: {e}"); }
        }
    }

    /// <summary>A setting holding a value of type <typeparamref name="T"/>.</summary>
    public abstract class Setting<T> : Setting
    {
        private T _value;
        private readonly Func<T> _legacy;

        public T Default { get; }

        /// <summary>Fires with the new value after it changed. Exceptions in handlers are caught and logged.</summary>
        public event Action<T> Changed;

        /// <summary>Current value. Setting it sanitizes (e.g. clamps) the value and fires change events if it differs.</summary>
        public T Value
        {
            get => _value;
            set
            {
                T clean = Sanitize(value);
                if (EqualityComparer<T>.Default.Equals(clean, _value)) return;
                _value = clean;
                try { Changed?.Invoke(clean); }
                catch (Exception e) { Log?.Error($"Setting '{Key}': change handler failed: {e}"); }
                RaiseAnyChanged();
            }
        }

        /// <param name="legacy">Optional one-time import source (e.g. an old SRML Config field), used only when the
        /// settings file does not exist yet. Null = start from the default.</param>
        protected Setting(string key, T defaultValue, string label, string description, string category, Func<T> legacy)
            : base(key, label, description, category)
        {
            // No Sanitize here: derived ranges (Min/Max) aren't set yet during the base constructor.
            // Derived types clamp their default before passing it in.
            Default = defaultValue;
            _value = Default;
            _legacy = legacy;
        }

        public override void Reset() => Value = Default;

        public override bool IsDefault => EqualityComparer<T>.Default.Equals(_value, Default);

        /// <summary>Makes a value valid (clamp, fix nulls). Default: unchanged.</summary>
        protected virtual T Sanitize(T value) => value;

        /// <summary>Converts the value for JSON. Default: Newtonsoft's own conversion.</summary>
        protected virtual JToken Serialize(T value) => JToken.FromObject(value);

        /// <summary>Reads a value from JSON. Throw or return false if unusable.</summary>
        protected virtual bool Deserialize(JToken token, out T value)
        {
            value = token.ToObject<T>();
            return true;
        }

        internal override JToken ToJson() => Serialize(_value);

        internal override bool TryLoad(JToken token, out string error)
        {
            error = null;
            try
            {
                if (!Deserialize(token, out T parsed)) { error = $"'{token}' is not valid"; return false; }
                T clean = Sanitize(parsed);
                if (!EqualityComparer<T>.Default.Equals(clean, parsed)) error = $"'{token}' was out of range, using {clean}";
                _value = clean;
                return true;
            }
            catch (Exception)
            {
                error = $"'{token}' is not valid";
                return false;
            }
        }

        internal override void LoadInitial()
        {
            _value = Default;
            if (_legacy == null) return;
            try { _value = Sanitize(_legacy()); }
            catch (Exception e) { Log?.Warn($"Setting '{Key}': legacy import failed, using default: {e.Message}"); }
        }

        internal override void ResetSilently() => _value = Default;
    }
}

namespace SlimecowCore.Settings
{
    /// <summary>[CHANGED] Fluent helpers for declaring settings.</summary>
    public static class SettingExtensions
    {
        /// <summary>Puts the setting under a header (section) within its subtab. Returns the same setting.</summary>
        public static T InSection<T>(this T setting, string section) where T : Setting
        {
            setting.Section = section ?? "";
            return setting;
        }
    }
}
