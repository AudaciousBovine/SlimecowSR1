using System;
using InControl;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Slimecow.Core.Foundation;

namespace Slimecow.Core.UI
{
    // An action button (Mistress's slime roles: Pink for actions, Boom for danger): the game's capsule shape in one
    // colour with its derived hover / pressed / disabled shades, white text above the capsule's lip, and the hover /
    // press bounce like the main menu buttons (lifted, so a button in a list isn't clipped).
    // [CHANGED] Restructure (2026-11-26): was Kit.CapsuleButton; namespace SlimecowCore; states from UIColorShades.
    // Sizes to be fine-tuned with Mistress.
    // [SOURCE] Old kit capsule button; Unity Button (colour tint).
    // [PERFORMANCE] Built once; hover / press is Unity's colour tint; the bounce only runs while it moves.

    /// <summary>Capsule action buttons.</summary>
    public static class UICapsuleButton
    {
        /// <summary>Default button height.</summary>
        public const float Height = 56f; // [CHANGED] Mistress, 2026-11-26 (was 60)
        /// <summary>Smallest the text may shrink to when it doesn't fit.</summary>
        public const float MinTextSize = 14f;
        private const float TextPadding = 6f;   // [CHANGED] top and bottom of the face (Mistress, 2026-11-26: like everything else)
        // [CHANGED] The art's bottom lip (darker band): 31 of its 231 px (measured 2026-11-26). The text is padded on the
        // face above it, so it's centred on what reads as the button (Mistress: it sat low).
        private const float LipPixels = 31f;
        private const float SidePadding = 8f;   // text's distance from the round ends ([CHANGED] Mistress, 2026-11-26; was 20)
        private const float CornerPixels = 115f; // the capsule sprite's side border (UISpriteLibrary.CapsuleBorder)
        private const float KeycapInset = 18f;   // a key's keycap from the left end ([CHANGED] 2026-12-02: was UIHoldButton's)

        /// <summary>
        /// Adds a capsule button labelled <paramref name="text"/> under <paramref name="parent"/>, in
        /// <paramref name="color"/>, <paramref name="size"/> big (height <see cref="Height"/> if size.y is 0). Clicking
        /// calls <paramref name="onClick"/> (may be null). Not positioned. Never null.
        /// </summary>
        public static Button Add(Transform parent, string text, Color color, Vector2 size, Action onClick)
        {
            if (size.y <= 0f) size.y = Height;
            var image = UISpriteImage.Add(parent, "Button " + text, UISpriteLibrary.Capsule, color, Corners(size.y));
            image.rectTransform.sizeDelta = size;
            var layout = image.gameObject.AddComponent<LayoutElement>(); // keeps its size in layout groups
            layout.preferredWidth = size.x;
            layout.preferredHeight = size.y;

            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            UIColorShades.ApplyStates(button, color);
            if (onClick != null) button.onClick.AddListener(() => onClick());

            AddLabel(image, text, size.y, UILabel.TextOnDark);
            UIBounce.AddTo(image.gameObject).Lift = true;
            return button;
        }

        /// <summary>
        /// [CHANGED] 2026-11-27: the capsule sprite's corner scale for a button <paramref name="height"/> tall (round ends
        /// at any height). Shared with UITabButton, so tabs and buttons never drift apart.
        /// </summary>
        internal static float Corners(float height) => CornerPixels / (height / 2f);

        /// <summary>
        /// [CHANGED] 2026-12-02: how far above the capsule's centre its face's centre sits (the face is above the lip),
        /// for a capsule <paramref name="height"/> tall. Keycaps and icons centre on it, like the text.
        /// </summary>
        internal static float FaceCentreOffset(float height) => LipPixels / Corners(height) / 2f;

        /// <summary>
        /// [CHANGED] 2026-11-27: the button text on <paramref name="capsule"/> (a capsule <paramref name="height"/> tall):
        /// centred on the face above the lip, padded, shrinking to fit. Shared with UITabButton.
        /// </summary>
        internal static TextMeshProUGUI AddLabel(Image capsule, string text, float height, Color color)
        {
            var label = UILabel.Add(capsule.transform, text, UIStyle.BodySize, color, TextAlignmentOptions.Center);
            label.enableAutoSizing = true;
            label.fontSizeMax = UIStyle.BodySize;
            label.fontSizeMin = MinTextSize;
            float lip = LipPixels / Corners(height); // the lip on screen, scaled like the corners (~7.5 at 56)
            UIStretch.Fill(label.rectTransform, SidePadding, lip + TextPadding, SidePadding, TextPadding);
            return label;
        }

        /// <summary>
        /// [CHANGED] 2026-12-02 (Mistress: Back shows Q, Delete shows X): shows <paramref name="key"/> on a small keycap at
        /// the left of <paramref name="button"/> (a capsule in <paramref name="color"/>); the text moves after it,
        /// left-aligned. <paramref name="listen"/>: pressing the key clicks the button while it's usable, its layer is the
        /// top one and nobody types or rebinds (false when something else already reads the key, e.g. the layer stack's
        /// Menu Back). The key name is read once, here. Returns the keycap ([CHANGED] 2026-12-02: for
        /// <see cref="CentreKeyAndLabel"/> after a text change), or null when nothing was added.
        /// </summary>
        // [PERFORMANCE] listen: one key read per frame while the button is shown; otherwise nothing per frame.
        public static RectTransform AddKey(Button button, Color color, PlayerAction key, bool listen)
        {
            if (button == null || key == null) return null;
            var image = button.targetGraphic as Image;
            var label = button.GetComponentInChildren<TextMeshProUGUI>();
            if (image == null || label == null) return null;
            var cap = AddKeycap(image, label, MenuKeyLibrary.KeyName(key), color);
            if (listen) button.gameObject.AddComponent<KeyTrigger>().Init(button, key);
            return cap;
        }

