using TMPro;
using UnityEngine;
using Slimecow.Core.Foundation;

namespace Slimecow.Core.UI
{
    // A text element in the game's UI font. Text colour rule (Mistress, 2026-11-26): white, black on light backgrounds.
    // [CHANGED] Restructure (2026-11-26): was Kit.Label; namespace SlimecowCore; the font from VanillaFonts (cached).
    // [SOURCE] TextMeshPro UGUI.
    // [PERFORMANCE] Built once; TMP only re-meshes when the text changes.

    /// <summary>Text labels.</summary>
    public static class UILabel
    {
        /// <summary>Text on dark or saturated backgrounds (windows, buttons).</summary>
        public static readonly Color TextOnDark = Color.white;
        /// <summary>Text on light backgrounds (panels, rows, cards, the selected yellow).</summary>
        public static readonly Color TextOnLight = Color.black;

        /// <summary>
        /// Adds a one-line label under <paramref name="parent"/> (not positioned: place it, e.g. with UIStretch).
        /// Doesn't take clicks. Never null. [CHANGED] 2026-12-03 (Mistress): every Slimecow text centres vertically on the
        /// font's line (Left / Center / Right = middle); never the Midline options, which centre on the drawn letters
        /// so descenders (g, y, p, q) lift the text.
        /// </summary>
        public static TextMeshProUGUI Add(Transform parent, string text, float size, Color color,
                                          TextAlignmentOptions align = TextAlignmentOptions.Left)
        {
            var go = new GameObject("Label", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var label = go.AddComponent<TextMeshProUGUI>();
            var font = VanillaFonts.Ui;
            if (font != null) label.font = font;
            label.text = text;
            label.fontSize = size;
            label.color = color;
            label.alignment = align;
            label.enableWordWrapping = false;
            label.raycastTarget = false;
            return label;
        }
    }
}
