using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using Slimecow.Core.Foundation;

namespace Slimecow.Core.SettingsData
{
    // The base every setting builds on: typed settings with metadata (label, description, where they show) and
    // change events. Two halves: Setting (untyped, for groups and the settings UI) and Setting<T> (the value).
    // [CHANGED] Restructure (2026-11-25): moved to SettingsData/SettingTypes, namespace SlimecowCore. Removed the dead
    // SRML-ini import, ThrottleSeconds and IsBound. A setting no longer holds its group: it raises AppliedToGame and
    // the group listens, so setting types don't depend on storage. SettingPlacement / SettingExtensions moved out.
    // [SOURCE] General mod-settings pattern, e.g. BepInEx ConfigEntry<T>: typed entries + metadata + change events.
    // [PERFORMANCE] Value is a plain field read, safe in hot paths. Change events fire only on real changes.

    /// <summary>Untyped view of a setting, used by the settings group (load / save) and the settings UI.</summary>
    public abstract class Setting
    {
        /// <summary>JSON key, unique within the module. Never rename once shipped (breaks saved files).</summary>
        public string Key { get; }

        private readonly string _label;
        private readonly string _description;
        private LanguageEntry _labelEntry, _descriptionEntry; // [CHANGED] 2026-12-01: built on first use

        /// <summary>
        /// Display label: the game's translation of <see cref="LabelKey"/> when set (current language), otherwise our
        /// own text ("&lt;tab prefix&gt;setting.&lt;key&gt;.label", English = the label given at declaration).
        /// </summary>
        // [CHANGED] 2026-12-01 (Localization slice 2): our labels go through LanguageLibrary.
        public string Label
        {
            get
            {
                if (LabelKey != null) return VanillaText.Label(LabelKey, _label); // the game's own text (its language)
                var entry = Entry(ref _labelEntry, LabelSuffix, _label);
                return entry != null ? entry.Value : _label;
            }
        }

        /// <summary>Optional key in the game's UI bundle for the label (e.g. "l.fov"). Null = none.</summary>
        public string LabelKey { get; internal set; }

        /// <summary>
        /// Tooltip text for the settings UI, in the current language ("&lt;tab prefix&gt;setting.&lt;key&gt;.desc").
        /// Never null (empty when none was given).
        /// </summary>
        public string Description
        {
            get
            {
                if (_description.Length == 0) return _description;
                var entry = Entry(ref _descriptionEntry, DescriptionSuffix, _description);
                return entry != null ? entry.Value : _description;
            }
        }

        private const string LabelSuffix = "label", DescriptionSuffix = "desc";

        /// <summary>
        /// [CHANGED] 2026-12-01: "&lt;module&gt;.ui.settings.&lt;tab&gt;.setting.&lt;key&gt;." (set when added to a
        /// group); the start of this setting's text keys. Null before that.
        /// </summary>
        internal string TextPrefix { get; set; }

        /// <summary>[CHANGED] 2026-12-01: this setting's text "&lt;TextPrefix&gt;&lt;suffix&gt;", declared on first use. Null outside a group.</summary>
        internal LanguageEntry Entry(ref LanguageEntry cache, string suffix, string english)
        {
            if (cache != null || TextPrefix == null) return cache;
            return cache = LanguageLibrary.Ensure(TextPrefix + suffix, english);
        }

        /// <summary>The settings UI subtab this setting appears on. Never null.</summary>
        public string Category { get; }

        /// <summary>Optional header within the subtab (set with <see cref="SettingExtensions.InSection"/>).</summary>
        public string Section { get; internal set; } = "";

        /// <summary>Extra places this setting also shows (see <see cref="SettingExtensions.ShowIn"/>).</summary>
        public IReadOnlyList<SettingPlacement> AlsoShownIn => _alsoShownIn;
        private readonly List<SettingPlacement> _alsoShownIn = new List<SettingPlacement>();
        internal void AddPlacement(SettingPlacement placement) => _alsoShownIn.Add(placement);

