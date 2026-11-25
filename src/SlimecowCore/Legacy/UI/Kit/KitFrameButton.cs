using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SlimecowCore.UI.Kit
{
    // [CHANGED] An icon button drawn with a frame sprite whose sprite AND colour change per state (Mistress: Slimepedia
    // tabs and filter chips; reusable, e.g. later save icons): normal / hover / pressed, and "selected" (shown like
    // pressed, e.g. the open tab). Reports left and right clicks (filter chips cycle their mode with both).
    // Bounces (KitBounce) and can carry a tooltip.
    // [SOURCE] Unity EventSystem pointer events (OnPointerClick reports the mouse button); kit sprites.
    // [PERFORMANCE] A sprite / colour swap on pointer events only. Nothing per frame (besides KitBounce while moving).

    /// <summary>Icon button with per-state frame looks. Create with <see cref="Create"/>.</summary>
    public sealed class KitFrameButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler,
        IPointerUpHandler, IPointerClickHandler
    {
        /// <summary>One state's look: a kit sprite name and its tint.</summary>
        public struct Look
        {
            public string Sprite;
            public Color Color;
            public Look(string sprite, Color color) { Sprite = sprite; Color = color; }
        }

        /// <summary>Raised on a click with the mouse button used (left / right / middle).</summary>
        public event Action<PointerEventData.InputButton> Clicked;

        private Image _frame;
        private Image _icon;
        private Look _normal, _hover, _pressed;
        private float _corners;
        private bool _over, _down, _selected;

        /// <summary>
        /// Builds a square button of <paramref name="size"/> with <paramref name="icon"/> (a Sprite, may be null) inset by
        /// <paramref name="iconInset"/>. <paramref name="corners"/>: the frame's pixels-per-unit multiplier (bigger =
        /// smaller corners, for small buttons). <paramref name="tooltip"/> may be null.
        /// </summary>
        public static KitFrameButton Create(Transform parent, string name, Sprite icon, Vector2 size, Look normal,
                                            Look hover, Look pressed, float corners, float iconInset, string tooltip)
        {
            var frame = Kit.Picture(parent, name, normal.Sprite, normal.Color, corners);
            frame.raycastTarget = true;
            Kit.Layout(frame, size.x, size.y).minWidth = size.x;
            var button = frame.gameObject.AddComponent<KitFrameButton>();
            button._frame = frame;
            button._normal = normal;
            button._hover = hover;
            button._pressed = pressed;
            button._corners = corners;

            var image = Kit.NewRect(frame.transform, "Icon").gameObject.AddComponent<Image>();
            image.raycastTarget = false;
            image.preserveAspect = true;
            Kit.Fill(image.rectTransform, iconInset, iconInset, iconInset, iconInset);
            button._icon = image;
            button.SetIcon(icon);

            if (!string.IsNullOrEmpty(tooltip)) Kit.AddTooltip(frame.gameObject, tooltip, onHover: true, onSelect: false);
            KitBounce.AddTo(frame.gameObject);
            return button;
        }

        /// <summary>Shown like pressed while true (e.g. the open tab).</summary>
        public bool Selected
        {
            get => _selected;
            set { _selected = value; Refresh(); }
        }

        /// <summary>Changes the resting look (e.g. a filter chip's mode colour).</summary>
        public void SetNormal(Look normal)
        {
            _normal = normal;
            Refresh();
        }

        /// <summary>Changes the icon (null hides it).</summary>
        public void SetIcon(Sprite icon)
        {
            _icon.sprite = icon;
            _icon.enabled = icon != null;
        }

        public void OnPointerEnter(PointerEventData e) { _over = true; Refresh(); }
        public void OnPointerExit(PointerEventData e) { _over = false; _down = false; Refresh(); }
        public void OnPointerDown(PointerEventData e) { _down = true; Refresh(); }
        public void OnPointerUp(PointerEventData e) { _down = false; Refresh(); }

        public void OnPointerClick(PointerEventData e)
        {
            try { Clicked?.Invoke(e.button); }
            catch (Exception ex) { Main.Log.Error($"KitFrameButton '{name}': click handler failed: {ex}"); }
        }

        private void OnDisable() { _over = _down = false; Refresh(); }

        private void Refresh()
        {
            if (_frame == null) return;
            var look = _down || _selected ? _pressed : _over ? _hover : _normal;
            Kit.SetSprite(_frame, look.Sprite, look.Color, _corners);
        }
    }
}
