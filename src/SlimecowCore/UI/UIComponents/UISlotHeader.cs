using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Slimecow.Core.UI
{
    // [CHANGED] 2026-12-02: new (Mistress: a reusable component). The small header above a slot (a field, a card, a
    // list): 18 text like the Career button's "Career Profile" line, left or centred, in a row that has room on its right
    // for more (e.g. a field's error in Boom red). Place the slot right below it, UISlotHeader.Gap apart.
    // [SOURCE] The New Game pages' field labels (Mistress's style), moved here.
    // [PERFORMANCE] Built once; pops in with its window (intro only). Nothing per frame.

    /// <summary>A slot's small header. Build with <see cref="Add"/>.</summary>
    public static class UISlotHeader
    {
        /// <summary>Header text size (the Career button's header line).</summary>
        public const float TextSize = 18f;
        /// <summary>Header row height (also its layout height).</summary>
        public const float Height = 22f;
        /// <summary>Gap between the header and its slot.</summary>
        public const float Gap = 4f;
        private const float Spacing = 8f; // between the header text and anything added to its row

        /// <summary>
        /// Adds a header reading <paramref name="text"/> under <paramref name="parent"/> (best in a vertical layout, above
        /// its slot), dark text for the light panels, left-aligned or <paramref name="centred"/>. Returns its row: add
        /// more to it (they go right of the text, e.g. a right-aligned error). The text is the row's first child. Never
        /// null.
        /// </summary>
        public static RectTransform Add(Transform parent, string text, bool centred = false)
        {
            var row = (RectTransform)new GameObject("Header " + text, typeof(RectTransform)).transform;
            row.SetParent(parent, false);
            row.sizeDelta = new Vector2(row.sizeDelta.x, Height);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = Spacing;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = true;
            var size = row.gameObject.AddComponent<LayoutElement>();
            size.minHeight = size.preferredHeight = Height;
            // Never grows: a row that expands its children counts as stretchable, and the header took the spare height
            // (pushed away from its slot, the page off the top).
            size.flexibleHeight = 0f;

            var label = UILabel.Add(row, text, TextSize, UILabel.TextOnLight,
                                    centred ? TextAlignmentOptions.Midline : TextAlignmentOptions.MidlineLeft);
            label.enableWordWrapping = false;
            if (centred) label.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f; // spans the row: centred over the slot
            UIBounce.AddIntroOnly(label.gameObject);
            return row;
        }
    }
}
