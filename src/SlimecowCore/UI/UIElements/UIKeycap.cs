using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

using Slimecow.Core.Audio;

namespace Slimecow.Core.UI
{
    // A keyboard key: the keycap sprite (9-sliced) in fixed widths 1× / 2× / 3× with a bold label (Mistress: fixed
    // sizes, no odd key widths). Optionally clickable, e.g. the windows' Esc close key (Mistress's design: shows the
    // key that closes the window).
    // [CHANGED] Restructure (2026-11-26): was KeyCap; namespace SlimecowCore; colours from UIColorShades, font from
    // VanillaFonts. For now only the normal size; the small one (keys inside buttons), the device look and Boom
    // cracks on hover come back with their users.
    // [SOURCE] Keycap sprite = the game's ammo_key (bundled copy UI_Keycap, 58×67). Unity Button, colour tint.
    // [PERFORMANCE] Built once; hover / press is Unity's colour tint. Nothing per frame.

    /// <summary>A keycap showing a key name.</summary>
    public static class UIKeycap
    {
        /// <summary>Height of a normal keycap (window close keys, standalone keys).</summary>
        public const float Height = 52f;
        /// <summary>Label size of a normal keycap.</summary>
        public const float FontSize = 20f;
        /// <summary>[CHANGED] 2026-11-29: height of a small keycap (keys inside buttons; old 36).</summary>
        public const float SmallHeight = 36f;
        /// <summary>[CHANGED] 2026-11-29: label size of a small keycap (old 14).</summary>
        public const float SmallFontSize = 14f;
        /// <summary>[CHANGED] Width of one key unit (Mistress, 2026-11-26: 48; was 45 from the art's shape).</summary>
        public const float UnitWidth = 48f;
        private const float TextPadding = 6f; // [CHANGED] all round on the key's face (Mistress, 2026-11-26: 6)
        // [CHANGED] The art's bottom lip (light band + dark edge): 14 of its 67 px (measured 2026-11-26). The text is
        // padded on the face above it, so it's centred on the key (like the capsule buttons).
        private const float LipPixels = 14f;

        /// <summary>
        /// Adds a keycap labelled <paramref name="label"/> (e.g. "Esc") under <paramref name="parent"/>, in
        /// <paramref name="color"/> with <paramref name="textColor"/> text. <paramref name="widthUnits"/>: 1–3, or 0 to
        /// pick from the label. If <paramref name="onClick"/> is given it's a button with hover / press shades.
        /// <paramref name="small"/>: the small size (keys inside buttons), everything scaled to <see cref="SmallHeight"/>.
        /// Not positioned. Returns its image (never null).
        /// </summary>
        public static Image Add(Transform parent, string label, Color color, Color textColor, Action onClick = null,
                                int widthUnits = 0, bool small = false)
        {
            float scale = small ? SmallHeight / Height : 1f;
            var image = UISpriteImage.Add(parent, "Keycap " + label, UISpriteLibrary.Keycap, color, UIStyle.CornersKeycap / scale);
            int units = widthUnits > 0 ? Mathf.Clamp(widthUnits, 1, 3) : WidthFor(label);
            image.rectTransform.sizeDelta = new Vector2(UnitWidth * units * scale, Height * scale);

            var text = UILabel.Add(image.transform, label, small ? SmallFontSize : FontSize, textColor, TextAlignmentOptions.Center);
            text.fontStyle = FontStyles.Bold;
            var rect = text.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            float lip = LipPixels / UIStyle.CornersKeycap * scale; // the lip on screen, scaled like the corners (~7)
            float padding = TextPadding * scale;
            rect.offsetMin = new Vector2(padding, lip + padding);
            rect.offsetMax = new Vector2(-padding, -padding);

            if (onClick != null)
            {
                var button = image.gameObject.AddComponent<Button>();
                button.targetGraphic = image;
                UIColorShades.ApplyStates(button, color);
                button.onClick.AddListener(() => onClick());
                SoundEffectTrigger.ClickSound(button); // [CHANGED] 2026-12-03: click sound (mouse or key)
                UIBounce.AddTo(image.gameObject); // [CHANGED] Mistress: clickable keys jiggle like every button
            }
            return image;
        }

        /// <summary>Width class for a label: known wide keys first, then by length (1–3 chars → 1×, 4–6 → 2×, else 3×).</summary>
        public static int WidthFor(string label)
        {
            if (string.IsNullOrEmpty(label)) return 1;
            switch (label.ToLowerInvariant())
            {
                case "space": return 3;
                case "shift": case "ctrl": case "enter": case "backspace": case "alt": case "caps": return 2;
            }
            return label.Length <= 3 ? 1 : label.Length <= 6 ? 2 : 3;
        }
    }
}
