using InControl;
using UnityEngine;
using UnityEngine.UI;

namespace Slimecow.Core.UI
{
    // [CHANGED] 2026-12-01: new (Mistress: shared by the key slots and the settings legend). Mistress's two-layer mouse:
    // the mouse body (her pink hover shade) with the pressed button highlighted in white on top.
    // Moved out of UIKeySlot (its MouseLayer, tints and MouseIcon), so both use one drawing.
    // [SOURCE] UIKeySlot's own mouse layers (2026-11-29).
    // [PERFORMANCE] Two images, set once per Show. Nothing per frame.

    /// <summary>A mouse icon showing one highlighted button (or hidden).</summary>
    public sealed class UIMouseIcon
    {
        private static readonly Color BaseTint = new Color32(0xFF, 0x99, 0xAF, 0xFF); // Pink's hover shade (Mistress)
        private static readonly Color ButtonTint = Color.white;

        /// <summary>The icon's root (both layers fill it).</summary>
        public RectTransform Root { get; private set; }

        private Image _base, _button;

        /// <summary>
        /// Adds a hidden mouse icon under <paramref name="parent"/>, filling it minus <paramref name="padding"/> on every
        /// side (e.g. inside a key slot). Show a button with <see cref="Show"/>. Never null.
        /// </summary>
        public static UIMouseIcon AddFilling(Transform parent, float padding)
        {
            var icon = Create(parent);
            UIStretch.Fill(icon.Root, padding, padding, padding, padding);
            return icon;
        }

        /// <summary>
        /// Adds a mouse icon of <paramref name="size"/> under <paramref name="parent"/> (also its layout size, e.g. in a
        /// row), showing <paramref name="button"/>. Never null.
        /// </summary>
        public static UIMouseIcon AddSized(Transform parent, Vector2 size, Mouse button)
        {
            var icon = Create(parent);
            icon.Root.sizeDelta = size;
            var layout = icon.Root.gameObject.AddComponent<LayoutElement>();
            layout.minWidth = layout.preferredWidth = size.x;
            layout.minHeight = layout.preferredHeight = size.y;
            icon.Show(button);
            return icon;
        }

        private static UIMouseIcon Create(Transform parent)
        {
            var icon = new UIMouseIcon();
            icon.Root = (RectTransform)new GameObject("Mouse Icon", typeof(RectTransform)).transform;
            icon.Root.SetParent(parent, false);
            icon._base = Layer(icon.Root, "Mouse", BaseTint);
            icon._base.sprite = UISpriteLibrary.Get(UISpriteLibrary.MouseBase);
            icon._button = Layer(icon.Root, "Mouse Button", ButtonTint);
            icon.Hide();
            return icon;
        }

        private static Image Layer(Transform parent, string name, Color tint)
        {
            var image = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
            image.transform.SetParent(parent, false);
            image.color = tint;
            image.preserveAspect = true;
            image.raycastTarget = false;
            UIStretch.Fill(image.rectTransform, 0f, 0f, 0f, 0f);
            return image;
        }

        /// <summary>Shows the mouse with <paramref name="button"/> highlighted. Returns false (hidden) if there's no icon for it.</summary>
        public bool Show(Mouse button)
        {
            string sprite = SpriteFor(button);
            _button.sprite = sprite != null ? UISpriteLibrary.Get(sprite) : null;
            bool shown = _button.sprite != null;
            _base.enabled = shown;
            _button.enabled = shown;
            return shown;
        }

        /// <summary>Hides both layers.</summary>
        public void Hide()
        {
            _base.enabled = false;
            _button.enabled = false;
        }

        /// <summary>The library sprite highlighting <paramref name="button"/>, or null if there's none.</summary>
        public static string SpriteFor(Mouse button)
        {
            switch (button)
            {
                case Mouse.LeftButton: return UISpriteLibrary.MouseLeft;
                case Mouse.RightButton: return UISpriteLibrary.MouseRight;
                case Mouse.MiddleButton: return UISpriteLibrary.MouseMiddle;
                case Mouse.PositiveScrollWheel: return UISpriteLibrary.MouseScrollUp;
                case Mouse.NegativeScrollWheel: return UISpriteLibrary.MouseScrollDown;
                case Mouse.Button4: return UISpriteLibrary.MouseBack;
                case Mouse.Button5: return UISpriteLibrary.MouseForward;
                default: return null;
            }
        }
    }
}
