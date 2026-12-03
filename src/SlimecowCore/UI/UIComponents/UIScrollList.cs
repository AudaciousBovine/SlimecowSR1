using UnityEngine;
using UnityEngine.UI;
using Slimecow.Core.SettingsData;

namespace Slimecow.Core.UI
{
    // A vertical scrolling list (Mistress's slime roles): an optional panel-shade background that clips the rows, a
    // column of rows that grows with them, and a scrollbar: track in the row shade, handle in Phosphor (what you grab)
    // with its hover / press shades and a bounce. The bar is always there, or only while the rows overflow.
    // [CHANGED] Restructure (2026-11-26): was KitScroll; namespace SlimecowCore; colours from UIColorShades + the
    // colour library; the device (Slimepedia blue) variant comes back with the Slimepedia. Sizes to be fine-tuned with
    // Mistress. The column layout and hit area are private here until a second piece needs them.
    // [SOURCE] Standard Unity ScrollRect + Scrollbar; the game's Options → Input list for the look.
    // [PERFORMANCE] ScrollRect only works while scrolling; the column lays out when rows change. Nothing per frame.

    /// <summary>A scroll list. Build with <see cref="Add"/>, position <see cref="Root"/>, add rows to <see cref="Content"/>.</summary>
    public sealed class UIScrollList
    {
        /// <summary>Scrollbar width.</summary>
        public const float BarWidth = 24f; // [CHANGED] Mistress, 2026-11-26 (was 30)
        /// <summary>Gap between the rows and the bar.</summary>
        public const float BarGap = 8f;    // [CHANGED] Mistress, 2026-11-26: like the window's edge padding (was 10)
        /// <summary>Gap between rows.</summary>
        public const float RowSpacing = 6f;
        private const float HandleInset = 4f;           // handle's gap inside the track
        private const float SlotCornerPixels = 28f;      // the slot sprite's corner border
        private const float HandleCornerPixels = 39f;    // the scroll handle sprite's corner border
        private const float ScrollSpeed = 30f;
        // [CHANGED] Mistress, 2026-11-26: 8 all round (was 16 / 12). RectOffset: left, right, top, bottom.
        private static readonly RectOffset DefaultPadding = new RectOffset(8, 8, 8, 8);

        /// <summary>The list's root (stretch it into its area).</summary>
        public RectTransform Root { get; private set; }
        /// <summary>Where rows go; they stack top to bottom and fill the width.</summary>
        public RectTransform Content { get; private set; }
        /// <summary>The Unity scroll rect (e.g. to jump to the top: verticalNormalizedPosition = 1).</summary>
        public ScrollRect Scroll { get; private set; }

        /// <summary>
        /// Builds a list under <paramref name="parent"/>. <paramref name="background"/>: draw the panel shade of
        /// <paramref name="windowColor"/> behind the rows (else transparent). <paramref name="autoHideBar"/>: the bar
        /// only shows while the rows overflow. <paramref name="padding"/>: around the rows (null = 8). Never null.
        /// </summary>
        public static UIScrollList Add(Transform parent, Color windowColor, bool background = true, bool autoHideBar = false,
                                       RectOffset padding = null)
        {
            var list = new UIScrollList { Root = NewRect(parent, "ScrollList") };
            var view = AddViewport(list.Root, windowColor, background, autoHideBar);
            list.Content = AddContent(view, padding ?? DefaultPadding);

            var scroll = list.Root.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = view;
            scroll.content = list.Content;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = ScrollSpeed;
            scroll.verticalScrollbar = AddScrollbar(list.Root);
            scroll.verticalScrollbarSpacing = BarGap;
            scroll.verticalScrollbarVisibility = autoHideBar
                ? ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport
                : ScrollRect.ScrollbarVisibility.Permanent;
            scroll.onValueChanged.AddListener(_ => UIBounce.ReleaseHidden()); // [CHANGED] 2026-12-02: no lifted part escapes
            list.Scroll = scroll;
            return list;
        }

