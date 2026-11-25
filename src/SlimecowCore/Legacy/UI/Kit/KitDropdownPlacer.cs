using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SlimecowCore.UI.Kit
{
    // [CHANGED] Places a dropdown's open list (Mistress): the rule for every kit dropdown.
    // - The list is moved onto the root canvas, so scroll areas / windows don't clip it (it may stick out of a window).
    // - It opens downward when its full height fits below (the kit list is at most 5 rows tall, fewer when there are
    //   fewer options), otherwise upward when there's more room above.
    // - The dropdown's tooltip is hidden while the list is open.
    // Runs after TMP_Dropdown on the same object: the event system calls handlers in component order, and this is
    // always added after the dropdown, so the list (TMP's "Dropdown List", made in Show) already exists.
    // [SOURCE] TMP_Dropdown (Show creates "Dropdown List" from the template under the template's parent, with its own
    //          sorting canvas); Unity EventSystem (IPointerClickHandler / ISubmitHandler on the same GameObject).
    // [PERFORMANCE] Only when a list opens: one Find and a few rect conversions. Nothing per frame.

    /// <summary>Repositions a TMP_Dropdown's list when it opens (unclipped, down or up). Added by the kit.</summary>
    public sealed class KitDropdownPlacer : MonoBehaviour, IPointerClickHandler, ISubmitHandler
    {
        private const string ListName = "Dropdown List"; // TMP_Dropdown's name for the open list
        private const float Gap = 4f;                    // between the dropdown and its list (as the template's offset)

        private static readonly Vector3[] Corners = new Vector3[4]; // reused

        private TMP_Dropdown _dropdown;

        /// <summary>Adds the placer to <paramref name="dropdown"/> once (no-op if it has one).</summary>
        public static void AddTo(TMP_Dropdown dropdown)
        {
            if (dropdown.GetComponent<KitDropdownPlacer>() == null) dropdown.gameObject.AddComponent<KitDropdownPlacer>();
        }

        private void Awake() => _dropdown = GetComponent<TMP_Dropdown>();

        public void OnPointerClick(PointerEventData e) => Place();
        public void OnSubmit(BaseEventData e) => Place();

        private void Place()
        {
            try
            {
                if (_dropdown == null || _dropdown.template == null) return;
                var list = _dropdown.template.parent.Find(ListName) as RectTransform;
                if (list == null) return; // not opened (or already placed)
                var canvas = _dropdown.GetComponentInParent<Canvas>();
                if (canvas == null) return;
                var root = (RectTransform)canvas.rootCanvas.transform;

                KitTooltip.For(transform)?.Hide();
                MoveToRoot(list, root);
                FixHeight(list, _dropdown.template, root);
                PlaceVertically(list, root);
            }
            catch (System.Exception ex) { Main.Log.Error("KitDropdownPlacer: placing the list failed: " + ex); }
        }

        // Onto the root canvas with the same on-screen rect, anchored at its centre (no stretching from the old parent).
        private static void MoveToRoot(RectTransform list, RectTransform root)
        {
            var rect = RectIn(list, root);
            list.SetParent(root, false);
            list.localScale = Vector3.one;
            list.anchorMin = list.anchorMax = new Vector2(0.5f, 0.5f);
            list.pivot = new Vector2(0.5f, 0.5f);
            list.sizeDelta = rect.size;
            list.anchoredPosition = rect.center - root.rect.center;
        }

        // [CHANGED] TMP shrinks a short list to its rows' height as if the viewport filled the list; the kit's viewport
        // is inset, so the last row was cut off (Mistress's test). Add the insets back, never above the template's
        // height (5 rows). [SOURCE] TMP_Dropdown.Show: extraSpace = list height − content height.
        private static void FixHeight(RectTransform list, RectTransform template, RectTransform root)
        {
            var scroll = list.GetComponent<UnityEngine.UI.ScrollRect>();
            if (scroll == null || scroll.viewport == null || scroll.content == null) return;
            float insets = list.rect.height - scroll.viewport.rect.height;
            float needed = scroll.content.rect.height + insets;
            float height = Mathf.Min(RectIn(template, root).height, needed); // in root units (windows may be scaled)
            if (height > list.sizeDelta.y) list.sizeDelta = new Vector2(list.sizeDelta.x, height);
        }

        private void PlaceVertically(RectTransform list, RectTransform root)
        {
            var own = RectIn((RectTransform)transform, root);
            var bounds = root.rect;
            float height = list.sizeDelta.y;
            float below = own.yMin - Gap - bounds.yMin;
            float above = bounds.yMax - (own.yMax + Gap);
            bool up = below < height && above > below;
            float centreY = up ? own.yMax + Gap + height / 2f : own.yMin - Gap - height / 2f;
            list.anchoredPosition = new Vector2(own.center.x, centreY) - bounds.center;
        }

        // A rect's on-screen area in another rect's local space.
        private static Rect RectIn(RectTransform rect, RectTransform space)
        {
            rect.GetWorldCorners(Corners);
            Vector2 min = space.InverseTransformPoint(Corners[0]);
            Vector2 max = space.InverseTransformPoint(Corners[2]);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }
    }
}
