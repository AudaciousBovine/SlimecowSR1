using UnityEngine;
using UnityEngine.EventSystems;

namespace SlimecowCore.UI.Kit
{
    // [CHANGED] Draggable windows (Mistress): every kit window (Kit.Window) can be dragged by its title strip, and is
    // kept fully on screen. It goes back to where it was placed when it closes, so each open starts centred (or wherever
    // its opener puts it, e.g. the colour picker).
    // [SOURCE] Unity EventSystem drag interfaces; RectTransformUtility.ScreenPointToLocalPointInRectangle.
    // [PERFORMANCE] Only while dragging: one point conversion and a clamp per drag event. Nothing per frame.

    /// <summary>Lets a window be dragged by its top strip, clamped inside its parent. Added by <see cref="Kit.Window"/>.</summary>
    public sealed class KitDraggable : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        /// <summary>Height of the grab strip from the window's top edge (the title area).</summary>
        public float StripHeight = UiStyle.WindowTitleStrip;

        private RectTransform _rect;
        private RectTransform _parent;
        private bool _dragging;
        private bool _hasHome;
        private Vector2 _home;        // position before the first drag of this open
        private Vector2 _grabLocal;   // pointer in parent space at drag start
        private Vector2 _grabPosition; // window position at drag start

        private void Awake() => _rect = (RectTransform)transform;

        public void OnBeginDrag(PointerEventData e)
        {
            _parent = _rect.parent as RectTransform;
            _dragging = _parent != null && InStrip(e) && ToParent(e, out _grabLocal);
            if (!_dragging) return;
            if (!_hasHome) { _home = _rect.anchoredPosition; _hasHome = true; }
            _grabPosition = _rect.anchoredPosition;
        }

        public void OnDrag(PointerEventData e)
        {
            if (!_dragging || !ToParent(e, out var now)) return;
            _rect.anchoredPosition = _grabPosition + (now - _grabLocal);
            Kit.ClampInside(_rect);
        }

        public void OnEndDrag(PointerEventData e) => _dragging = false;

        // Back to where it was placed, so the next open starts there (cached windows are hidden, not destroyed).
        private void OnDisable()
        {
            _dragging = false;
            if (_hasHome && _rect != null) _rect.anchoredPosition = _home;
            _hasHome = false;
        }

        private bool InStrip(PointerEventData e)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_rect, e.pressPosition, e.pressEventCamera, out var local))
                return false;
            return local.y >= _rect.rect.yMax - StripHeight;
        }

        private bool ToParent(PointerEventData e, out Vector2 local) =>
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_parent, e.position, e.pressEventCamera, out local);
    }
}
