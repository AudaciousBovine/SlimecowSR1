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

        private readonly string _label;

        /// <summary>
        /// [CHANGED] Display label: the game's translation of <see cref="LabelKey"/> when set (current language),
        /// otherwise the label given at declaration.
        /// </summary>
        public string Label => LabelKey != null ? GameText.Label(LabelKey, _label) : _label;

        /// <summary>[CHANGED] Optional key in the game's "ui" bundle for the label (e.g. "l.fov"). Null = none.</summary>
        public string LabelKey { get; internal set; }

        /// <summary>[CHANGED] The group this setting belongs to (set when added).</summary>
        internal SettingsGroup Group;

        /// <summary>[CHANGED] True if the value lives in the game (see <c>Setting&lt;T&gt;.Bind</c>), not in our JSON.</summary>
        public abstract bool IsBound { get; }

        /// <summary>[CHANGED] False for entries without a value to save (e.g. button rows).</summary>
        internal virtual bool Stored => true;

        /// <summary>
        /// [CHANGED] Re-reads a bound value from the game. With <paramref name="notify"/>, change events fire if it
        /// differs (so UI rows update). Never writes to the game. Returns true if the value changed.
        /// </summary>
        internal abstract bool PullFromGame(bool notify);
        public string Description { get; }
        /// <summary>The settings UI subtab this setting appears on.</summary>
        public string Category { get; }

        /// <summary>[CHANGED] Optional header within the subtab (set with <see cref="SettingExtensions.InSection"/>).</summary>
        public string Section { get; internal set; } = "";

        /// <summary>[CHANGED] Extra places this setting also shows (see <see cref="SettingExtensions.ShowIn"/>).</summary>
        public IReadOnlyList<SettingPlacement> AlsoShownIn => _alsoShownIn;
        private readonly List<SettingPlacement> _alsoShownIn = new List<SettingPlacement>();
        internal void AddPlacement(SettingPlacement placement) => _alsoShownIn.Add(placement);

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
            _label = string.IsNullOrEmpty(label) ? key : label;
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
        private Func<T> _get;   // [CHANGED] game-backed: read from the game
        private Action<T> _set; // [CHANGED] game-backed: write to the game

        public override bool IsBound => _get != null;

        /// <summary>[CHANGED] See <see cref="SettingExtensions.Bind"/>.</summary>
        internal void SetBinding(Func<T> get, Action<T> set)
        {
            _get = get;
            _set = set;
        }

        internal override bool PullFromGame(bool notify)
        {
            if (_get == null) return false;
            T fresh;
            try { fresh = Sanitize(_get()); }
            catch (Exception e) { Log?.Warn($"Setting '{Key}': reading the game's value failed: {e.Message}"); return false; }
            if (EqualityComparer<T>.Default.Equals(fresh, _value)) return false;
            _value = fresh;
            if (notify) RaiseChanged(fresh);
            return true;
        }

        private void RaiseChanged(T value)
        {
            try { Changed?.Invoke(value); }
            catch (Exception e) { Log?.Error($"Setting '{Key}': change handler failed: {e}"); }
            RaiseAnyChanged();
        }

        public T Default { get; private set; }

        /// <summary>
        /// [CHANGED] Sets both the default and the value (e.g. a pending choice whose "default" is what's applied now,
        /// so the reset arrow shows unapplied changes and reverts them). Always refreshes the UI.
        /// </summary>
        internal void SetDefaultAndValue(T value)
        {
            Default = Sanitize(value);
            _value = Default;
            RaiseChanged(_value);
        }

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
                if (_set != null) PushToGame(clean); // [CHANGED] game-backed
                RaiseChanged(clean);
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

        // Applies to the game, then lets the group re-read its other bound settings (one game change can move others,
        // e.g. the master quality level sets every quality setting).
        private void PushToGame(T value)
        {
            try { _set(value); }
            catch (Exception e) { Log?.Error($"Setting '{Key}': applying to the game failed: {e}"); }
            Group?.OnGameSettingChanged(this);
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
    /// <summary>[CHANGED] An extra place a setting is shown: main tab (group id), subtab (category), header (section).</summary>
    public struct SettingPlacement
    {
        public readonly string TabId;
        public readonly string Category;
        public readonly string Section;

        public SettingPlacement(string tabId, string category, string section)
        {
            TabId = tabId;
            Category = category;
            Section = section;
        }
    }

    /// <summary>[CHANGED] Fluent helpers for declaring settings.</summary>
    public static class SettingExtensions
    {
        /// <summary>Puts the setting under a header (section) within its subtab. Returns the same setting.</summary>
        public static T InSection<T>(this T setting, string section) where T : Setting
        {
            setting.Section = section ?? "";
            return setting;
        }

        /// <summary>
        /// [CHANGED] Binds the value to the game: <paramref name="get"/> reads it (when the settings window opens and
        /// after another game setting changes), <paramref name="set"/> applies each change. A bound setting is never
        /// saved to our JSON (the game saves it). Call at declaration. Returns the same setting.
        /// </summary>
        public static TSetting Bind<TSetting, T>(this TSetting setting, Func<T> get, Action<T> set)
            where TSetting : Setting<T>
        {
            setting.SetBinding(get, set);
            return setting;
        }

        /// <summary>
        /// [CHANGED] Also shows the setting in another main tab / subtab (e.g. Survival's "Hold to crouch" under
        /// Controls → General), besides its own module's tab (Mistress: both places, so it feels vanilla and you can
        /// still see which module it belongs to). The owning module still stores it; both rows stay in sync.
        /// Tab ids: <see cref="CoreSettings.MainTab"/> etc. Returns the same setting.
        /// </summary>
        public static T ShowIn<T>(this T setting, string tabId, string category, string section = "") where T : Setting
        {
            setting.AddPlacement(new SettingPlacement(tabId, category ?? "", section ?? ""));
            return setting;
        }

        /// <summary>[CHANGED] Uses the game's translation of <paramref name="key"/> as the label. Returns the same setting.</summary>
        public static T WithLabelKey<T>(this T setting, string key) where T : Setting
        {
            setting.LabelKey = key;
            return setting;
        }
    }
}
