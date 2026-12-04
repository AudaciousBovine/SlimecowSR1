using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Slimecow.Core.Foundation;
using Slimecow.Core.Lang;
using Slimecow.Core.SettingsData;

namespace Slimecow.Core.UI
{
    // A system window (Mistress's slime roles, docs/plan.md): Pink Slime body (the game's window sprite) with a 6 px
    // white outline, a white title (40), the Esc keycap in Boom to close it, a content area and an optional footer row
    // (Mistress: buttons go in the footer so they don't take space from the content). Dragged by its title strip.
    // [CHANGED] 2026-12-02 (Mistress): a Back button (Boom, Menu Back keycap) at the footer's left in every window.
    // [CHANGED] Restructure (2026-11-26): was Kit.Window; the outline is the UIOutline add-on, the close key UIKeycap,
    // colours from ColorPresetLibrary + UIColorShades.
    // [SOURCE] Old kit window (sizes tuned with Mistress 2026-11-21 to 24).
    // [PERFORMANCE] Built once per open; nothing per frame (drag only while dragging).

    /// <summary>A system window. Build with <see cref="Add"/>, then fill <see cref="Content"/> and <see cref="Footer"/>.</summary>
    public sealed class UIWindow
    {
        /// <summary>Title text size (Mistress, 2026-11-26).</summary>
        public const float TitleSize = 40f;
        /// <summary>
        /// Header height: the title and the drag strip ([CHANGED] Mistress, 2026-11-26: 72, matching the footer; was 76).
        /// </summary>
        public const float HeaderHeight = 72f;
        /// <summary>Footer row height (when there is one); matches the header.</summary>
        public const float FooterHeight = 72f;
        /// <summary>
        /// Space between the body's edges and the content / footer ([CHANGED] Mistress, 2026-11-26: 8, was 24).
        /// </summary>
        public const float Padding = 8f;
        private const float CloseKeyInset = 16f; // Esc key inside the top-right corner (Mistress)
        private const float TitleTopInset = 8f; // [CHANGED] Mistress, 2026-11-26 (was 12)
        internal const string CloseKeyLabel = "Esc"; // [CHANGED] 2026-12-01: internal, the Controls legend shows the same key
        /// <summary>[CHANGED] 2026-12-02 (Mistress): width of the footer's Back button.</summary>
        public const float BackWidth = 200f;
        /// <summary>
        /// [CHANGED] 2026-12-02: where left-aligned footer content starts when the window has a Back button (its width
        /// plus <see cref="Padding"/>), from the footer's left edge.
        /// </summary>
        public const float FooterLeftStart = BackWidth + Padding;

        /// <summary>The window's root (moved when dragged; size = the window).</summary>
        public RectTransform Root { get; private set; }
        /// <summary>The pink body image (takes clicks, so nothing behind the window gets them).</summary>
        public Image Body { get; private set; }
        /// <summary>The title label.</summary>
        public TextMeshProUGUI Title { get; private set; }
        /// <summary>Where the window's content goes (below the title, above the footer, padded).</summary>
        public RectTransform Content { get; private set; }
        /// <summary>The footer row (bottom, padded), or null when built without one.</summary>
        public RectTransform Footer { get; private set; }
        /// <summary>[CHANGED] 2026-12-02: the footer's Back button, or null when there is none.</summary>
        public Button Back { get; private set; }
        /// <summary>The window colour (panels / rows derive from it with UIColorShades).</summary>
        public Color Color { get; private set; }