        /// <summary>Id of the module whose group holds this setting (set when added to a group).</summary>
        public string ModId { get; internal set; } = "";

        /// <summary>Fires after any change of the value, whatever its type.</summary>
        public event Action AnyChanged;

        /// <summary>
        /// Fires after a game-bound setting wrote its value to the game. The owning group listens and re-reads its
        /// other bound settings (one game change can move others, e.g. the quality level sets every quality option).
        /// </summary>
        internal event Action<Setting> AppliedToGame;

        internal ModLog Log;

        /// <summary>False for entries without a value to save (e.g. button rows).</summary>
        internal virtual bool Stored => true;

        /// <param name="key">JSON key (see <see cref="Key"/>).</param>
        /// <param name="label">Display label. Null or empty = the key.</param>
        /// <param name="description">Tooltip text. Null = none.</param>
        /// <param name="category">Subtab. Null = none.</param>
        protected Setting(string key, string label, string description, string category)
        {
            Key = key;
            _label = string.IsNullOrEmpty(label) ? key : label;
            _description = description ?? "";
            Category = category ?? "";
        }

        /// <summary>Resets to the default value (fires change events if it differs).</summary>
        public abstract void Reset();

        /// <summary>True while the value equals its default (e.g. to hide reset buttons).</summary>
        public abstract bool IsDefault { get; }

        /// <summary>
        /// Re-reads a bound value from the game. With <paramref name="notify"/>, change events fire if it differs (so UI
        /// rows update). Never writes to the game. Returns true if the value changed.
        /// </summary>
        internal abstract bool PullFromGame(bool notify);

        internal abstract JToken ToJson();

        /// <summary>Loads a stored value without firing events. Returns false (and an error) if it was unusable.</summary>
        internal abstract bool TryLoad(JToken token, out string error);

        /// <summary>Sets the default value without firing events (no stored value, or it was unusable).</summary>
        internal abstract void ResetSilently();

        /// <summary>
        /// [CHANGED] 2026-11-29 (Mistress): not shown in the Settings window (e.g. a key that's unused or broken with
        /// mods), but still reset with its tab. Set with <see cref="SettingExtensions.HideFromMenu"/>.
        /// </summary>
        public bool Hidden { get; internal set; }

        /// <summary>
        /// [CHANGED] 2026-11-30 (Mistress: About only on the main menu): when set, the setting is only shown while this
        /// returns true (checked when the Settings window builds a page). Set with <see cref="SettingExtensions.ShowWhen"/>.
        /// </summary>
        internal Func<bool> ShowCondition { get; set; }

        /// <summary>
        /// [CHANGED] 2026-11-30: true if the Settings window shows it now: not <see cref="Hidden"/> and its
        /// <see cref="ShowCondition"/> (if any) holds. A throwing condition is logged and counts as shown.
        /// </summary>
        public bool ShownInMenu
        {
            get
            {
                if (Hidden) return false;
                if (ShowCondition == null) return true;
                try { return ShowCondition(); }
                catch (Exception e) { Main.Log.Error($"Setting '{Key}': its show condition failed: " + e); return true; }
            }
        }

        /// <summary>
        /// [CHANGED] 2026-12-02 (Mistress: Static Background greyed unless the mode is Static): when set, the setting's
        /// control is greyed while this returns false; re-checked whenever <see cref="EnableWatch"/> changes. Set with
        /// <see cref="SettingExtensions.EnableWhen"/>.
        /// </summary>
        internal Func<bool> EnableCondition { get; set; }

        /// <summary>The setting whose changes re-check <see cref="EnableCondition"/>.</summary>
        internal Setting EnableWatch { get; set; }

        /// <summary>True unless <see cref="EnableCondition"/> says no. A throwing condition is logged and counts as enabled.</summary>
        public bool EnabledInMenu
        {
            get
            {
                if (EnableCondition == null) return true;
                try { return EnableCondition(); }
                catch (Exception e) { Main.Log.Error($"Setting '{Key}': its enable condition failed: " + e); return true; }
            }
        }

