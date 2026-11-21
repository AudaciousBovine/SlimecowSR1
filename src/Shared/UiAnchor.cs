using TMPro;
using UnityEngine;

namespace Slimecow.Shared
{
    // [CHANGED] Reusable screen anchor for overlay UI (FPS counter, later stamina bar etc.).
    // [SOURCE] Standard Unity RectTransform anchoring (anchorMin/Max + pivot + anchoredPosition).
    // [PERFORMANCE] Called once when UI is built. No per-frame cost.

    /// <summary>Nine screen positions, usable directly as an SRML config value.</summary>
    internal enum ScreenAnchor
    {
        TopLeft, TopCenter, TopRight,
        MiddleLeft, Center, MiddleRight,
        BottomLeft, BottomCenter, BottomRight
    }

    internal static class UiAnchor
    {
        /// <summary>
        /// Pins <paramref name="rect"/> to a screen anchor, offset inward by <paramref name="padding"/> pixels.
        /// Centered axes ignore padding on that axis.
        /// </summary>
        public static void Apply(RectTransform rect, ScreenAnchor anchor, Vector2 padding)
        {
            Vector2 point = ToPoint(anchor);
            rect.anchorMin = point;
            rect.anchorMax = point;
            rect.pivot = point;
            // Inward direction: left/bottom edge -> +1, right/top edge -> -1, center -> 0.
            rect.anchoredPosition = new Vector2((1f - 2f * point.x) * padding.x, (1f - 2f * point.y) * padding.y);
        }

        /// <summary>Text alignment matching the anchor, so text grows away from the screen edge.</summary>
        public static TextAlignmentOptions ToTextAlignment(ScreenAnchor anchor)
        {
            switch (anchor)
            {
                case ScreenAnchor.TopLeft: return TextAlignmentOptions.TopLeft;
                case ScreenAnchor.TopCenter: return TextAlignmentOptions.Top;
                case ScreenAnchor.TopRight: return TextAlignmentOptions.TopRight;
                case ScreenAnchor.MiddleLeft: return TextAlignmentOptions.Left;
                case ScreenAnchor.Center: return TextAlignmentOptions.Center;
                case ScreenAnchor.MiddleRight: return TextAlignmentOptions.Right;
                case ScreenAnchor.BottomLeft: return TextAlignmentOptions.BottomLeft;
                case ScreenAnchor.BottomCenter: return TextAlignmentOptions.Bottom;
                default: return TextAlignmentOptions.BottomRight;
            }
        }

        private static Vector2 ToPoint(ScreenAnchor anchor)
        {
            int i = (int)anchor;
            return new Vector2((i % 3) * 0.5f, 1f - (i / 3) * 0.5f);
        }
    }
}
