using UnityEngine;
using UnityEngine.UI;

namespace Slimecow.Core.UI
{
    // Outlines as an add-on (docs/plan.md → "Colours and state colouring"): one extra image just behind the part,
    // the same shape, a little bigger. The part itself isn't rebuilt. Windows use 6, selected tabs 4 (Mistress; UITabButton).
    // [CHANGED] Restructure (2026-11-26): new; replaces the old window frame's built-in outline. "Only while selected"
    // comes later with tabs.
    // [SOURCE] General UI practice (a backing shape); Unity RectTransform offsets.
    // [PERFORMANCE] One image per outline, built once; nothing per frame. A little overdraw behind the part.

    /// <summary>Adds outlines behind UI parts.</summary>
    public static class UIOutline
    {
        /// <summary>The window outline width (Mistress).</summary>
        public const float WindowWidth = 6f;
        /// <summary>A window's corner radius on screen (the game's window art: 28 px border at corners 1).</summary>
        public const float WindowCorner = 28f;

        // [CHANGED] 2026-11-26 (Mistress): drawn with a flat white rounded shape (the bubble fill), not the part's own
        // sprite: the game's shapes are shaded grey, so a white tint came out light grey. Its round corner is sized to
        // the part's corner plus the outline width, so the ring keeps an even width.
        private const float FlatCornerPixels = 32f; // the bubble's 9-slice border (UISpriteLibrary.BubbleBorder)

        /// <summary>
        /// Adds a solid outline <paramref name="width"/> wide around <paramref name="part"/>, in
        /// <paramref name="color"/>: a flat rounded sibling drawn just before it. <paramref name="partCorner"/> is the
        /// part's visible corner radius on screen (default: a window's, 28). It follows the part's anchors, so it stays
        /// matched as long as the part keeps its place in its parent (move the parent, not the part). Doesn't take
        /// clicks. Returns the outline image, or null if the part has no parent.
        /// </summary>
        public static Image Behind(Image part, Color color, float width, float partCorner = WindowCorner)
        {
            if (part == null || part.transform.parent == null) return null;
            var go = new GameObject(part.name + " Outline", typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(part.transform.parent, false);
            rect.SetSiblingIndex(part.transform.GetSiblingIndex()); // just before (= behind) the part

            var target = part.rectTransform;
            rect.anchorMin = target.anchorMin;
            rect.anchorMax = target.anchorMax;
            rect.pivot = target.pivot;
            rect.offsetMin = target.offsetMin - new Vector2(width, width);
            rect.offsetMax = target.offsetMax + new Vector2(width, width);

            var image = go.AddComponent<Image>();
            // Higher multiplier = smaller corners: scale the flat shape's corner to the part's corner + the width.
            UISpriteImage.Set(image, UISpriteLibrary.Bubble, color, FlatCornerPixels / Mathf.Max(1f, partCorner + width));
            image.raycastTarget = false;
            return image;
        }
    }
}
