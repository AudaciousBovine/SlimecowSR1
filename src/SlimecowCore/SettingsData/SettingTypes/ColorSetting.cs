using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Slimecow.Core.SettingsData
{
    // [CHANGED] Restructure (2026-11-25): split out of SettingTypes.cs; dead legacy import removed.
    // [SOURCE] Stored as HTML hex via Unity ColorUtility.

    /// <summary>A colour setting, stored as "#RRGGBBAA" (also loads "#RRGGBB" and "RRGGBB").</summary>
    public sealed class ColorSetting : Setting<Color>
    {
        /// <param name="key">JSON key.</param>
        /// <param name="def">Default colour.</param>
        /// <param name="label">Display label. Null or empty = the key.</param>
        /// <param name="description">Tooltip text. Null = none.</param>
        /// <param name="category">Subtab. Null = none.</param>
        public ColorSetting(string key, Color def, string label, string description, string category)
            : base(key, def, label, description, category) { }

        protected override JToken Serialize(Color value) => "#" + ColorUtility.ToHtmlStringRGBA(value);

        protected override bool Deserialize(JToken token, out Color value)
        {
            value = default;
            return token.Type == JTokenType.String && TryParseHex((string)token, out value);
        }

        /// <summary>"#RRGGBB", or "#RRGGBBAA" when the colour isn't fully opaque (for display and preset files).</summary>
        public static string ToHex(Color color)
        {
            Color32 c = color;
            return "#" + (c.a == 255 ? ColorUtility.ToHtmlStringRGB(color) : ColorUtility.ToHtmlStringRGBA(color));
        }

        /// <summary>Parses "#RRGGBB" / "#RRGGBBAA"; the "#" is optional. False (and default) when unreadable.</summary>
        public static bool TryParseHex(string text, out Color color)
        {
            color = default;
            if (string.IsNullOrEmpty(text)) return false;
            string hex = text[0] == '#' ? text : "#" + text;
            return ColorUtility.TryParseHtmlString(hex, out color);
        }
    }
}
