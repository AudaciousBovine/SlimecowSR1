using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

using Slimecow.Core.Audio;

namespace Slimecow.Core.UI
{
    // A slot (Mistress's surface roles, docs/plan.md): one piece of content inside a panel (a card, a row, a
    // description). No fixed height: it grows to fit its content plus its padding; its width follows the column it's in.
    // Text is black (light background) and wraps.
    // [CHANGED] 2026-11-26: new (Mistress: "UISlotCard"; slots fit their content). Was Kit.Slot (no layout).
    // [SOURCE] Unity VerticalLayoutGroup (reports its children's preferred height + padding to the parent layout).
    // [PERFORMANCE] Built once; the layout recalculates only when its content changes.

    /// <summary>Slot cards: content pieces inside a panel that fit their content.</summary>
    public static class UISlotCard
    {
        /// <summary>Text padding at the sides (Mistress).</summary>
        public const int SidePadding = 8;
        /// <summary>Text padding at the top and bottom (Mistress).</summary>
        public const int VerticalPadding = 6;
        /// <summary>[CHANGED] Corner curve on screen: the panel's 28 minus the panel padding 8 (nested shapes).</summary>
        public const float CornerRadius = 20f;
        private const float SlotArtCorner = 28f; // the slot sprite's corner border (curve at corners 1)
        /// <summary>Gap between pieces inside one card.</summary>
        public const float Spacing = 4f;

        /// <summary>
        /// Adds an empty card under <paramref name="parent"/> (best inside a layout column, e.g. a UIScrollList's
        /// Content) in the row shade of <paramref name="windowColor"/>. Its children stack top to bottom and set its
        /// height. Never null.
        /// </summary>
        public static Image Add(Transform parent, Color windowColor)
        {
            // [CHANGED] Mistress, 2026-11-26 (decided after trying 28 and her rounder art): a fixed CornerRadius curve, the panel's 28 minus its 8
            // padding, so the ring between panel and card stays even (was CornersSmall, then the full 28). The curve
            // sets a minimum height (its two corners).
            var card = UISpriteImage.Add(parent, "Slot", UISpriteLibrary.Slot, UIColorShades.Row(windowColor),
                                         SlotArtCorner / CornerRadius);
            var column = card.gameObject.AddComponent<VerticalLayoutGroup>();
            column.padding = new RectOffset(SidePadding, SidePadding, VerticalPadding, VerticalPadding);
            column.spacing = Spacing;
            column.childControlWidth = true;
            column.childControlHeight = true;
            column.childForceExpandWidth = true;
            column.childForceExpandHeight = false;
            return card;
        }

        /// <summary>
        /// [CHANGED] 2026-11-27: a card that is a button (Mods cards, Settings tabs): row shade of
        /// <paramref name="windowColor"/> with its hover / pressed states, a lifting bounce, <paramref name="onClick"/>
        /// on click. Add its labels to the button's transform. Show it selected with
        /// <c>UIColorShades.ApplyStates(button, selectedColor)</c>. Never null.
        /// </summary>
        // [SOURCE] Moved from UIModsMenu.AddCard (shared now that the Settings tabs use it too).
        public static Button AddButton(Transform parent, Color windowColor, UnityAction onClick)
        {
            var card = Add(parent, windowColor);
            var button = card.gameObject.AddComponent<Button>();
            button.targetGraphic = card;
            UIColorShades.ApplyStates(button, UIColorShades.Row(windowColor));
            button.onClick.AddListener(onClick);
            SoundEffectTrigger.ClickSound(button); // [CHANGED] 2026-12-03: click sound (mouse or key)
            UIBounce.AddTo(card.gameObject).Lift = true;
            return button;
        }

        /// <summary>
        /// Adds a card holding one text (<paramref name="size"/>, black, wrapping). Returns the text (its card is the
        /// parent). Never null.
        /// </summary>
        public static TextMeshProUGUI AddText(Transform parent, Color windowColor, string text, float size = UIStyle.BodySize)
        {
            var card = Add(parent, windowColor);
            var label = UILabel.Add(card.transform, text, size, UILabel.TextOnLight);
            label.enableWordWrapping = true;
            return label;
        }
    }
}
