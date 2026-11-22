using System;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace SlimecowCore.Settings
{
    // [CHANGED] Concrete setting types: bool, int, float, string, enum, colour.
    // [SOURCE] Colour stored as HTML hex via Unity ColorUtility (same format as the old fpsColor entries).
    // [PERFORMANCE] Sanitize runs only on set/load, never on reads.

    /// <summary>
    /// [CHANGED] A row that is one full-width button showing the label (e.g. "Vanilla Options window"). Not stored,
    /// never "changed", no undo arrow. <see cref="Invoke"/> runs the action; exceptions are caught and logged.
    /// </summary>
    public sealed class ActionSetting : Setting
    {
        private readonly Action _onClick;

        public ActionSetting(string key, Action onClick, string label, string description, string category)
            : base(key, label, description, category)
        {
            _onClick = onClick;
        }

        public void Invoke()
        {
            try { _onClick?.Invoke(); }
            catch (Exception e) { Log?.Error($"Setting '{Key}': action failed: {e}"); }
        }

        internal override bool Stored => false;
        public override bool IsBound => false;
        public override bool IsDefault => true;
        public override void Reset() { }
        internal override bool PullFromGame(bool notify) => false;
        internal override JToken ToJson() => JValue.CreateNull();
        internal override bool TryLoad(JToken token, out string error) { error = null; return true; }
        internal override void LoadInitial() { }
        internal override void ResetSilently() { }
    }

    public sealed class BoolSetting : Setting<bool>
    {
        public BoolSetting(string key, bool def, string label, string description, string category, Func<bool> legacy)
            : base(key, def, label, description, category, legacy) { }
    }

    /// <summary>Integer setting, clamped to [Min, Max].</summary>
    public sealed class IntSetting : Setting<int>
    {
        public int Min { get; }
        public int Max { get; }

        public IntSetting(string key, int def, int min, int max, string label, string description, string category, Func<int> legacy)
            : base(key, Math.Min(Math.Max(def, min), max), label, description, category, legacy)
        {
            Min = min;
            Max = max;
        }

        protected override int Sanitize(int value) => Max < Min ? value : Math.Min(Math.Max(value, Min), Max);
    }

    /// <summary>Float setting, clamped to [Min, Max]; Step is a UI hint (0 = free). NaN/infinity reset to default.</summary>
    public sealed class FloatSetting : Setting<float>
    {
        public float Min { get; private set; }
        public float Max { get; private set; }
        public float Step { get; }

        /// <summary>[CHANGED] Updates the range (e.g. read from the game's own slider); call before pulling the value.</summary>
        internal void SetRange(float min, float max)
        {
            if (!(max > min)) return;
            Min = min;
            Max = max;
        }

        public FloatSetting(string key, float def, float min, float max, float step, string label, string description, string category, Func<float> legacy)
            : base(key, Mathf.Clamp(def, min, max), label, description, category, legacy)
        {
            Min = min;
            Max = max;
            Step = step;
        }

        protected override float Sanitize(float value)
        {
            if (float.IsNaN(value) || float.IsInfinity(value)) return Default;
            return Max < Min ? value : Mathf.Clamp(value, Min, Max);
        }
    }

    /// <summary>
    /// Text setting. With <see cref="WithChoices"/> it becomes a pick-one-of list (dropdown in the settings UI); the
    /// stored value is still the plain string, so a setting can switch between free text and choices without
    /// breaking saved files (a value not in the list resets to the default, with a warning).
    /// </summary>
    public sealed class StringSetting : Setting<string>, IEnumSetting
    {
        // [CHANGED] Optional choices (Mistress: font as a dropdown). [SOURCE] Same idea as EnumSetting, string-backed.
        public string[] Choices { get; private set; }
        public string[] ChoiceLabels { get; private set; }
        public bool HasChoices => Choices != null && Choices.Length > 0;

        public StringSetting(string key, string def, string label, string description, string category, Func<string> legacy)
            : base(key, def ?? "", label, description, category, legacy) { }

        /// <summary>Limits the value to <paramref name="values"/>. <paramref name="labels"/> (same length, optional)
        /// are shown instead of the raw values. Call at declaration, before the settings load. Returns this.</summary>
        public StringSetting WithChoices(string[] values, string[] labels = null)
        {
            Choices = values;
            ChoiceLabels = labels != null && values != null && labels.Length == values.Length ? labels : values;
            return this;
        }

        protected override string Sanitize(string value)
        {
            value = value ?? "";
            if (HasChoices && Array.IndexOf(Choices, value) < 0) return Default;
            return value;
        }

        string[] IEnumSetting.OptionNames => ChoiceLabels ?? new string[0];

        int IEnumSetting.SelectedIndex
        {
            get => HasChoices ? Array.IndexOf(Choices, Value) : -1;
            set { if (HasChoices && value >= 0 && value < Choices.Length) Value = Choices[value]; }
        }

        protected override bool Deserialize(JToken token, out string value)
        {
            value = token.Type == JTokenType.String ? (string)token : null;
            return value != null;
        }
    }

    /// <summary>Untyped access to an enum setting, for UI that doesn't know the enum type.</summary>
    public interface IEnumSetting
    {
        /// <summary>Option names in declaration order.</summary>
        string[] OptionNames { get; }

        /// <summary>Index of the current value in <see cref="OptionNames"/>; setting it changes the value.</summary>
        int SelectedIndex { get; set; }
    }

    /// <summary>Enum setting, stored by name (case-insensitive on load).</summary>
    public sealed class EnumSetting<TEnum> : Setting<TEnum>, IEnumSetting where TEnum : struct, Enum
    {
        private static readonly TEnum[] _values = (TEnum[])Enum.GetValues(typeof(TEnum));
        private static readonly string[] _names = Enum.GetNames(typeof(TEnum));

        public EnumSetting(string key, TEnum def, string label, string description, string category, Func<TEnum> legacy)
            : base(key, def, label, description, category, legacy) { }

        /// <summary>All allowed values, in declaration order (for dropdowns).</summary>
        public TEnum[] Options => _values;

        private string _optionKeyPrefix;

        /// <summary>
        /// [CHANGED] Option display names: the game's translations of prefix + lower-case enum name when
        /// <see cref="WithOptionKeys"/> was used (e.g. "l.quality_" + "default"), otherwise the enum names.
        /// </summary>
        public string[] OptionNames
        {
            get
            {
                if (_optionKeyPrefix == null) return _names;
                var labels = new string[_names.Length];
                for (int i = 0; i < _names.Length; i++)
                    labels[i] = GameText.Get(_optionKeyPrefix + _names[i].ToLowerInvariant(), _names[i]);
                return labels;
            }
        }

        /// <summary>[CHANGED] Translate option names through the game's "ui" bundle (vanilla's pattern). Returns this.</summary>
        public EnumSetting<TEnum> WithOptionKeys(string prefix)
        {
            _optionKeyPrefix = prefix;
            return this;
        }

        public int SelectedIndex
        {
            get => Array.IndexOf(_values, Value);
            set { if (value >= 0 && value < _values.Length) Value = _values[value]; }
        }

        protected override JToken Serialize(TEnum value) => value.ToString();

        protected override bool Deserialize(JToken token, out TEnum value)
        {
            value = default;
            return token.Type == JTokenType.String
                && Enum.TryParse((string)token, true, out value)
                && Enum.IsDefined(typeof(TEnum), value);
        }
    }

    /// <summary>Colour setting, stored as "#RRGGBBAA" (loads "#RRGGBB", "RRGGBB" too).</summary>
    public sealed class ColorSetting : Setting<Color>
    {
        public ColorSetting(string key, Color def, string label, string description, string category, Func<Color> legacy)
            : base(key, def, label, description, category, legacy) { }

        protected override JToken Serialize(Color value) => "#" + ColorUtility.ToHtmlStringRGBA(value);

        protected override bool Deserialize(JToken token, out Color value)
        {
            value = default;
            return token.Type == JTokenType.String && TryParseHex((string)token, out value);
        }

        /// <summary>[CHANGED] "#RRGGBB", or "#RRGGBBAA" when the colour isn't fully opaque (for display).</summary>
        public static string ToHex(Color color)
        {
            Color32 c = color;
            return "#" + (c.a == 255 ? ColorUtility.ToHtmlStringRGB(color) : ColorUtility.ToHtmlStringRGBA(color));
        }

        /// <summary>Parses "#RRGGBB" / "#RRGGBBAA"; the "#" is optional.</summary>
        public static bool TryParseHex(string text, out Color color)
        {
            color = default;
            if (string.IsNullOrEmpty(text)) return false;
            string hex = text[0] == '#' ? text : "#" + text;
            return ColorUtility.TryParseHtmlString(hex, out color);
        }
    }
}