        /// <summary>
        /// [CHANGED] 2026-12-02: shared with UIHoldButton (moved from its AddKeycap). A small keycap in the darker shade of
        /// <paramref name="color"/> showing <paramref name="keyName"/>, centred together with <paramref name="label"/>
        /// (see <see cref="CentreKeyAndLabel"/>). Returns the keycap.
        /// </summary>
        internal static RectTransform AddKeycap(Image capsule, TextMeshProUGUI label, string keyName, Color color)
        {
            var cap = UIKeycap.Add(capsule.transform, keyName, UIColorShades.Pressed(color), UILabel.TextOnDark, small: true);
            capsule.gameObject.AddComponent<KeycapLink>().Cap = cap; // SetInteractable darkens it with the button
            var rect = cap.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 0.5f);
            label.alignment = TextAlignmentOptions.MidlineLeft;
            CentreKeyAndLabel(capsule.rectTransform, rect, label);
            return rect;
        }

        /// <summary>
        /// [CHANGED] 2026-12-02 (Mistress: keycap and text together, centred on the button; were at the left end): places
        /// <paramref name="cap"/> and <paramref name="label"/> as one group centred on <paramref name="capsule"/>'s face
        /// (above the lip). Call again after the label's text changes. When the text is too long, the keycap stays
        /// <see cref="KeycapInset"/> from the end and the text shrinks to fit.
        /// </summary>
        // [PERFORMANCE] One TMP measure per call (build / text change), never per frame.
        internal static void CentreKeyAndLabel(RectTransform capsule, RectTransform cap, TextMeshProUGUI label)
        {
            Vector2 size = capsule.sizeDelta;
            float capWidth = cap.sizeDelta.x, gap = UIBubbleButton.IconTextGap;
            float room = size.x - KeycapInset - capWidth - gap - SidePadding; // the most the text can have
            float text = Mathf.Min(label.GetPreferredValues(label.text, room, size.y).x, room); // measured at its max size
            float start = Mathf.Max(KeycapInset, (size.x - (capWidth + gap + text)) / 2f);
            cap.anchoredPosition = new Vector2(start, FaceCentreOffset(size.y)); // centred on the face, like the text
            label.rectTransform.offsetMin = new Vector2(start + capWidth + gap, label.rectTransform.offsetMin.y);
        }

        /// <summary>
        /// [CHANGED] 2026-12-02 (Mistress: a greyed button's keycap stayed bright): sets whether
        /// <paramref name="button"/> can be used; its keycap (if any) darkens by the same amount as the button's own
        /// disabled shade. Use this instead of setting <c>interactable</c> on buttons with a keycap. Null-safe.
        /// </summary>
        // [SOURCE] Unity's ColorTint multiplies the target graphic's colour; the same multiplier goes on the keycap.
        // [PERFORMANCE] Only when called; one component lookup and an instant colour set.
        public static void SetInteractable(Selectable button, bool interactable)
        {
            if (button == null) return;
            button.interactable = interactable;
            var link = button.GetComponent<KeycapLink>();
            if (link == null || link.Cap == null) return;
            link.Cap.CrossFadeColor(interactable ? Color.white : DisabledTint(button.colors), 0f, true, true);
        }

        // The disabled shade relative to the normal one, per channel (what the button's own tint changes).
        private static Color DisabledTint(ColorBlock states)
        {
            Color normal = states.normalColor, disabled = states.disabledColor;
            return new Color(Ratio(disabled.r, normal.r), Ratio(disabled.g, normal.g), Ratio(disabled.b, normal.b),
                             Ratio(disabled.a, normal.a));
        }

        private static float Ratio(float part, float whole) => whole > 0.001f ? Mathf.Clamp01(part / whole) : part;

        // Remembers a button's keycap for SetInteractable.
        private sealed class KeycapLink : MonoBehaviour
        {
            internal Image Cap;
        }

        // Clicks the button when its key is pressed (see AddKey). The key is re-armed on every show, ignoring one already
        // held (the key that opened the window mustn't click it).
        private sealed class KeyTrigger : MonoBehaviour
        {
            private Button _button;
            private PlayerAction _action;
            private MenuKey _key;
            private UIMenuLayer _layer;

            internal void Init(Button button, PlayerAction action)
            {
                _button = button;
                _action = action;
                _key = new MenuKey(action, ignoreHeld: true);
            }

            private void OnEnable()
            {
                if (_action != null) _key = new MenuKey(_action, ignoreHeld: true);
                _layer = GetComponentInParent<UIMenuLayer>(); // once per show, not per frame
            }

            private void Update()
            {
                if (_key == null || !_key.WasPressed()) return; // read every frame: it tracks the previous one
                if (!_button.IsInteractable() || MenuKeyLibrary.TypingInTextField() || UIKeySlot.IsListening) return;
                if (_layer != null && UILayerStack.Top != _layer) return;
                try { _button.onClick.Invoke(); }
                catch (Exception e) { Main.Log.Error("UICapsuleButton: the key's action failed: " + e); }
            }
        }
    }
}
