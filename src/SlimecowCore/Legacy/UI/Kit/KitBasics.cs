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

        /// <summary>A window frame (Pink slime, raised rim) with a centred white title; sized and centred on the parent.</summary>
        public static RectTransform Window(Transform parent, string title, Vector2 size)
        {
            // [CHANGED] Solid white outline (Mistress, 6 px): the window's own image is a flat white Panel shape; the pink
            // window is a "Body" child inset by the outline width. Children (title, content, Esc) draw above both.
            var frame = Picture(parent, "Window", UiSprites.Panel, UiStyle.WindowOutline);
            var body = Picture(frame.transform, "Body", UiSprites.Window, UiStyle.SurfaceWindow); // [CHANGED] pink
            body.raycastTarget = true; // blocks clicks to whatever is behind the window
            float w = UiStyle.WindowOutlineWidth;
            Fill(body.rectTransform, w, w, w, w);
            var rect = frame.rectTransform;
            rect.sizeDelta = size;

            var label = Label(rect, title, UiStyle.TitleSize, UiStyle.TextLight, TextAlignmentOptions.Center); // [CHANGED] white on pink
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

        /// <summary>A content panel (light pink).</summary>
        public static Image Panel(Transform parent, Color? tint = null)
        {
            return Picture(parent, "Panel", UiSprites.Panel, tint ?? UiStyle.SurfacePanel); // [CHANGED] pink
        }

        /// <summary>A slot / card (innermost level).</summary>
        public static Image Slot(Transform parent, Color? tint = null) =>
            Picture(parent, "Slot", UiSprites.Slot, tint ?? UiStyle.SurfaceRow, UiStyle.CornersSmall); // [CHANGED] pink

        // ---- Buttons ---------------------------------------------------------------------------------------------

        /// <summary>A capsule button with a label; vanilla hover / press colours.</summary>
        /// <summary>
        /// [CHANGED] A capsule button in a slime's colours (regular / highlighted / pressed / disabled), white text.
        /// </summary>
        public static Button CapsuleButton(Transform parent, string text, SlimeColors slime, Action onClick,
                                           float size = UiStyle.BodySize)
        {
            var button = CapsuleButton(parent, text, Color.white, UiStyle.TextLight, onClick, size);
            UiStyle.ApplySlimeTransition(button, slime); // white sprite: the colour block gives the exact colours
            return button;
        }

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
            KitBounce.AddTo(image.gameObject).Lift = true; // [CHANGED] hover / press bounce, as the main menu (Mistress); Lift: bounces out over list / frame clipping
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
        /// A tab (system UI): capsule toggle in the Phosphor slime's colours (regular / highlighted / pressed / disabled);
        /// the selected tab is the Phosphor core's yellow (its own derived states), dark text, with a white outline.
        /// </summary>
        public static Toggle Tab(Transform parent, string text, ToggleGroup group)
        {
            // [CHANGED] Two layers (Mistress saw no outline: the colour tint also dyed Unity's Outline effect):
            //  - the tab's own image = the white outline, a capsule shown only while selected;
            //  - "Body" inside it, inset by the outline width = the coloured button (the toggle's target graphic).
            // [PERFORMANCE] One extra image per tab, switched on / off with the selection. Nothing per frame.
            var outline = Picture(parent, "Tab " + text, UiSprites.Capsule, UiStyle.SelectedOutline, UiStyle.CornersCapsule);
            outline.enabled = false;
            var body = Picture(outline.transform, "Body", UiSprites.Capsule, Color.white, UiStyle.CornersCapsule);
            float w = UiStyle.SelectedOutlineWidth;
            Fill(body.rectTransform, w, w, w, w);

            var toggle = outline.gameObject.AddComponent<Toggle>();
            KitBounce.AddTo(outline.gameObject).Lift = true; // [CHANGED] hover / press bounce, as the main menu (Mistress); Lift: bounces out over list / frame clipping
            toggle.targetGraphic = body; // Phosphor (derived states); white sprite, the colour block tints it
            UiStyle.ApplySlimeTransition(toggle, SlimeColors.Phosphor);
            toggle.group = group;
            toggle.isOn = false;

            var label = Label(body.transform, text, UiStyle.BodySize, UiStyle.TextLight, TextAlignmentOptions.Center);
            Fill(label.rectTransform, 0f, CapsuleLipOffset(), 0f, 0f);

            // [CHANGED] Selected = the whole button in the Phosphor core's yellow (Mistress), dark text, white outline.
            toggle.onValueChanged.AddListener(on =>
            {
                outline.enabled = on;
                UiStyle.ApplySlimeTransition(toggle, on ? SlimeColors.PhosphorCore : SlimeColors.Phosphor);
                label.color = on ? UiStyle.TextDark : UiStyle.TextLight;
            });
            return toggle;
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