        /// <summary>
        /// Builds a window of <paramref name="size"/> centred in <paramref name="parent"/> (e.g. a layer's Content),
        /// titled <paramref name="title"/>. The Esc key calls <paramref name="onClose"/> (may be null: no key).
        /// <paramref name="footer"/>: add a footer row. <paramref name="back"/>: with a footer and a close action, a Boom
        /// Back button at the footer's left shows the Menu Back key and closes too (false: none, e.g. a dialog with its own
        /// Cancel); left-aligned footer content then starts at <see cref="FooterLeftStart"/>. <paramref name="onBack"/>:
        /// what Back does instead of closing (null = <paramref name="onClose"/>; e.g. a page back). Never null.
        /// </summary>
        public static UIWindow Add(Transform parent, string title, Vector2 size, Action onClose, bool footer, bool back = true,
                                   Action onBack = null)
        {
            var window = new UIWindow { Color = ColorPresetLibrary.Get(ColorPresetLibrary.PinkSlime) };
            var root = new GameObject("Window " + title, typeof(RectTransform));
            window.Root = (RectTransform)root.transform;
            window.Root.SetParent(parent, false);
            window.Root.sizeDelta = size;
            Place(window.Root, size, parent);

            window.Body = UISpriteImage.Add(window.Root, "Body", UISpriteLibrary.Window, window.Color);
            UIStretch.Fill(window.Body.rectTransform);
            UIOutline.Behind(window.Body, ColorPresetLibrary.Get(ColorPresetLibrary.White), UIOutline.WindowWidth);

            window.Title = AddTitle(window.Root, title);
            // [CHANGED] Content keeps Padding from everything around it: sides, header, footer (Mistress: 8 all round).
            float bottom = footer ? Padding + FooterHeight + Padding : Padding;
            window.Content = AddArea(window.Root, "Content", bottom, HeaderHeight + Padding);
            if (footer) window.Footer = AddFooter(window.Root);
            if (onClose != null) AddCloseKey(window.Root, onClose);
            // [CHANGED] 2026-12-03 (Mistress): the window's buttons pop in first, then tabs, then the body.
            if (window.Footer != null) UIStagger.MarkGroup(window.Footer.gameObject, UIStagger.GroupFrame);
            if (footer && back && onClose != null) window.Back = AddBackButton(window.Footer, onBack ?? onClose);

            UIDraggable.AddTo(root).StripHeight = HeaderHeight;
            return window;
        }

        /// <summary>
        /// [CHANGED] 2026-12-01 (Mistress: windows on the main menu open beside the button column, not over it): the
        /// leftmost x a new window's left edge may have, relative to the screen's centre in canvas units, or
        /// -infinity for none. Set by whoever reserves the left side (the main menu layout); null = none.
        /// </summary>
        public static Func<float> LeftLimit;

        // A centred window that would reach past the limit is moved right until its left edge sits on it. Dragging can
        // still move it anywhere.
        private static void KeepRightOfLimit(RectTransform root, float width)
        {
            float limit = LeftLimit != null ? LeftLimit() : float.NegativeInfinity;
            float left = root.anchoredPosition.x - width / 2f;
            if (left < limit) root.anchoredPosition = new Vector2(limit + width / 2f, root.anchoredPosition.y);
        }

        // ---- Placement ([CHANGED] 2026-12-04, Mistress: layers read as a stack) ------------------------------------------
        // Where a new window opens (its layer tells how it was opened):
        //  - beside the button that opened it, so the button stays in view ([CHANGED] 2026-12-04, Mistress: first
        //    choice): ScreenGap right of it if the window fits there, else left of it; centred on it vertically;
        //  - else, from another window: its left edge on that window's centre line, its top just under that window's
        //    header (where that window is now, dragged or not);
        //  - otherwise centred (kept right of LeftLimit).
        // Then kept on screen, ScreenGap from every edge, and above the language selector while it shows ([CHANGED]
        // 2026-12-04, Mistress: windows don't cover it); centred when it's bigger than the room. Dragging still moves it.
        // [SOURCE] Unity RectTransformUtility (screen space between the layers' canvases, all screen-space overlay).
        // [PERFORMANCE] A few corner conversions when a window opens. Nothing per frame.

        /// <summary>Gap between a window and the screen's edges, and between a main menu window and its button (Mistress).</summary>
        public const float ScreenGap = 24f;
        private static readonly Vector3[] Corners = new Vector3[4]; // reused

