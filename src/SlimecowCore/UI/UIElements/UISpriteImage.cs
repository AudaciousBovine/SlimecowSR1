using UnityEngine;
using UnityEngine.UI;

namespace Slimecow.Core.UI
{
    // Puts a library sprite on an image: sliced when the sprite has 9-slice borders (corners keep their size), whole
    // and aspect-kept otherwise; tinted; corner size set through pixelsPerUnitMultiplier.
    // [CHANGED] Restructure (2026-11-26): new (Mistress), was Kit.SetSprite / Kit.Picture in the old kit.
    // [SOURCE] Unity UI Image.Type.Sliced + pixelsPerUnitMultiplier (higher = smaller corners).
    // [PERFORMANCE] Set once when built. The sprite comes from UISpriteLibrary's cache.

    /// <summary>Sets library sprites on images.</summary>
    public static class UISpriteImage
    {
        /// <summary>
        /// Sets the library sprite <paramref name="spriteName"/> on <paramref name="image"/>, tinted
        /// <paramref name="tint"/>. <paramref name="corners"/> scales the 9-slice corners (1 = as drawn, 2 = half).
        /// A missing sprite leaves the image without one (the library warns). Null image is ignored.
        /// </summary>
        public static void Set(Image image, string spriteName, Color tint, float corners = UIStyle.CornersLarge)
        {
            if (image == null) return;
            var sprite = UISpriteLibrary.Get(spriteName);
            image.sprite = sprite;
            image.color = tint;
            bool sliced = sprite != null && sprite.border != Vector4.zero;
            image.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            image.preserveAspect = !sliced;
            image.pixelsPerUnitMultiplier = corners;
        }

        /// <summary>
        /// Adds a child image called <paramref name="name"/> under <paramref name="parent"/> with the library sprite
        /// (see <see cref="Set"/>). It isn't positioned: place it with e.g. UIStretch.
        /// </summary>
        public static Image Add(Transform parent, string name, string spriteName, Color tint,
                                float corners = UIStyle.CornersLarge)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            Set(image, spriteName, tint, corners);
            return image;
        }
    }
}
