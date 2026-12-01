using System;

namespace Slimecow.Core.SettingsData
{
    // [CHANGED] Restructure (2026-11-25): split out of SettingTypes.cs; dead legacy import removed.
    // [PERFORMANCE] Clamping runs only on set / load.

    /// <summary>A whole-number setting, clamped to [Min, Max] (no clamping if Max &lt; Min).</summary>
    public sealed class IntSetting : Setting<int>
    {
        /// <summary>Lowest allowed value.</summary>
        public int Min { get; }
        /// <summary>Highest allowed value.</summary>
        public int Max { get; }

        /// <param name="key">JSON key.</param>
        /// <param name="def">Default value (clamped to the range).</param>
        /// <param name="min">Lowest allowed value.</param>
        /// <param name="max">Highest allowed value.</param>
        /// <param name="label">Display label. Null or empty = the key.</param>
        /// <param name="description">Tooltip text. Null = none.</param>
        /// <param name="category">Subtab. Null = none.</param>
        public IntSetting(string key, int def, int min, int max, string label, string description, string category)
            : base(key, Math.Min(Math.Max(def, min), max), label, description, category)
        {
            Min = min;
            Max = max;
        }

        protected override int Sanitize(int value) => Max < Min ? value : Math.Min(Math.Max(value, Min), Max);
    }
}
