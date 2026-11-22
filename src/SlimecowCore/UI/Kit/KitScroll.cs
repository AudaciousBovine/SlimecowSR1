using UnityEngine;
using UnityEngine.UI;

namespace SlimecowCore.UI.Kit
{
    // [CHANGED] Scrolling list for the UI kit: light-blue panel viewport, vertical content list, and the game-style
    // blue scrollbar (ScrollTrack + ScrollHandle sprites).
    // [SOURCE] Standard Unity ScrollRect + Scrollbar; look like the game's Options → Input bindings list.
    // [PERFORMANCE] Unity's ScrollRect only works while the user scrolls; content lays out on change.

    /// <summary>A scroll list. Add children to <see cref="Content"/>; they stack vertically.</summary>
    public sealed class KitScroll
    {
        public RectTransform Root { get; private set; }
        public RectTransform Content { get; private set; }
        public ScrollRect Scroll { get; private set; }

        /// <summary>Creates the list under parent; position <see cref="Root"/> afterwards.</summary>
        public static KitScroll Create(Transform parent)
        {
            var list = new KitScroll { Root = Kit.NewRect(parent, "ScrollList") };

            var view = Kit.Panel(list.Root);
            view.name = "Viewport";
            Kit.Fill(view.rectTransform, 0f, 0f, UiStyle.ScrollbarWidth + 10f, 0f);
            view.gameObject.AddComponent<Mask>().showMaskGraphic = true;

            var content = Kit.NewRect(view.transform, "Content");
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = Vector2.zero;
            Kit.Column(content, 6f, new RectOffset(16, 16, 12, 12));
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var bar = BuildScrollbar(list.Root);

            var scroll = list.Root.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = view.rectTransform;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30f;
            scroll.verticalScrollbar = bar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;

            list.Content = content;
            list.Scroll = scroll;
            return list;
        }

        private static Scrollbar BuildScrollbar(RectTransform root)
        {
            var track = Kit.Picture(root, "Scrollbar", UiSprites.ScrollTrack, UiStyle.ScrollTrack, UiStyle.CornersCapsule / 1.5f);
            var tr = track.rectTransform;
            tr.anchorMin = new Vector2(1f, 0f);
            tr.anchorMax = new Vector2(1f, 1f);
            tr.pivot = new Vector2(1f, 0.5f);
            tr.offsetMin = new Vector2(-UiStyle.ScrollbarWidth, 0f);
            tr.offsetMax = Vector2.zero;

            var area = Kit.NewRect(track.transform, "Sliding Area");
            Kit.Fill(area, 4f, 4f, 4f, 4f);
            var handle = Kit.Picture(area, "Handle", UiSprites.ScrollHandle, UiStyle.ScrollHandle, UiStyle.CornersCapsule / 1.5f);
            handle.rectTransform.sizeDelta = Vector2.zero;

            var bar = track.gameObject.AddComponent<Scrollbar>();
            bar.handleRect = handle.rectTransform;
            bar.targetGraphic = handle;
            bar.direction = Scrollbar.Direction.BottomToTop;
            UiStyle.ApplyVanillaTransition(bar);
            return bar;
        }
    }
}
