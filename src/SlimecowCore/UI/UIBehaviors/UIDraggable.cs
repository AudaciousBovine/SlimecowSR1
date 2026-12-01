using UnityEngine;
using UnityEngine.EventSystems;

namespace Slimecow.Core.UI
{
    // Drag a part (a menu layer's window) by its top strip, kept fully on screen (Mistress: most menus are draggable).
    // Added only by parts that move (behaviors are mixed and matched per part, docs/plan.md).
    // [CHANGED] Restructure (2026-11-26): was KitDraggable; namespace SlimecowCore. The "back home on close" part is
    // gone: menu layers are destroyed on close, so each open starts where its menu places it. StripHeight 0 = drag
    // from anywhere. ClampInside comes along from Kit (shared: placed parts will use it too).
    // [SOURCE] Unity EventSystem drag interfaces; RectTransformUtility.ScreenPointToLocalPointInRectangle.
    // [PERFORMANCE] Only while dragging: one point conversion and a clamp per drag event. Nothing per frame.

    /// <summary>Lets a part be dragged by its top strip, clamped inside its parent.</summary>
    public sealed class UIDraggable : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        /// <summary>Default grab strip: a window's title area (the old kit's title strip).</summary>
        public const float DefaultStripHeight = 76f;

        /// <summary>Height of the grab strip from the part's top edge; 0 = the whole part.</summary>
        public float StripHeight = DefaultStripHeight;

        /// <summary>[CHANGED] Default share that may go off screen at the sides and bottom (Mistress, 2026-11-26: half).</summary>
        public const float DefaultOverhang = 0.5f;

        /// <summary>
        /// [CHANGED] Share of the part's width / height (0–1) that may go past the left, right and bottom edges. The top
        /// always stays on screen (so the grab strip can't be lost).
        /// </summary>
        public float Overhang = DefaultOverhang;

        private RectTransform _rect;
        private RectTransform _parent;
        private bool _dragging;
        private Vector2 _grabLocal;    // pointer in parent space at drag start
        private Vector2 _grabPosition; // part's position at drag start
        private static readonly Vector3[] Corners = new Vector3[4]; // reused

        /// <summary>Adds dragging to <paramref name="go"/> once (returns the existing one if present). Null-safe.</summary>
        public static UIDraggable AddTo(GameObject go)
        {
            if (go == null) return null;
            var drag = go.GetComponent<UIDraggable>();
            return drag != null ? drag : go.AddComponent<UIDraggable>();
        }

        private void Awake() => _rect = (RectTransform)transform;

        public void OnBeginDrag(PointerEventData e)
        {
            _parent = _rect.parent as RectTransform;
            _dragging = _parent != null && InStrip(e) && ToParent(e, out _grabLocal);
            if (_dragging) _grabPosition = _rect.anchoredPosition;
        }

        public void OnDrag(PointerEventData e)
        {
            if (!_dragging || !ToParent(e, out var now)) return;
            _rect.anchoredPosition = _grabPosition + (now - _grabLocal);
            ClampInside(_rect, Overhang);
        }

        public void OnEndDrag(PointerEventData e) => _dragging = false;

        private void OnDisable() => _dragging = false;

        /// <summary>
        /// Moves <paramref name="rect"/> back inside its parent (no-op without a RectTransform parent).
        /// <paramref name="overhang"/> (0–1, default 0 = fully inside) is the share of its width / height allowed past
        /// the left, right and bottom edges; the top edge always stays inside.
        /// </summary>
        public static void ClampInside(RectTransform rect, float overhang = 0f)
        {
            if (rect == null || !(rect.parent is RectTransform parent)) return;
            rect.GetWorldCorners(Corners);
            Vector2 min = parent.InverseTransformPoint(Corners[0]);
            Vector2 max = parent.InverseTransformPoint(Corners[2]);
            overhang = Mathf.Clamp01(overhang);
            float sides = (max.x - min.x) * overhang, below = (max.y - min.y) * overhang;
            var bounds = parent.rect;
            var shift = Vector2.zero;
            if (max.x > bounds.xMax + sides) shift.x = bounds.xMax + sides - max.x;
            if (min.x + shift.x < bounds.xMin - sides) shift.x = bounds.xMin - sides - min.x;
            if (max.y > bounds.yMax) shift.y = bounds.yMax - max.y;
            if (min.y + shift.y < bounds.yMin - below) shift.y = bounds.yMin - below - min.y;
            rect.anchoredPosition += shift;
        }

        private bool InStrip(PointerEventData e)
        {
            if (StripHeight <= 0f) return true;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_rect, e.pressPosition, e.pressEventCamera, out var local))
                return false;
            return local.y >= _rect.rect.yMax - StripHeight;
        }

        private bool ToParent(PointerEventData e, out Vector2 local) =>
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_parent, e.position, e.pressEventCamera, out local);
    }
}