        /// <summary>[CHANGED] 2026-11-29: true if a Slimecow default is set (it overrides the game's while it's on).</summary>
        public virtual bool HasSlimecowDefault => false;

        /// <summary>The default changed (Slimecow defaults switched): displays redraw their reset arrow.</summary>
        internal void NotifyDefaultChanged() => RaiseAnyChanged();

        protected void RaiseAnyChanged()
        {
            try { AnyChanged?.Invoke(); }
            catch (Exception e) { Log?.Error($"Setting '{Key}': change handler failed: {e}"); }
        }

        protected void RaiseAppliedToGame()
        {
            try { AppliedToGame?.Invoke(this); }
            catch (Exception e) { Log?.Error($"Setting '{Key}': re-reading the game's settings failed: {e}"); }
        }
    }

    /// <summary>A setting holding a value of type <typeparamref name="T"/>.</summary>
    public abstract class Setting<T> : Setting
    {
        private T _value;
        private Func<T> _get;   // game-bound: read from the game
        private Action<T> _set; // game-bound: write to the game

        /// <summary>See <see cref="SettingExtensions.Bind"/>.</summary>
        internal void SetBinding(Func<T> get, Action<T> set)
        {
            _get = get;
            _set = set;
        }

        /// <summary>
        /// The value it resets to: the Slimecow default while <see cref="SettingsRegistry.UseSlimecowDefaults"/> is on
        /// and one is set, else the value at declaration (or set by <see cref="SetDefaultAndValue"/>).
        /// </summary>
        public T Default => _hasSlimecowDefault && SettingsRegistry.UseSlimecowDefaults ? _slimecowDefault : _default;

        private T _default;
        private T _slimecowDefault;      // [CHANGED] 2026-11-29: Slimecow's override of the game's default
        private bool _hasSlimecowDefault;

        public override bool HasSlimecowDefault => _hasSlimecowDefault;

        /// <summary>See <see cref="SettingExtensions.WithSlimecowDefault"/>.</summary>
        internal void SetSlimecowDefault(T value)
        {
            _slimecowDefault = Sanitize(value);
            _hasSlimecowDefault = true;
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
                if (_set != null) PushToGame(clean);
                RaiseChanged(clean);
            }
        }

        /// <param name="key">JSON key.</param>
        /// <param name="defaultValue">Default; derived types clamp it before passing it in.</param>
        /// <param name="label">Display label. Null or empty = the key.</param>
        /// <param name="description">Tooltip text. Null = none.</param>
        /// <param name="category">Subtab. Null = none.</param>
        protected Setting(string key, T defaultValue, string label, string description, string category)
            : base(key, label, description, category)
        {
            // No Sanitize here: derived ranges (Min / Max) aren't set yet during the base constructor.
            _default = defaultValue;
            _value = defaultValue;
        }

        /// <summary>
        /// Sets both the default and the value (e.g. a pending choice whose "default" is what's applied now, so the
        /// reset arrow shows unapplied changes and reverts them). Always refreshes the UI.
        /// </summary>
        internal void SetDefaultAndValue(T value)
        {
            _default = Sanitize(value);
            _value = _default;
            RaiseChanged(_value);
        }

        public override void Reset() => Value = Default;

        public override bool IsDefault => EqualityComparer<T>.Default.Equals(_value, Default);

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

        internal override void ResetSilently() => _value = Default;

        private void RaiseChanged(T value)
        {
            try { Changed?.Invoke(value); }
            catch (Exception e) { Log?.Error($"Setting '{Key}': change handler failed: {e}"); }
            RaiseAnyChanged();
        }

        // Applies to the game, then lets the owning group re-read its other bound settings.
        private void PushToGame(T value)
        {
            try { _set(value); }
            catch (Exception e) { Log?.Error($"Setting '{Key}': applying to the game failed: {e}"); }
            RaiseAppliedToGame();
        }
    }
}
