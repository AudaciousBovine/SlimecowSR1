using UnityEngine;

namespace Slimecow.Core.UI
{
    // Pins a UI piece's edges to its parent's edges, so it covers the parent and follows its size.
    // [CHANGED] Restructure (2026-11-25): new shared helper (Mistress), was Kit.Fill in the old kit.
    // [SOURCE] Unity's "stretch / stretch" anchor preset (anchors 0,0 → 1,1).
    // [PERFORMANCE] Set once; Unity's layout keeps it matched on resize. Nothing per frame.

    /// <summary>Stretches a RectTransform over its parent.</summary>
    public static class UIStretch
    {
        /// <summary>
        /// Makes <paramref name="rect"/> cover its parent exactly, following its size. Pivot goes to the centre.
        /// Null is ignored.
        /// </summary>
        public static void Fill(RectTransform rect) => Fill(rect, 0f, 0f, 0f, 0f);

        /// <summary>
        /// Makes <paramref name="rect"/> cover its parent with a margin in from each edge (in pixels; negative values
        /// reach outside the parent). Pivot goes to the centre. Null is ignored.
        /// </summary>
        public static void Fill(RectTransform rect, float left, float bottom, float right, float top)
        {
            if (rect == null) return;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
        }
    }
}
