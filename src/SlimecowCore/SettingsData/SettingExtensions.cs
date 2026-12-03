using System;

namespace Slimecow.Core.SettingsData
{
    // Small add-ons chained when declaring a setting, e.g.
    //   new BoolSetting(...).InSection("Display").WithLabelKey("l.fps")
    // Each returns the same setting, so they chain.
    // [CHANGED] Restructure (2026-11-25): split out of Setting.cs into its own file; comments updated.
    // [SOURCE] General C# fluent-builder practice (extension methods returning the receiver).
    // [PERFORMANCE] Declaration time only (once per setting at startup).

    /// <summary>Fluent helpers for declaring settings.</summary>
    public static class SettingExtensions
    {
        /// <summary>
        /// [CHANGED] 2026-11-29 (Mistress): Slimecow's own default for a game option, overriding the game's while "Use
        /// Slimecow defaults" is on (the reset arrow and Reset Options use it). Call at declaration.
        /// </summary>
        public static TSetting WithSlimecowDefault<TSetting, T>(this TSetting setting, T value) where TSetting : Setting<T>
        {
            setting.SetSlimecowDefault(value);
            return setting;
        }

        /// <summary>
        /// [CHANGED] 2026-11-29: leaves the setting out of the Settings window (it's still reset with its tab). Call at
        /// declaration.
        /// </summary>
        public static T HideFromMenu<T>(this T setting) where T : Setting
        {
            setting.Hidden = true;
            return setting;
        }

        /// <summary>
        /// [CHANGED] 2026-11-30: shows the setting in the Settings window only while <paramref name="condition"/> returns
        /// true (checked per page build, e.g. main menu only). Hidden ones are still reset with their tab. Call at
        /// declaration.
        /// </summary>
        public static T ShowWhen<T>(this T setting, System.Func<bool> condition) where T : Setting
        {
            setting.ShowCondition = condition;
            return setting;
        }

        /// <summary>
        /// [CHANGED] 2026-12-02: greys the setting's control in the Settings window while <paramref name="condition"/> is
        /// false, re-checked live whenever <paramref name="watch"/> changes (e.g. a picture only matters in Static mode).
        /// The value is kept either way.
        /// </summary>
        public static T EnableWhen<T>(this T setting, System.Func<bool> condition, Setting watch) where T : Setting
        {
            setting.EnableCondition = condition;
            setting.EnableWatch = watch;
            return setting;
        }

        /// <summary>Puts the setting under a header (section) within its subtab. Null = no header.</summary>
        public static T InSection<T>(this T setting, string section) where T : Setting
        {
            setting.Section = section ?? "";
            return setting;
        }

        /// <summary>
        /// Binds the value to a game option: <paramref name="get"/> reads it (when the settings window opens and after
        /// another game setting changes), <paramref name="set"/> applies each change. A bound setting is never saved
        /// to our JSON (the game saves it). Call at declaration.
        /// </summary>
        public static TSetting Bind<TSetting, T>(this TSetting setting, Func<T> get, Action<T> set)
            where TSetting : Setting<T>
        {
            setting.SetBinding(get, set);
            return setting;
        }

        /// <summary>
        /// Also shows the setting in another main tab / subtab (e.g. a module's key under Controls → General), besides
        /// its own module's tab, so it feels vanilla while still showing which module it belongs to. The owning module
        /// still stores it; both rows stay in sync.
        /// </summary>
        /// <param name="tabId">The main tab's id (a settings group id, e.g. the Controls page's).</param>
        /// <param name="category">Subtab. Null = none.</param>
        /// <param name="section">Header within the subtab. Empty = none.</param>
        public static T ShowIn<T>(this T setting, string tabId, string category, string section = "") where T : Setting
        {
            setting.AddPlacement(new SettingPlacement(tabId, category, section));
            return setting;
        }

        /// <summary>Uses the game's translation of <paramref name="key"/> (UI bundle) as the label.</summary>
        public static T WithLabelKey<T>(this T setting, string key) where T : Setting
        {
            setting.LabelKey = key;
            return setting;
        }
    }
}