        private static void Place(RectTransform root, Vector2 size, Transform parent)
        {
            var content = parent as RectTransform;
            var layer = parent != null ? parent.GetComponentInParent<UIMenuLayer>() : null;
            Vector2? centre = null;
            try
            {
                if (layer != null && layer.Opener != null) centre = BesideButton(layer.Opener, content, size);
                if (centre == null && layer != null && layer.Parent != null) centre = UnderParent(layer.Parent, content, size);
            }
            catch (Exception e) { Main.Log.Warn("UIWindow: placing the window failed; centred: " + e.Message); }
            if (centre.HasValue) root.anchoredPosition = centre.Value;
            else KeepRightOfLimit(root, size.x);
            if (content != null) KeepOnScreen(root, size, content);
        }

        // Right of the button if the window fits there, else left of it; null when neither fits.
        private static Vector2? BesideButton(RectTransform button, RectTransform content, Vector2 size)
        {
            if (content == null) return null;
            button.GetWorldCorners(Corners);
            var right = ToLocal(content, (Corners[2] + Corners[3]) / 2f); // the button's right edge, at its middle
            var left = ToLocal(content, (Corners[0] + Corners[1]) / 2f);
            float edge = content.rect.width / 2f - ScreenGap;          // the furthest a window's side may reach
            float x = right.x + ScreenGap + size.x / 2f;
            if (x + size.x / 2f <= edge) return new Vector2(x, right.y);
            x = left.x - ScreenGap - size.x / 2f;
            if (x - size.x / 2f >= -edge) return new Vector2(x, left.y);
            return null;
        }

        private static Vector2? UnderParent(UIMenuLayer parentLayer, RectTransform content, Vector2 size)
        {
            var window = WindowOf(parentLayer);
            if (window == null || content == null) return null;
            window.GetWorldCorners(Corners);
            var topLeft = ToLocal(content, Corners[1]);
            var topRight = ToLocal(content, Corners[2]);
            float centreX = (topLeft.x + topRight.x) / 2f;
            float top = topLeft.y - HeaderHeight; // just under its header
            return new Vector2(centreX + size.x / 2f, top - size.y / 2f);
        }

        // A layer's window: its top part that drags (every UIWindow does), else its first part.
        private static RectTransform WindowOf(UIMenuLayer layer)
        {
            if (layer == null) return null;
            var content = layer.Content;
            for (int i = 0; i < content.childCount; i++)
                if (content.GetChild(i).GetComponent<UIDraggable>() != null) return (RectTransform)content.GetChild(i);
            return content.childCount > 0 ? content.GetChild(0) as RectTransform : null;
        }

        // A world point (any of our overlay canvases) in content's anchored space (from its centre).
        private static Vector2 ToLocal(RectTransform content, Vector3 world)
        {
            var screen = RectTransformUtility.WorldToScreenPoint(null, world);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(content, screen, null, out var local);
            return local - content.rect.center;
        }

        private static void KeepOnScreen(RectTransform root, Vector2 size, RectTransform content)
        {
            var area = content.rect.size;
            float bottom = -area.y / 2f + ScreenGap; // the lowest a window's bottom may go
            var avoid = AvoidBelow != null ? AvoidBelow() : null;
            if (avoid != null)
            {
                avoid.GetWorldCorners(Corners);
                bottom = Mathf.Max(bottom, ToLocal(content, Corners[1]).y + AvoidGap); // its top, plus the gap
            }
            float top = area.y / 2f - ScreenGap;
            root.anchoredPosition = new Vector2(Clamp(root.anchoredPosition.x, size.x, -area.x / 2f + ScreenGap, area.x / 2f - ScreenGap),
                                                Clamp(root.anchoredPosition.y, size.y, bottom, top));
        }

        // The centre kept so the window lies between low and high; centred between them when it doesn't fit.
        private static float Clamp(float centre, float length, float low, float high)
        {
            float min = low + length / 2f, max = high - length / 2f;
            return min > max ? (low + high) / 2f : Mathf.Clamp(centre, min, max);
        }

        /// <summary>
        /// [CHANGED] 2026-12-04 (Mistress: windows don't cover the language button): something new windows stay above
        /// (<see cref="AvoidGap"/> over its top), or null for nothing. Set by the language selector (null while hidden).
        /// </summary>
        public static Func<RectTransform> AvoidBelow;
        /// <summary>The gap between a window and what it stays above (Mistress: 8).</summary>
        public const float AvoidGap = 8f;

