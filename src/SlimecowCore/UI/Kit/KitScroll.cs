using UnityEngine;
using UnityEngine.UI;

namespace SlimecowCore.UI.Kit
{
    // [CHANGED] Scrolling list for the UI kit: optional light-blue panel viewport, vertical content list, and the
    // game-style blue scrollbar (ScrollTrack + ScrollHandle sprites), permanent or shown only when content overflows.
    // [SOURCE] Standard Unity ScrollRect + Scrollbar; look like the game's Options → Input bindings list.
    // [PERFORMANCE] Unity's ScrollRect only works while the user scrolls; content lays out on change.

    /// <summary>A scroll list. Add children to <see cref="Content"/>; they stack vertically.</summary>
    public sealed class KitScroll
    {
        internal const float BarGap = 10f; // [CHANGED] internal: grids size their cells to the viewport

        public RectTransform Root { get; private set; }
        public RectTransform Content { get; private set; }
        public ScrollRect Scroll { get; private set; }

        /// <summary>Creates the list under parent; position <see cref="Root"/> afterwards.</summary>
        /// <param name="background">True: light-blue panel behind the content (rounded clip). False: transparent.</param>
        /// <param name="autoHideBar">True: scrollbar only appears when the content overflows.</param>
        /// <param name="padding">Content padding; null = default (16, 16, 12, 12).</param>
        /// <param name="device">[CHANGED] Device UI (Slimepedia): the game's blue scrollbar. Otherwise the system look.</param>
        public static KitScroll Create(Transform parent, bool background = true, bool autoHideBar = false, RectOffset padding = null,
                                       bool device = false)
        {
            var list = new KitScroll { Root = Kit.NewRect(parent, "ScrollList") };

            RectTransform view;
            if (background)
            {
                var panel = Kit.Panel(list.Root);
                panel.name = "Viewport";
                view = panel.rectTransform;
                view.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            }
            else
            {
                view = Kit.NewRect(list.Root, "Viewport");
                view.gameObject.AddComponent<RectMask2D>();
                // [CHANGED] Invisible hit area: without a raycast target, the wheel over headers or the gaps between
                // rows reached the panel behind instead of the ScrollRect ("sticky" scrolling).
                Kit.HitArea(view);
            }
            // With auto-hide, ScrollRect itself shrinks the viewport when the bar shows ("expand viewport" mode).
            Kit.Fill(view, 0f, 0f, autoHideBar ? 0f : UiStyle.ScrollbarWidth + BarGap, 0f);
            // [CHANGED] Top-left pivot: when the auto-hiding bar appears, ScrollRect shrinks the viewport's width around
            // its pivot; centred, the content moved right too (Mistress: more left padding on long Slimepedia entries).
            Vector2 min = view.offsetMin, max = view.offsetMax; // keep the edges: a pivot change alone would move it
            view.pivot = new Vector2(0f, 1f);
            view.offsetMin = min;
            view.offsetMax = max;

            var content = Kit.NewRect(view, "Content");
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = Vector2.zero;
            Kit.Column(content, 6f, padding ?? new RectOffset(16, 16, 12, 12));
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var bar = BuildScrollbar(list.Root, device);

            var scroll = list.Root.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = view;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30f;
            scroll.verticalScrollbar = bar;
            scroll.verticalScrollbarSpacing = BarGap;
            scroll.verticalScrollbarVisibility = autoHideBar
                ? ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport
                : ScrollRect.ScrollbarVisibility.Permanent;

            list.Content = content;
            list.Scroll = scroll;
            return list;
        }

        // [CHANGED] System look (Mistress, slime roles, as the slider): track row pink (white Slot sprite, exact colour),
        // handle Phosphor (what you grab) with its states and a bounce. Device: the game's blue, as before.
        private static Scrollbar BuildScrollbar(RectTransform root, bool device)
        {
            var track = device
                ? Kit.Picture(root, "Scrollbar", UiSprites.ScrollTrack, UiStyle.ScrollTrack, UiStyle.CornersCapsule / 1.5f)
                : Kit.Picture(root, "Scrollbar", UiSprites.Slot, UiStyle.SurfaceRow, UiStyle.CornersSliderFill);
            var tr = track.rectTransform;
            tr.anchorMin = new Vector2(1f, 0f);
            tr.anchorMax = new Vector2(1f, 1f);
            tr.pivot = new Vector2(1f, 0.5f);
            tr.offsetMin = new Vector2(-UiStyle.ScrollbarWidth, 0f);
            tr.offsetMax = Vector2.zero;

            var area = Kit.NewRect(track.transform, "Sliding Area");
            Kit.Fill(area, 4f, 4f, 4f, 4f);
            var handle = Kit.Picture(area, "Handle", UiSprites.ScrollHandle, device ? UiStyle.ScrollHandle : Color.white,
                                     UiStyle.CornersCapsule / 1.5f);
            handle.rectTransform.sizeDelta = Vector2.zero;

            var bar = track.gameObject.AddComponent<Scrollbar>();
            bar.handleRect = handle.rectTransform;
            bar.targetGraphic = handle;
            bar.direction = Scrollbar.Direction.BottomToTop;
            if (device) UiStyle.ApplyVanillaTransition(bar);
            else
            {
                UiStyle.ApplySlimeTransition(bar, SlimeColors.Phosphor);
                KitBounce.AddTo(handle.gameObject);
            }
            return bar;
        }
    }
}
