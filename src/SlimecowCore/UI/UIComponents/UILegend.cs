using System.Collections.Generic;
using InControl;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Slimecow.Core.Foundation;
using Slimecow.Core.SettingsData;

namespace Slimecow.Core.UI
{
    // [CHANGED] 2026-12-01: new (Mistress: a legend in the Settings footer, option B: icons, not a sentence). A row of
    // icon + label pairs ("[left click] Rebind  [right click] Clear  [Esc] Cancel") on a panel-shade strip, so the pink
    // icons read like they do in the key slots. Reusable by any menu.
    // [SOURCE] UIKeySlot's look (pink keycaps, the two-layer mouse); spacing rules (4 between an icon and its text).
    // [PERFORMANCE] Built once per use (the Settings window: per tab switch). Labels are looked up then. Nothing per frame.

    /// <summary>A row of input icons with short labels.</summary>
    public static class UILegend
    {
        /// <summary>One entry: a mouse button or a key name, and what it does.</summary>
        public struct Item
        {
            /// <summary>The mouse button shown (Mouse.None = a key instead).</summary>
            public Mouse Mouse;
            /// <summary>The key's name on a keycap (when <see cref="Mouse"/> is None), e.g. "Esc".</summary>
            public string Key;
            /// <summary>What it does, in the current language.</summary>
            public LanguageEntry Label;

            /// <summary>A mouse button and what it does.</summary>
            public static Item Click(Mouse button, LanguageEntry label) => new Item { Mouse = button, Label = label };

            /// <summary>A key and what it does.</summary>
            public static Item Press(string key, LanguageEntry label) => new Item { Mouse = Mouse.None, Key = key, Label = label };
        }

        /// <summary>Icon height: a full-size keycap; the mouse matches it ([CHANGED] 2026-12-01, Mistress: full size).</summary>
        public const float IconSize = UIKeycap.Height;
        /// <summary>The strip's height: the footer buttons' (Mistress: matches Reset).</summary>
        public const float Height = UICapsuleButton.Height;
        private const float IconTextGap = 4f; // the spacing rule: 4 between an icon and its text (Mistress)
        private const float ItemGap = 16f;
        private const int Padding = 8;

        /// <summary>
        /// Adds the legend for <paramref name="items"/> under <paramref name="parent"/>, on a strip in the panel shade of
        /// <paramref name="windowColor"/>, <see cref="Height"/> tall and as wide as its content (not positioned). Returns
        /// its root, or null if there are no items.
        /// </summary>
        public static RectTransform Add(Transform parent, IReadOnlyList<Item> items, Color windowColor)
        {
            if (items == null || items.Count == 0) return null;
            var strip = UISpriteImage.Add(parent, "Legend", UISpriteLibrary.Slot, UIColorShades.Panel(windowColor), UIStyle.CornersSmall);
            var row = strip.gameObject.AddComponent<HorizontalLayoutGroup>();
            int vertical = Mathf.Max(0, Mathf.RoundToInt((Height - IconSize) / 2f)); // icons centred in the strip
            row.padding = new RectOffset(Padding, Padding, vertical, vertical);
            row.spacing = IconTextGap;
            row.childAlignment = TextAnchor.MiddleLeft;
            row.childControlWidth = row.childControlHeight = true;
            row.childForceExpandWidth = row.childForceExpandHeight = false;
            var fit = strip.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            strip.rectTransform.sizeDelta = new Vector2(0f, Height);

            var pink = ColorPresetLibrary.Get(ColorPresetLibrary.PinkSlime);
            for (int i = 0; i < items.Count; i++)
            {
                if (i > 0) Spacer(strip.transform, ItemGap - IconTextGap); // the row's own spacing adds the rest
                AddIcon(strip.transform, items[i], pink);
                var label = UILabel.Add(strip.transform, items[i].Label != null ? items[i].Label.Value : "", UIStyle.BodySize,
                                        UILabel.TextOnLight, TextAlignmentOptions.MidlineLeft);
                label.enableWordWrapping = false;
            }
            return strip.rectTransform;
        }

        private static void AddIcon(Transform parent, Item item, Color keyColor)
        {
            if (item.Mouse != Mouse.None)
            {
                UIMouseIcon.AddSized(parent, new Vector2(IconSize, IconSize), item.Mouse);
                return;
            }
            var cap = UIKeycap.Add(parent, item.Key ?? "", keyColor, UILabel.TextOnDark); // full size (Mistress)
            var size = cap.gameObject.AddComponent<LayoutElement>(); // the keycap's own size, not its sprite's
            size.minWidth = size.preferredWidth = cap.rectTransform.sizeDelta.x;
            size.minHeight = size.preferredHeight = cap.rectTransform.sizeDelta.y;
        }

        private static void Spacer(Transform parent, float width)
        {
            var go = new GameObject("Gap", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var layout = go.AddComponent<LayoutElement>();
            layout.minWidth = layout.preferredWidth = width;
        }
    }
}
