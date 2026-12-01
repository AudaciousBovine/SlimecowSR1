using UnityEngine;
using UnityEngine.UI;

namespace Slimecow.Core.UI
{
    // Sizes an image to its parent while keeping the picture's aspect: Fill covers the parent and trims the edges,
    // Fit shows the whole picture and leaves gaps. A setup step: Unity's AspectRatioFitter does the work.
    // [CHANGED] Restructure (2026-11-25): new behavior (Mistress), from MenuCover.AddLoadingImage's crop-to-fill, plus
    // a Fit mode.
    // [SOURCE] Unity UI AspectRatioFitter (EnvelopeParent = fill and crop, FitInParent = fit inside).
    // [PERFORMANCE] Set once. The fitter only recalculates when the parent's size changes; nothing per frame.

    /// <summary>How <see cref="UIImageFit"/> sizes an image inside its parent.</summary>
    public enum UIImageFitMode
    {
        /// <summary>Covers the whole parent; the picture's edges are trimmed when the aspects differ.</summary>
        Fill,
        /// <summary>The whole picture stays visible; gaps are left when the aspects differ.</summary>
        Fit,
    }

    /// <summary>Keeps an image at its picture's aspect inside its parent.</summary>
    public static class UIImageFit
    {
        /// <summary>
        /// Fits <paramref name="image"/> to its parent in <paramref name="mode"/>, using its current sprite's aspect.
        /// Call again after changing the sprite (the fitter is reused). Returns the fitter, or null (logged) if the
        /// image has no sprite.
        /// </summary>
        public static AspectRatioFitter Apply(Image image, UIImageFitMode mode)
        {
            if (image == null) return null;
            var sprite = image.sprite;
            if (sprite == null || sprite.rect.height <= 0f)
            {
                Main.Log.Warn($"UIImageFit: '{image.name}' has no sprite to fit.");
                return null;
            }

            var fitter = image.GetComponent<AspectRatioFitter>();
            if (fitter == null) fitter = image.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = mode == UIImageFitMode.Fill
                ? AspectRatioFitter.AspectMode.EnvelopeParent
                : AspectRatioFitter.AspectMode.FitInParent;
            fitter.aspectRatio = sprite.rect.width / sprite.rect.height;
            return fitter;
        }
    }
}
