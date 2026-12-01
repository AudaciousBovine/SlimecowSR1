using UnityEngine;

namespace Slimecow.Core.SettingsData
{
    // [CHANGED] Restructure (2026-11-25): split out of SettingTypes.cs; dead legacy import removed.
    // [PERFORMANCE] Clamping runs only on set / load.

    /// <summary>
    /// A decimal-number setting, clamped to [Min, Max] (no clamping if Max &lt; Min). NaN / infinity reset to the
    /// default.
    /// </summary>
    public sealed class FloatSetting : Setting<float>
    {
        /// <summary>Lowest allowed value.</summary>
        public float Min { get; private set; }
        /// <summary>Highest allowed value.</summary>
        public float Max { get; private set; }
        /// <summary>Step size hint for UI (0 = free).</summary>
        public float Step { get; }

        /// <param name="key">JSON key.</param>
        /// <param name="def">Default value (clamped to the range).</param>
        /// <param name="min">Lowest allowed value.</param>
        /// <param name="max">Highest allowed value.</param>
        /// <param name="step">Step size hint for UI (0 = free).</param>
        /// <param name="label">Display label. Null or empty = the key.</param>
        /// <param name="description">Tooltip text. Null = none.</param>
        /// <param name="category">Subtab. Null = none.</param>
        public FloatSetting(string key, float def, float min, float max, float step, string label, string description,
                            string category)
            : base(key, Mathf.Clamp(def, min, max), label, description, category)
        {
            Min = min;
            Max = max;
            Step = step;
        }

        /// <summary>
        /// Updates the range (e.g. read from the game's own slider); call before pulling the value. Ignored unless
        /// max &gt; min.
        /// </summary>
        internal void SetRange(float min, float max)
        {
            if (!(max > min)) return;
            Min = min;
            Max = max;
        }

        protected override float Sanitize(float value)
        {
            if (float.IsNaN(value) || float.IsInfinity(value)) return Default;
            return Max < Min ? value : Mathf.Clamp(value, Min, Max);
        }
    }
}
