namespace Slimecow.Core.SettingsData
{
    // [CHANGED] Restructure (2026-11-25): split out of Setting.cs into its own file.

    /// <summary>
    /// An extra place a setting is shown, besides its own module's tab: main tab (group id), subtab (category) and
    /// header (section). Added with <see cref="SettingExtensions.ShowIn"/>.
    /// </summary>
    public struct SettingPlacement
    {
        /// <summary>Main tab id (a settings group's id).</summary>
        public readonly string TabId;
        /// <summary>Subtab within that tab. Never null.</summary>
        public readonly string Category;
        /// <summary>Header within the subtab. Never null (empty = none).</summary>
        public readonly string Section;

        public SettingPlacement(string tabId, string category, string section)
        {
            TabId = tabId;
            Category = category ?? "";
            Section = section ?? "";
        }
    }
}
