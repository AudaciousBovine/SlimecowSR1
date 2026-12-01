namespace Slimecow.Core.SettingsData
{
    // [CHANGED] Restructure (2026-11-25): split out of SettingTypes.cs; renamed from IEnumSetting, since
    // StringSetting (with choices) follows it too, not only enums.

    /// <summary>
    /// A setting whose value is one of a list (EnumSetting, StringSetting with choices), so UI can offer the list
    /// without knowing the value's type.
    /// </summary>
    public interface IChoiceSetting
    {
        /// <summary>Display names of the options, in order. Never null (empty when there are none).</summary>
        string[] OptionNames { get; }

        /// <summary>Index of the current value in <see cref="OptionNames"/> (-1 if none); setting it changes the value.</summary>
        int SelectedIndex { get; set; }
    }
}