        private static TextMeshProUGUI AddTitle(RectTransform root, string title)
        {
            var label = UILabel.Add(root, title, TitleSize, UILabel.TextOnDark, TextAlignmentOptions.Center);
            label.fontStyle = FontStyles.Bold;
            var rect = label.rectTransform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 1f);
            rect.offsetMin = new Vector2(0f, -HeaderHeight);
            rect.offsetMax = new Vector2(0f, -TitleTopInset);
            return label;
        }

        // A padded area filling the body between bottom and top insets.
        private static RectTransform AddArea(RectTransform root, string name, float bottom, float top)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(root, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(Padding, bottom);
            rect.offsetMax = new Vector2(-Padding, -top);
            return rect;
        }

        private static RectTransform AddFooter(RectTransform root)
        {
            var rect = (RectTransform)new GameObject("Footer", typeof(RectTransform)).transform;
            rect.SetParent(root, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.offsetMin = new Vector2(Padding, Padding);
            rect.offsetMax = new Vector2(-Padding, Padding + FooterHeight);
            return rect;
        }

        // [CHANGED] 2026-12-02 (Mistress): Back, bottom left, Boom without cracks, the Menu Back key (Q) on its keycap.
        // The key itself is read by UILayerStack (it closes the top layer), so the button doesn't listen: it would close
        // a second window.
        // [SOURCE] UICapsuleButton + its shared keycap (was UIHoldButton's).
        // [PERFORMANCE] Built once per open; nothing per frame.
        private static Button AddBackButton(RectTransform footer, Action onClose)
        {
            var boom = ColorPresetLibrary.Get(ColorPresetLibrary.BoomSlime);
            var button = UICapsuleButton.Add(footer, CoreUITexts.CommonBack.Value, boom, new Vector2(BackWidth, 0f), onClose);
            UICapsuleButton.AddKey(button, boom, MenuKeyLibrary.Back, listen: false);
            var rect = (RectTransform)button.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            return button;
        }

        // ---- Header buttons ([CHANGED] 2026-12-04, Mistress: About / Manage DLC in the Options header) -------------------
        /// <summary>Header buttons' size: 48 tall in the 72 header, centred on the Esc key's line.</summary>
        public static readonly Vector2 HeaderButtonSize = new Vector2(160f, 48f);
        private const float HeaderButtonGap = 8f;
        private float _headerButtonsRight = CloseKeyInset; // where the next header button starts, from the left edge

        /// <summary>
        /// [CHANGED] 2026-12-04: adds a Pink capsule button at the header's left (left to right, mirroring the Esc key),
        /// text shrinking to fit. The title stays centred. Pops in with the window's frame (its Esc key and footer).
        /// Clicking it calls <paramref name="onClick"/>. Never null.
        /// </summary>
        public Button AddHeaderButton(string text, Action onClick)
        {
            var button = UICapsuleButton.Add(Root, text, ColorPresetLibrary.Get(ColorPresetLibrary.PinkSlime), HeaderButtonSize, onClick);
            var rect = (RectTransform)button.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.anchoredPosition = new Vector2(_headerButtonsRight, -(CloseKeyInset + UIKeycap.Height / 2f)); // the Esc key's line
            _headerButtonsRight += HeaderButtonSize.x + HeaderButtonGap;
            UIStagger.MarkGroup(button.gameObject, UIStagger.GroupFrame);
            return button;
        }

        private static void AddCloseKey(RectTransform root, Action onClose)
        {
            var key = UIKeycap.Add(root, CloseKeyLabel, ColorPresetLibrary.Get(ColorPresetLibrary.BoomSlime),
                                   UILabel.TextOnDark, onClose);
            var rect = key.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
            rect.anchoredPosition = new Vector2(-CloseKeyInset, -CloseKeyInset);
            UICracks.AddTo(key, onHover: true); // [CHANGED] 2026-11-29 (Mistress): Boom's cracks spread in on hover
            UIStagger.MarkGroup(key.gameObject, UIStagger.GroupFrame); // [CHANGED] 2026-12-03: with the footer, first
        }
    }
}
