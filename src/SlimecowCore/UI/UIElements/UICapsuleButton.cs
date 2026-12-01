using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Slimecow.Core.UI
{
    // An action button (Mistress's slime roles: Pink for actions, Boom for danger): the game's capsule shape in one
    // colour with its derived hover / pressed / disabled shades, white text above the capsule's lip, and the hover /
    // press bounce like the main menu buttons (lifted, so a button in a list isn't clipped).
    // [CHANGED] Restructure (2026-11-26): was Kit.CapsuleButton; namespace SlimecowCore; states from UIColorShades.
    // Sizes to be fine-tuned with Mistress.
    // [SOURCE] Old kit capsule button; Unity Button (colour tint).
    // [PERFORMANCE] Built once; hover / press is Unity's colour tint; the bounce only runs while it moves.

    /// <summary>Capsule action buttons.</summary>
    public static class UICapsuleButton
    {
        /// <summary>Default button height.</summary>
        public const float Height = 56f; // [CHANGED] Mistress, 2026-11-26 (was 60)
        /// <summary>Smallest the text may shrink to when it doesn't fit.</summary>
        public const float MinTextSize = 14f;
        private const float TextPadding = 6f;   // [CHANGED] top and bottom of the face (Mistress, 2026-11-26: like everything else)
        // [CHANGED] The art's bottom lip (darker band): 31 of its 231 px (measured 2026-11-26). The text is padded on the
        // face above it, so it's centred on what reads as the button (Mistress: it sat low).
        private const float LipPixels = 31f;
        private const float SidePadding = 8f;   // text's distance from the round ends ([CHANGED] Mistress, 2026-11-26; was 20)
        private const float CornerPixels = 115f; // the capsule sprite's side border (UISpriteLibrary.CapsuleBorder)

        /// <summary>
        /// Adds a capsule button labelled <paramref name="text"/> under <paramref name="parent"/>, in
        /// <paramref name="color"/>, <paramref name="size"/> big (height <see cref="Height"/> if size.y is 0). Clicking
        /// calls <paramref name="onClick"/> (may be null). Not positioned. Never null.
        /// </summary>
        public static Button Add(Transform parent, string text, Color color, Vector2 size, Action onClick)
        {
            if (size.y <= 0f) size.y = Height;
            var image = UISpriteImage.Add(parent, "Button " + text, UISpriteLibrary.Capsule, color, Corners(size.y));
            image.rectTransform.sizeDelta = size;
            var layout = image.gameObject.AddComponent<LayoutElement>(); // keeps its size in layout groups
            layout.preferredWidth = size.x;
            layout.preferredHeight = size.y;

            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            UIColorShades.ApplyStates(button, color);
            if (onClick != null) button.onClick.AddListener(() => onClick());

            AddLabel(image, text, size.y, UILabel.TextOnDark);
            UIBounce.AddTo(image.gameObject).Lift = true;
            return button;
        }

        /// <summary>
        /// [CHANGED] 2026-11-27: the capsule sprite's corner scale for a button <paramref name="height"/> tall (round ends
        /// at any height). Shared with UITabButton, so tabs and buttons never drift apart.
        /// </summary>
        internal static float Corners(float height) => CornerPixels / (height / 2f);

        /// <summary>
        /// [CHANGED] 2026-11-27: the button text on <paramref name="capsule"/> (a capsule <paramref name="height"/> tall):
        /// centred on the face above the lip, padded, shrinking to fit. Shared with UITabButton.
        /// </summary>
        internal static TextMeshProUGUI AddLabel(Image capsule, string text, float height, Color color)
        {
            var label = UILabel.Add(capsule.transform, text, UIStyle.BodySize, color, TextAlignmentOptions.Center);
            label.enableAutoSizing = true;
            label.fontSizeMax = UIStyle.BodySize;
            label.fontSizeMin = MinTextSize;
            float lip = LipPixels / Corners(height); // the lip on screen, scaled like the corners (~7.5 at 56)
            UIStretch.Fill(label.rectTransform, SidePadding, lip + TextPadding, SidePadding, TextPadding);
            return label;
        }
    }
}
