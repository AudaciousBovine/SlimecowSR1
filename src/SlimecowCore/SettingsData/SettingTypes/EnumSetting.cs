using System;
using Newtonsoft.Json.Linq;
using Slimecow.Core.Foundation;

namespace Slimecow.Core.SettingsData
{
    // [CHANGED] Restructure (2026-11-25): split out of SettingTypes.cs (one type per file); dead legacy import and
    // unused Options removed; follows IChoiceSetting (was IEnumSetting).
    // [PERFORMANCE] Sanitize runs only on set / load. OptionNames builds a new array per call when translated: only
    // when a dropdown opens, and uncached on purpose so a language change shows.

    /// <summary>Pick one value of an enum, stored by name (case-insensitive on load).</summary>
    public sealed class EnumSetting<TEnum> : Setting<TEnum>, IChoiceSetting where TEnum : struct, Enum
    {
        private static readonly TEnum[] _values = (TEnum[])Enum.GetValues(typeof(TEnum));
        private static readonly string[] _names = Enum.GetNames(typeof(TEnum));

        private string _optionKeyPrefix;
        private LanguageEntry[] _optionEntries; // [CHANGED] 2026-12-01: our own option names, built on first use
        private const string OptionPart = "option.";

        /// <param name="key">JSON key.</param>
        /// <param name="def">Default value.</param>
        /// <param name="label">Display label. Null or empty = the key.</param>
        /// <param name="description">Tooltip text. Null = none.</param>
        /// <param name="category">Subtab. Null = none.</param>
        public EnumSetting(string key, TEnum def, string label, string description, string category)
            : base(key, def, label, description, category) { }

        /// <summary>
        /// Option display names, in declaration order: the game's translations of prefix + lower-case enum name when
        /// <see cref="WithOptionKeys"/> was used (e.g. "l.quality_" + "default"), otherwise the enum names.
        /// </summary>
        public string[] OptionNames
        {
            get
            {
                var labels = new string[_names.Length];
                if (_optionKeyPrefix == null) // [CHANGED] 2026-12-01: our own options: "<setting>.option.<name>"
                {
                    if (_optionEntries == null) _optionEntries = new LanguageEntry[_names.Length];
                    for (int i = 0; i < _names.Length; i++)
                    {
                        var entry = Entry(ref _optionEntries[i], OptionPart + _names[i].ToLowerInvariant(), _names[i]);
                        labels[i] = entry != null ? entry.Value : _names[i];
                    }
                    return labels;
                }
                for (int i = 0; i < _names.Length; i++)
                    labels[i] = VanillaText.Get(_optionKeyPrefix + _names[i].ToLowerInvariant(), _names[i]);
                return labels;
            }
        }

        /// <summary>Translates option names through the game's UI bundle (vanilla's pattern). Returns this.</summary>
        public EnumSetting<TEnum> WithOptionKeys(string prefix)
        {
            _optionKeyPrefix = prefix;
            return this;
        }

        /// <summary>Index of the current value in <see cref="OptionNames"/>; setting an index in range changes the value.</summary>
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
}