        private static RectTransform AddViewport(RectTransform root, Color windowColor, bool background, bool autoHideBar)
        {
            RectTransform view;
            if (background)
            {
                var panel = UISpriteImage.Add(root, "Viewport", UISpriteLibrary.Panel, UIColorShades.Panel(windowColor));
                panel.gameObject.AddComponent<Mask>().showMaskGraphic = true; // clips to the rounded shape
                view = panel.rectTransform;
            }
            else
            {
                view = NewRect(root, "Viewport");
                view.gameObject.AddComponent<RectMask2D>();
                HitArea(view); // without it the wheel over gaps between rows reached the window behind
            }
            // With auto-hide, ScrollRect itself narrows the viewport while the bar shows.
            UIStretch.Fill(view, 0f, 0f, autoHideBar ? 0f : BarWidth + BarGap, 0f);
            // Top-left pivot: when the auto-hiding bar appears, the viewport shrinks around its pivot (centred, the
            // rows moved right too). Keep the edges while changing it.
            Vector2 min = view.offsetMin, max = view.offsetMax;
            view.pivot = new Vector2(0f, 1f);
            view.offsetMin = min;
            view.offsetMax = max;
            return view;
        }

        private static RectTransform AddContent(RectTransform view, RectOffset padding)
        {
            var content = NewRect(view, "Content");
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = Vector2.one;
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = Vector2.zero;

            var column = content.gameObject.AddComponent<VerticalLayoutGroup>();
            column.childControlWidth = true;
            column.childControlHeight = true;
            column.childForceExpandWidth = true;
            column.childForceExpandHeight = false;
            column.spacing = RowSpacing;
            column.padding = padding;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            return content;
        }

        // Track: the slot shape in Phosphor's row shade ([CHANGED] Mistress, 2026-11-26; was the window's), round-ended.
        // Handle: Phosphor with its states and a bounce. [CHANGED] 2026-12-02: internal, the dropdown list uses it too
        // (placed along the right edge of root; the caller may move it).
        internal static Scrollbar AddScrollbar(RectTransform root)
        {
            var phosphor = ColorPresetLibrary.Get(ColorPresetLibrary.PhosphorSlime);
            var track = UISpriteImage.Add(root, "Scrollbar", UISpriteLibrary.Slot, UIColorShades.Row(phosphor),
                                          SlotCornerPixels / (BarWidth / 2f));
            var tr = track.rectTransform;
            tr.anchorMin = new Vector2(1f, 0f);
            tr.anchorMax = Vector2.one;
            tr.pivot = new Vector2(1f, 0.5f);
            tr.offsetMin = new Vector2(-BarWidth, 0f);
            tr.offsetMax = Vector2.zero;

            var area = NewRect(track.transform, "Sliding Area");
            UIStretch.Fill(area, HandleInset, HandleInset, HandleInset, HandleInset);
            float handleWidth = BarWidth - 2f * HandleInset;
            var handle = UISpriteImage.Add(area, "Handle", UISpriteLibrary.ScrollHandle, Color.white,
                                           HandleCornerPixels / (handleWidth / 2f));
            handle.rectTransform.sizeDelta = Vector2.zero;

            var bar = track.gameObject.AddComponent<Scrollbar>();
            bar.handleRect = handle.rectTransform;
            bar.targetGraphic = handle;
            bar.direction = Scrollbar.Direction.BottomToTop;
            UIColorShades.ApplyStates(bar, phosphor);
            UIBounce.AddTo(handle.gameObject);
            return bar;
        }

        private static RectTransform NewRect(Transform parent, string name)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            return rect;
        }

        // An invisible full-size hit area (not drawn: transparent meshes are culled).
        private static void HitArea(Component c)
        {
            var image = c.GetComponent<Image>() ?? c.gameObject.AddComponent<Image>();
            image.color = Color.clear;
            image.raycastTarget = true;
            image.canvasRenderer.cullTransparentMesh = true;
        }
    }
}
