using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Slimecow.Core.Audio;
using Slimecow.Core.SettingsData;

namespace Slimecow.Core.UI
{
    // A tab (Mistress's slime roles, docs/plan.md → "UI design"): a capsule button in Phosphor (a control you press) with
    // its hover / pressed shades and a lift bounce; selected = Phosphor Core yellow, black text and a 4 px white outline
    // (its own layer, so the colour tint can't dye it). Same size and text as a capsule button: both use
    // UICapsuleButton's shape and label code (Mistress: tabs are the same size as buttons).
    // Parts: a plain root (what layouts size and what bounces) > outline (hidden until selected) + body (the capsule).
    // The outline sits inside the root, so it never becomes an extra item in a list's layout.
    // [CHANGED] 2026-11-27: new; replaces the old Kit.Tab (a Toggle in a ToggleGroup): the owner picks which tab is
    // selected (SetSelected), so a click can't untick the current one.
    // [SOURCE] Our old Kit.Tab look; UICapsuleButton; UIOutline.
    // [PERFORMANCE] Built once; selecting swaps the colour block and the text colour and switches the outline. Nothing
    //               per frame.

    /// <summary>A tab button. Build with <see cref="Add"/>; show the current tab with <see cref="SetSelected"/>.</summary>
    public sealed class UITabButton
    {
        /// <summary>The selected tab's white outline width (Mistress, 2026-11-27).</summary>
        public const float OutlineWidth = 4f;
        /// <summary>
        /// [CHANGED] 2026-12-02: a tab's icon size: the whole face (Mistress: fill the button; was 32, the old New Game
        /// window had 40 on 54 tabs).
        /// </summary>
        public static float IconSize => UICapsuleButton.FaceHeight(UICapsuleButton.Height);
        private const float IconInset = 16f; // the icon's least distance from the left round end
        private const float TextInset = 8f;  // the text's from the right one (UICapsuleButton's label padding)

        /// <summary>The root: size it (or let a layout size it) and position it.</summary>
        public RectTransform Root { get; private set; }
        /// <summary>The Unity button (click events).</summary>
        public Button Button { get; private set; }
        /// <summary>Whether it is shown as the current tab.</summary>
        public bool Selected { get; private set; }

        private Image _outline;
        private TextMeshProUGUI _label;
        private Image _icon; // made on the first SetIcon

        /// <summary>
        /// Adds a tab labelled <paramref name="text"/> under <paramref name="parent"/>, <see cref="UICapsuleButton.Height"/>
        /// tall (its width comes from the layout, or set Root's size). Clicking calls <paramref name="onClick"/> (may be
        /// null). Starts unselected. Never null.
        /// </summary>
        public static UITabButton Add(Transform parent, string text, UnityAction onClick)
        {
            const float height = UICapsuleButton.Height;
            var tab = new UITabButton();
            var root = new GameObject("Tab " + text, typeof(RectTransform));
            tab.Root = (RectTransform)root.transform;
            tab.Root.SetParent(parent, false);
            tab.Root.sizeDelta = new Vector2(tab.Root.sizeDelta.x, height);
            var layout = root.AddComponent<LayoutElement>();
            layout.minHeight = layout.preferredHeight = height;

            float corners = UICapsuleButton.Corners(height);
            var body = UISpriteImage.Add(tab.Root, "Body", UISpriteLibrary.Capsule, Color.white, corners);
            UIStretch.Fill(body.rectTransform);
            tab._outline = UIOutline.Behind(body, ColorPresetLibrary.Get(ColorPresetLibrary.White), OutlineWidth, height / 2f);
            tab._label = UICapsuleButton.AddLabel(body, text, height, UILabel.TextOnDark);

            tab.Button = root.AddComponent<Button>(); // the body's clicks reach it (events go up to the parent)
            tab.Button.targetGraphic = body;
            if (onClick != null) tab.Button.onClick.AddListener(onClick);
            SoundEffectTrigger.ClickSound(tab.Button); // [CHANGED] 2026-12-03: click sound (mouse or key)
            UIBounce.AddTo(root).Lift = true;
            UIStagger.MarkGroup(root, UIStagger.GroupTabs); // [CHANGED] 2026-12-03 (Mistress): tabs pop in after the window's buttons
            tab.SetSelected(false);
            return tab;
        }

        /// <summary>
        /// [CHANGED] 2026-12-02 (Mistress): shows <paramref name="sprite"/> before the text, both centred on the tab as
        /// one group; null hides it (the text centres alone).
        /// </summary>
        public void SetIcon(Sprite sprite)
        {
            var body = ((Image)Button.targetGraphic).rectTransform;
            if (_icon == null)
            {
                if (sprite == null) return;
                _icon = UICapsuleButton.AddIcon(body, IconSize);
                UICapsuleButton.KeepCentred(body, _icon.rectTransform, _label, IconInset, TextInset);
            }
            _icon.sprite = sprite;
            _icon.enabled = sprite != null;
            UICapsuleButton.Recentre(body);
        }

        /// <summary>Shows the tab as the current one (yellow, black text, white outline) or not (Phosphor, white text).</summary>
        public void SetSelected(bool selected)
        {
            Selected = selected;
            var color = ColorPresetLibrary.Get(selected ? ColorPresetLibrary.PhosphorCore : ColorPresetLibrary.PhosphorSlime);
            UIColorShades.ApplyStates(Button, color);
            _label.color = selected ? UILabel.TextOnLight : UILabel.TextOnDark;
            if (_outline != null) _outline.enabled = selected;
        }
    }
}
