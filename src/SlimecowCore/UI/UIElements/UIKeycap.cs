using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SlimecowCore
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
        private const float SourceWidth = 58f, SourceHeight = 67f; // UI_Keycap.png: one 1× key's shape
        private const float LipFraction = 6f / 67f;                // the sprite's bottom lip; text sits above it
        private const float SidePadding = 6f;

        /// <summary>
        /// Adds a keycap labelled <paramref name="label"/> (e.g. "Esc") under <paramref name="parent"/>, in
        /// <paramref name="color"/> with <paramref name="textColor"/> text. <paramref name="widthUnits"/>: 1–3, or 0 to
        /// pick from the label. If <paramref name="onClick"/> is given it's a button with hover / press shades.
        /// Not positioned. Returns its image (never null).
        /// </summary>
        public static Image Add(Transform parent, string label, Color color, Color textColor, Action onClick = null,
                                int widthUnits = 0)
        {
            var image = UISpriteImage.Add(parent, "Keycap " + label, UISpriteLibrary.Keycap, color, UIStyle.CornersKeycap);
            int units = widthUnits > 0 ? Mathf.Clamp(widthUnits, 1, 3) : WidthFor(label);
            image.rectTransform.sizeDelta = new Vector2(Height * SourceWidth / SourceHeight * units, Height);

            var text = UILabel.Add(image.transform, label, FontSize, textColor, TextAlignmentOptions.Center);
            text.fontStyle = FontStyles.Bold;
            var rect = text.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(SidePadding, Height * LipFraction); // keep the label on the key face
            rect.offsetMax = new Vector2(-SidePadding, 0f);

            if (onClick != null)
            {
                var button = image.gameObject.AddComponent<Button>();
                button.targetGraphic = image;
                UIColorShades.ApplyStates(button, color);
                button.onClick.AddListener(() => onClick());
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
