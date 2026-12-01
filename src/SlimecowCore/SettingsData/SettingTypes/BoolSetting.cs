namespace Slimecow.Core.SettingsData
{
    // [CHANGED] Restructure (2026-11-25): split out of SettingTypes.cs; dead legacy import removed.

    /// <summary>An on / off setting.</summary>
    public sealed class BoolSetting : Setting<bool>
    {
        /// <param name="key">JSON key.</param>
        /// <param name="def">Default value.</param>
        /// <param name="label">Display label. Null or empty = the key.</param>
        /// <param name="description">Tooltip text. Null = none.</param>
        /// <param name="category">Subtab. Null = none.</param>
        public BoolSetting(string key, bool def, string label, string description, string category)
            : base(key, def, label, description, category) { }
    }
}
