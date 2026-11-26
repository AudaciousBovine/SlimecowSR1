using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SlimecowCore
{
    // Restyles an existing game button in place as a Slimecow bubble (Mistress), in three layers from her art:
    //   the button's own image = white bubble fill tinted Bubble Pink → "Shade" child (lighting; swapped for hover /
    //   press) → "Frame" child (white ring) → the button's own text (white).
    // The control itself is kept, so clicks and keyboard selection stay vanilla. The game's MeshButtonStyler /
    // MeshDropdownStyler re-apply their look whenever the control is enabled, so they're switched off.
    // [CHANGED] 2026-11-26: works on dropdowns too (the language selector): their styler is switched off as well, and
    // the popup list's text (in the dropdown's template) keeps its colour (white on the white list was unreadable).
    // [CHANGED] Restructure (2026-11-26): from the old MainMenuStyle; no restore / setting for now (Mistress). Colours
    // from ColorPresetLibrary.
    // [SOURCE] MeshButtonStyler decompile (OnEnable → ApplyStyle); Unity Selectable sprite-swap transition.
    // [CHANGED] Padding (Mistress, 2026-11-26): content keeps 16 from each round end (icons' outer edge, or the text when
    // there's no icon), text keeps 4 from icons, and long text shrinks to a minimum size of 14 (TMP auto-size).
    // [CHANGED] Text size (Mistress, 2026-11-26): every bubble's text is TextSize (36), shrinking to fit down to 14.
    // [PERFORMANCE] Once per button when styled. Auto-size only recalculates when the text changes. Hover / press is Unity's own sprite swap; nothing per frame.

    /// <summary>Gives a game button the Slimecow bubble look.</summary>
    public static class UIBubbleButton
    {
        private const string ShadeName = "Slimecow Bubble Shade";
        private const string FrameName = "Slimecow Bubble Frame";
        private const float BubbleArtHeight = 64f; // the PNGs' height: their 32 px ends make a full half-circle
        /// <summary>Distance of content from each round end (Mistress).</summary>
        public const float SidePadding = 16f;
        /// <summary>Minimum gap between an icon and the text (Mistress).</summary>
        public const float IconTextGap = 4f;
        /// <summary>
        /// [CHANGED] Every bubble's text size (Mistress, 2026-11-26; the game's buttons use 37.5, its dropdown 40).
        /// Shrinks to fit down to <see cref="MinTextSize"/>.
        /// </summary>
        public const float TextSize = 36f;
        /// <summary>Smallest the text may shrink to when it doesn't fit (Mistress).</summary>
        public const float MinTextSize = 14f;

        /// <summary>
        /// Styles <paramref name="control"/> as a bubble. Returns false (nothing changed) if it has no image; true if
        /// styled or already styled.
        /// </summary>
        public static bool Apply(Selectable control)
        {
            if (control == null || control.image == null) return false;
            if (control.transform.Find(ShadeName) != null) return true; // already styled

            var buttonStyler = control.GetComponent<MeshButtonStyler>();
            if (buttonStyler != null) buttonStyler.enabled = false;
            var dropdownStyler = control.GetComponent<MeshDropdownStyler>();
            if (dropdownStyler != null) dropdownStyler.enabled = false;

            float height = ((RectTransform)control.transform).rect.height;
            float corners = BubbleArtHeight / Mathf.Max(1f, height); // ends stay a half-circle at any height
            var white = ColorPresetLibrary.Get(ColorPresetLibrary.White);
            UISpriteImage.Set(control.image, UISpriteLibrary.Bubble, ColorPresetLibrary.Get(ColorPresetLibrary.BubblePink), corners);
            var shade = Layer(control, ShadeName, UISpriteLibrary.BubbleShade, white, corners, 0);
            Layer(control, FrameName, UISpriteLibrary.BubbleFrame, white, corners, 1);

            control.targetGraphic = shade;
            control.transition = Selectable.Transition.SpriteSwap;
            var hover = UISpriteLibrary.Get(UISpriteLibrary.BubbleShadeHover);
            control.spriteState = new SpriteState
            {
                highlightedSprite = hover,
                selectedSprite = hover, // keyboard / gamepad focus reads as hover
                pressedSprite = UISpriteLibrary.Get(UISpriteLibrary.BubbleShadePress),
            };

            var template = control is TMP_Dropdown dropdown ? dropdown.template : null;
            TMP_Text label = null;
            foreach (var text in control.GetComponentsInChildren<TMP_Text>(true))
            {
                if (template != null && text.transform.IsChildOf(template)) continue;
                text.color = white;
                if (label == null) label = text;
            }
            Pad(control, label, null, null);
            if (Main.Log.DebugEnabled) Main.Log.Debug($"UIBubbleButton: '{control.name}' styled (height {height:0}).");
            return true;
        }

        /// <summary>
        /// [CHANGED] Lays out a bubble's content with the padding rule: <paramref name="leftIcon"/> /
        /// <paramref name="rightIcon"/> (either may be null) sit <see cref="SidePadding"/> from their end, vertically
        /// centred, keeping their size; <paramref name="label"/> fills the space between, <see cref="IconTextGap"/>
        /// from the icons (or SidePadding from the ends), and shrinks down to <see cref="MinTextSize"/> if needed.
        /// Call again after adding icons (e.g. a dropdown's globe and arrow).
        /// </summary>
        public static void Pad(Selectable control, TMP_Text label, RectTransform leftIcon, RectTransform rightIcon)
        {
            if (control == null) return;
            float left = SidePadding, right = SidePadding;
            if (leftIcon != null)
            {
                PinToSide(leftIcon, 0f, SidePadding);
                left += leftIcon.rect.width + IconTextGap;
            }
            if (rightIcon != null)
            {
                PinToSide(rightIcon, 1f, -SidePadding);
                right += rightIcon.rect.width + IconTextGap;
            }
            if (label == null) return;
            // [CHANGED] 2026-11-26: the text box fills the bubble's full height, centred (was the game's own vertical
            // placement: the dropdown caption's insets made its text shrink smaller than the buttons').
            var rect = label.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, 0f);
            rect.offsetMax = new Vector2(-right, 0f);
            label.alignment = VerticallyCentred(label.alignment);
            // [CHANGED] One size for every bubble (was the game's own per control), shrinking to fit.
            label.fontSize = TextSize;
            label.fontSizeMax = TextSize;
            label.fontSizeMin = MinTextSize;
            label.enableAutoSizing = true;
        }

        // Keeps the horizontal part of an alignment and centres it vertically. TMP packs them as bit fields: horizontal
        // in the low byte, vertical in the next (Middle = 0x200).
        // [SOURCE] TMPro TextAlignmentOptions (e.g. Center = 0x202, Left = 0x201).
        private const int HorizontalBits = 0xFF;
        private const int VerticalMiddle = 0x200;
        private static TextAlignmentOptions VerticallyCentred(TextAlignmentOptions alignment)
            => (TextAlignmentOptions)(((int)alignment & HorizontalBits) | VerticalMiddle);

        // Anchors an icon to the middle of one side (x 0 = left, 1 = right), its outer edge at x from that side.
        private static void PinToSide(RectTransform icon, float side, float x)
        {
            var size = icon.rect.size;
            icon.anchorMin = icon.anchorMax = new Vector2(side, 0.5f);
            icon.pivot = new Vector2(side, 0.5f);
            icon.sizeDelta = size;
            icon.anchoredPosition = new Vector2(x, 0f);
        }

        // A full-size, click-through image child at a sibling index (above the fill, below the text).
        private static Image Layer(Selectable control, string name, string sprite, Color tint, float corners, int index)
        {
            var image = UISpriteImage.Add(control.transform, name, sprite, tint, corners);
            UIStretch.Fill(image.rectTransform);
            image.raycastTarget = false;
            image.gameObject.AddComponent<LayoutElement>().ignoreLayout = true; // e.g. a row layout on the control
            image.transform.SetSiblingIndex(index);
            return image;
        }
    }
}
