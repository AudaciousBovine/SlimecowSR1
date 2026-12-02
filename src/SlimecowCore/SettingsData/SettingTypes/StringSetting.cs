using System;
using Newtonsoft.Json.Linq;
using Slimecow.Core.Foundation;

namespace Slimecow.Core.SettingsData
{
    // [CHANGED] Restructure (2026-11-25): split out of SettingTypes.cs; dead legacy import removed; follows
    // IChoiceSetting (was IEnumSetting); no new empty array per call.
    // [SOURCE] Choices: same idea as EnumSetting, string-backed (Mistress: font as a dropdown).
    // [PERFORMANCE] Sanitize runs only on set / load (a linear scan of the choices).
    // [CHANGED] 2026-12-01: choice labels are translatable ("<setting>.option.<value>", like EnumSetting; Mistress's
    // title Background picks). OptionNames builds one array per call: only when a dropdown is built.

    /// <summary>
    /// A text setting. With <see cref="WithChoices"/> it becomes pick-one-of-a-list; the stored value is still the
    /// plain string, so a setting can switch between free text and choices without breaking saved files (a value not
    /// in the list resets to the default).
    /// </summary>
    public sealed class StringSetting : Setting<string>, IChoiceSetting
    {
        /// <summary>Allowed values, or null for free text.</summary>
        public string[] Choices { get; private set; }
        /// <summary>Display names for <see cref="Choices"/> (the values themselves when none were given).</summary>
        public string[] ChoiceLabels { get; private set; }
        /// <summary>True when the value is limited to <see cref="Choices"/>.</summary>
        public bool HasChoices => Choices != null && Choices.Length > 0;

        /// <param name="key">JSON key.</param>
        /// <param name="def">Default value. Null = empty.</param>
        /// <param name="label">Display label. Null or empty = the key.</param>
        /// <param name="description">Tooltip text. Null = none.</param>
        /// <param name="category">Subtab. Null = none.</param>
        public StringSetting(string key, string def, string label, string description, string category)
            : base(key, def ?? "", label, description, category) { }

        /// <summary>
        /// Limits the value to <paramref name="values"/>. <paramref name="labels"/> (same length, optional) are shown
        /// instead of the raw values. Call at declaration, before the settings load. Returns this.
        /// </summary>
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

        private LanguageEntry[] _choiceEntries; // built on first use
        private const string OptionPart = "option.";

        // The labels in the current language (English when the setting isn't in a group yet).
        string[] IChoiceSetting.OptionNames
        {
            get
            {
                if (!HasChoices) return Array.Empty<string>();
                if (_choiceEntries == null) _choiceEntries = new LanguageEntry[Choices.Length];
                var labels = new string[Choices.Length];
                for (int i = 0; i < Choices.Length; i++)
                {
                    var entry = Entry(ref _choiceEntries[i], OptionPart + Choices[i].ToLowerInvariant(), ChoiceLabels[i]);
                    labels[i] = entry != null ? entry.Value : ChoiceLabels[i];
                }
                return labels;
            }
        }

        int IChoiceSetting.SelectedIndex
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
}
