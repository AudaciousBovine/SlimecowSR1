using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SlimecowCore.UI.Kit
{
    // [CHANGED] Basic UI kit pieces built from bundled sprites + UiStyle: rects, images, labels, window frame,
    // panel, slot, capsule button, tab. Replaces cloning the game's controls (no stylers / XlateText / old listeners).
    // [SOURCE] Standard Unity UI (Image sliced, Button, Toggle) and TextMeshPro; look values from UiStyle.
    // [PERFORMANCE] Created once per window / page. Hover and press use Unity's ColorTint transition (no scripts).

    /// <summary>Factory for basic kit elements. All return the created component; none can return null.</summary>
    public static class Kit
    {
        // ---- Primitives ------------------------------------------------------------------------------------------

        /// <summary>An empty RectTransform child.</summary>
        public static RectTransform NewRect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        /// <summary>A sliced (or simple, for icons) image from a bundled sprite, tinted.</summary>
        public static Image Picture(Transform parent, string name, string sprite, Color tint, float corners = UiStyle.CornersLarge)
        {
            var image = NewRect(parent, name).gameObject.AddComponent<Image>();
            SetSprite(image, sprite, tint, corners);
            return image;
        }

        /// <summary>Applies a bundled sprite to an existing image (sliced if the sprite has borders).</summary>
        public static void SetSprite(Image image, string sprite, Color tint, float corners = UiStyle.CornersLarge)
        {
            var s = UiSprites.Get(sprite);
            image.sprite = s;
            image.color = tint;
            bool sliced = s != null && s.border != Vector4.zero;
            image.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            image.preserveAspect = !sliced;
            image.pixelsPerUnitMultiplier = corners;
        }

        /// <summary>A text label in the game font.</summary>
        public static TextMeshProUGUI Label(Transform parent, string text, float size = UiStyle.BodySize,
                                            Color? color = null, TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft)
        {
            var label = NewRect(parent, "Label").gameObject.AddComponent<TextMeshProUGUI>();
            var font = GameFonts.Get(UiStyle.FontName);
            if (font != null) label.font = font;
            label.text = text;
            label.fontSize = size;
            label.color = color ?? UiStyle.TextDark;
            label.alignment = align;
            label.enableWordWrapping = false;
            label.raycastTarget = false;
            return label;
        }

        // ---- Containers ------------------------------------------------------------------------------------------

        /// <summary>A window frame (blue, raised rim) with a centred title; sized and centred on the parent.</summary>
        public static RectTransform Window(Transform parent, string title, Vector2 size)
        {
            var frame = Picture(parent, "Window", UiSprites.Window, UiStyle.WindowBlue);
            var rect = frame.rectTransform;
            rect.sizeDelta = size;
            frame.raycastTarget = true; // blocks clicks to whatever is behind the window

            var label = Label(rect, title, UiStyle.TitleSize, UiStyle.TextDark, TextAlignmentOptions.Center);
            label.fontStyle = FontStyles.Bold;
            var lr = label.rectTransform;
            lr.anchorMin = new Vector2(0f, 1f);
            lr.anchorMax = new Vector2(1f, 1f);
            lr.pivot = new Vector2(0.5f, 1f);
            lr.offsetMin = new Vector2(0f, -UiStyle.WindowTitleStrip);
            lr.offsetMax = new Vector2(0f, -12f);
            frame.gameObject.AddComponent<KitDraggable>(); // [CHANGED] drag by the title strip (Mistress)
            return rect;
        }

        /// <summary>A content panel (light blue).</summary>
        public static Image Panel(Transform parent, Color? tint = null) =>
            Picture(parent, "Panel", UiSprites.Panel, tint ?? UiStyle.PanelBlue);

        /// <summary>A slot / card (innermost level).</summary>
        public static Image Slot(Transform parent, Color? tint = null) =>
            Picture(parent, "Slot", UiSprites.Slot, tint ?? UiStyle.SlotTint, UiStyle.CornersSmall);

        // ---- Buttons ---------------------------------------------------------------------------------------------

        /// <summary>A capsule button with a label; vanilla hover / press colours.</summary>
        public static Button CapsuleButton(Transform parent, string text, Color tint, Color textColor, Action onClick,
                                    float size = UiStyle.BodySize)
        {
            var image = Picture(parent, "Button " + text, UiSprites.Capsule, tint, UiStyle.CornersCapsule);
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            UiStyle.ApplyVanillaTransition(button);
            if (onClick != null) button.onClick.AddListener(() => onClick());

            var label = Label(image.transform, text, size, textColor, TextAlignmentOptions.Center);
            Fill(label.rectTransform, 0f, CapsuleLipOffset(), 0f, 0f);
            return button;
        }

        /// <summary>
        /// [CHANGED] An icon-only button (e.g. the undo arrow for Reset); vanilla hover / press darkening.
        /// The icon keeps its own colours unless <paramref name="tint"/> is given.
        /// </summary>
        public static Button IconButton(Transform parent, string sprite, Action onClick, Vector2 size, Color? tint = null)
        {
            var icon = Picture(parent, "IconButton " + sprite, sprite, tint ?? Color.white);
            Layout(icon, size.x, size.y);
            var button = icon.gameObject.AddComponent<Button>();
            button.targetGraphic = icon;
            UiStyle.ApplyVanillaTransition(button);
            if (onClick != null) button.onClick.AddListener(() => onClick());
            return button;
        }

        /// <summary>
        /// A tab (system UI): capsule toggle in the Phosphor slime's colours (regular / highlighted / pressed /
        /// disabled). The selected tab shows the Phosphor core behind its label: a grey ring and a yellow core in the
        /// capsule's own shape, as wide as the text.
        /// </summary>
        public static Toggle Tab(Transform parent, string text, ToggleGroup group)
        {
            // [CHANGED] Phosphor colours (Mistress, slime roles): white sprite, the colour block tints it.
            var image = Picture(parent, "Tab " + text, UiSprites.Capsule, Color.white, UiStyle.CornersCapsule);
            var toggle = image.gameObject.AddComponent<Toggle>();
            toggle.targetGraphic = image;
            UiStyle.ApplySlimeTransition(toggle, SlimeColors.Phosphor);
            toggle.group = group;
            toggle.isOn = false;

            var label = Label(image.transform, text, UiStyle.BodySize, UiStyle.TextLight, TextAlignmentOptions.Center);
            Fill(label.rectTransform, 0f, CapsuleLipOffset(), 0f, 0f);
            PhosphorCore.AddTo(toggle, label);
            return toggle;
        }

        // [CHANGED] The selected look of Phosphor elements (Mistress, 2026-11-24): the Phosphor slime's face faked with
        // the element's own shape, inset twice, flat: blue body (the toggle's colours), grey ring (Glow outer), yellow
        // core (Glow middle), as wide as the label + padding and centred; dark text on the core, light text otherwise.
        // [SOURCE] Mistress's design (glow textures tried and dropped in favour of this).
        // [PERFORMANCE] Two images per tab; work only when the toggle changes or the tab is resized. Nothing per frame.
        private sealed class PhosphorCore : MonoBehaviour
        {
            private const float RingInset = 8f, CoreInset = 14f; // from the tab's edges (top / bottom)
            private const float CoreTextPadding = 14f;           // yellow core beyond the text, each side

            private Toggle _toggle;
            private Image _ring, _core;
            private TextMeshProUGUI _label;

            internal static void AddTo(Toggle toggle, TextMeshProUGUI label)
            {
                var core = toggle.gameObject.AddComponent<PhosphorCore>();
                core._toggle = toggle;
                core._label = label;
                core._ring = core.Layer("Phosphor Ring", RingInset, UiStyle.PhosphorGlowOuter);
                core._core = core.Layer("Phosphor Core", CoreInset, UiStyle.PhosphorGlowMiddle);
                label.transform.SetAsLastSibling(); // text above the core
                toggle.onValueChanged.AddListener(_ => core.Apply());
                core.Apply();
            }

            private Image Layer(string name, float inset, Color tint)
            {
                var image = Picture(transform, name, UiSprites.Capsule, tint, UiStyle.CornersCapsule);
                image.raycastTarget = false;
                Fill(image.rectTransform, inset, CapsuleLipOffset() + inset, inset, inset);
                image.enabled = false;
                return image;
            }

            private void Apply()
            {
                bool on = _toggle != null && _toggle.isOn;
                _ring.enabled = _core.enabled = on;
                _label.color = on ? UiStyle.TextDark : UiStyle.TextLight;
                if (on) FitToText();
            }

            // As wide as the label (+ padding), never wider than the tab; the ring hugs the core.
            private void FitToText()
            {
                float tab = ((RectTransform)transform).rect.width;
                float core = _label.GetPreferredValues(_label.text).x + CoreTextPadding * 2f;
                if (tab > CoreInset * 2f) core = Mathf.Min(core, tab - CoreInset * 2f); // not laid out yet: text only
                Centre(_core.rectTransform, core);
                Centre(_ring.rectTransform, core + (CoreInset - RingInset) * 2f);
            }

            // Refit once layout gives the tab its real size (only while the core shows).
            private void OnRectTransformDimensionsChange()
            {
                if (_core != null && _core.enabled) FitToText();
            }

            private static void Centre(RectTransform rect, float width)
            {
                rect.anchorMin = new Vector2(0.5f, rect.anchorMin.y);
                rect.anchorMax = new Vector2(0.5f, rect.anchorMax.y);
                rect.offsetMin = new Vector2(-width * 0.5f, rect.offsetMin.y);
                rect.offsetMax = new Vector2(width * 0.5f, rect.offsetMax.y);
            }
        }

        // ---- Tooltips --------------------------------------------------------------------------------------------

        /// <summary>
        /// [CHANGED] Adds a tooltip to an element. <paramref name="onHover"/>: mouse hover (the element or any of its
        /// raycast-able children). <paramref name="onSelect"/>: keyboard / gamepad selection (for selectables).
        /// Empty text adds nothing.
        /// </summary>
        public static void AddTooltip(GameObject go, string text, bool onHover = true, bool onSelect = true)
        {
            if (go == null || string.IsNullOrEmpty(text)) return;
            var trigger = go.AddComponent<KitTooltipTrigger>();
            trigger.Text = text;
            trigger.ShowOnHover = onHover;
            trigger.ShowOnSelect = onSelect;
        }

        /// <summary>An invisible full-size hit area, so a whole container reacts to the mouse (e.g. a row's gaps).</summary>
        public static void HitArea(Component c)
        {
            var image = c.GetComponent<Image>() ?? c.gameObject.AddComponent<Image>();
            image.color = Color.clear;
            image.raycastTarget = true;
            // [PERFORMANCE] Fully transparent, so skip drawing it (it only needs to catch the mouse).
            image.canvasRenderer.cullTransparentMesh = true;
        }

        // ---- Layout helpers --------------------------------------------------------------------------------------

        /// <summary>Stretches to the parent with edge insets (left, bottom, right, top; positive = inward).</summary>
        public static void Fill(RectTransform rect, float left, float bottom, float right, float top)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
        }

        private static readonly Vector3[] ClampCorners = new Vector3[4]; // reused

        /// <summary>
        /// [CHANGED] Moves <paramref name="rect"/> (by its anchored position) so it lies fully inside its parent rect;
        /// when it's larger than the parent, its left / bottom edge wins. No-op without a RectTransform parent.
        /// Used by dragged windows and placed menu parts, so nothing can be moved off screen.
        /// </summary>
        public static void ClampInside(RectTransform rect)
        {
            if (!(rect.parent is RectTransform parent)) return;
            rect.GetWorldCorners(ClampCorners);
            Vector2 min = parent.InverseTransformPoint(ClampCorners[0]);
            Vector2 max = parent.InverseTransformPoint(ClampCorners[2]);
            ShiftInside(rect, parent, min, max);
        }

        /// <summary>
        /// [CHANGED] Like <see cref="ClampInside(RectTransform)"/>, but only the <paramref name="visible"/> parts (e.g.
        /// the buttons inside a layout panel) must stay inside, so the panel's empty padding may go past the edge
        /// (Mistress: the menu could not reach the screen edge). Falls back to the whole rect when the list is empty.
        /// </summary>
        public static void ClampInside(RectTransform rect, List<RectTransform> visible)
        {
            if (!(rect.parent is RectTransform parent)) return;
            if (visible == null || visible.Count == 0) { ClampInside(rect); return; }
            var min = new Vector2(float.MaxValue, float.MaxValue);
            var max = new Vector2(float.MinValue, float.MinValue);
            foreach (var part in visible)
            {
                part.GetWorldCorners(ClampCorners);
                min = Vector2.Min(min, parent.InverseTransformPoint(ClampCorners[0]));
                max = Vector2.Max(max, parent.InverseTransformPoint(ClampCorners[2]));
            }
            ShiftInside(rect, parent, min, max);
        }

        // Moves rect so the area min..max (parent space) lies inside the parent.
        private static void ShiftInside(RectTransform rect, RectTransform parent, Vector2 min, Vector2 max)
        {
            var bounds = parent.rect;
            var shift = Vector2.zero;
            if (max.x > bounds.xMax) shift.x = bounds.xMax - max.x;
            if (min.x + shift.x < bounds.xMin) shift.x = bounds.xMin - min.x;
            if (max.y > bounds.yMax) shift.y = bounds.yMax - max.y;
            if (min.y + shift.y < bounds.yMin) shift.y = bounds.yMin - min.y;
            rect.anchoredPosition += shift;
        }

        /// <summary>Sets layout sizes (only the values given; -1 leaves Unity's default).</summary>
        public static LayoutElement Layout(Component c, float preferredWidth = -1f, float preferredHeight = -1f,
                                           float flexibleWidth = -1f, float minHeight = -1f)
        {
            var e = c.GetComponent<LayoutElement>() ?? c.gameObject.AddComponent<LayoutElement>();
            if (preferredWidth >= 0f) e.preferredWidth = preferredWidth;
            if (preferredHeight >= 0f) e.preferredHeight = preferredHeight;
            if (flexibleWidth >= 0f) e.flexibleWidth = flexibleWidth;
            if (minHeight >= 0f) e.minHeight = minHeight;
            return e;
        }

        /// <summary>Vertical list layout: children fill the width, keep their own height.</summary>
        public static VerticalLayoutGroup Column(Component c, float spacing, RectOffset padding = null)
        {
            var v = c.gameObject.AddComponent<VerticalLayoutGroup>();
            v.childControlWidth = true;
            v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;
            v.spacing = spacing;
            if (padding != null) v.padding = padding;
            return v;
        }

        /// <summary>Horizontal row layout: children keep their widths, vertically centred.</summary>
        public static HorizontalLayoutGroup Row(Component c, float spacing, RectOffset padding = null)
        {
            var h = c.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = false;
            h.childForceExpandHeight = false;
            h.childAlignment = TextAnchor.MiddleLeft;
            h.spacing = spacing;
            if (padding != null) h.padding = padding;
            return h;
        }

        // The capsule's lip is ~13 % of its height (31 of 231 px); text sits on the face above it.
        private static float CapsuleLipOffset() => 6f;
    }
}
