using System;
using InControl;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Slimecow.Core.Audio;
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
            SoundEffectTrigger.ClickSound(button); // [CHANGED] 2026-12-03: click sound (mouse or key)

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
        /// [CHANGED] 2026-12-02 (Mistress: icons fill the button): the height of a capsule's face (above the lip) for a
        /// capsule <paramref name="height"/> tall; icons on capsules are this big (~48 at 56).
        /// </summary>
        internal static float FaceHeight(float height) => height - LipPixels / Corners(height);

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
        /// [CHANGED] 2026-12-03 (Mistress: Play shows E): <paramref name="lip"/> false for buttons without a capsule's lip
        /// (bubbles): the keycap is centred on the whole height.
        /// </summary>
        // [CHANGED] 2026-12-03 (Mistress: keys press the button like a click): the key always presses the button visibly
        // (down = pressed, up = released); listen: the release also clicks it.
        // [PERFORMANCE] One key read per frame while the button is shown.
        public static RectTransform AddKey(Button button, Color color, PlayerAction key, bool listen, bool lip = true)
        {
            if (button == null || key == null) return null;
            var image = button.targetGraphic as Image;
            var label = button.GetComponentInChildren<TextMeshProUGUI>();
            if (image == null || label == null) return null;
            var cap = AddKeycap(image, label, MenuKeyLibrary.KeyName(key), color, lip);
            button.gameObject.AddComponent<KeyTrigger>().Init(button, key, listen);
            return cap;
        }

        /// <summary>
        /// [CHANGED] 2026-12-02: shared with UIHoldButton (moved from its AddKeycap). A small keycap in the darker shade of
        /// <paramref name="color"/> showing <paramref name="keyName"/>, centred together with <paramref name="label"/>
        /// (see <see cref="CentreKeyAndLabel"/>). Returns the keycap.
        /// </summary>
        internal static RectTransform AddKeycap(Image capsule, TextMeshProUGUI label, string keyName, Color color,
                                                bool lip = true)
        {
            var cap = UIKeycap.Add(capsule.transform, keyName, UIColorShades.Pressed(color), UILabel.TextOnDark, small: true);
            capsule.gameObject.AddComponent<KeycapLink>().Cap = cap; // SetInteractable darkens it with the button
            var rect = cap.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 0.5f);
            label.alignment = TextAlignmentOptions.Left; // [CHANGED] 2026-12-03: font line, not glyphs (see CentreGroup)
            CentreKeyAndLabel(capsule.rectTransform, rect, label, lip);
            return rect;
        }

        /// <summary>
        /// [CHANGED] 2026-12-02 (Mistress: keycap and text together, centred on the button; were at the left end): places
        /// <paramref name="cap"/> and <paramref name="label"/> as one group centred on <paramref name="capsule"/>'s face
        /// (above the lip). Call again after the label's text changes. When the text is too long, the keycap stays
        /// <see cref="KeycapInset"/> from the end and the text shrinks to fit.
        /// </summary>
        // [PERFORMANCE] One TMP measure per call (build / text change), never per frame.
        internal static void CentreKeyAndLabel(RectTransform capsule, RectTransform cap, TextMeshProUGUI label, bool lip = true) =>
            CentreGroup(capsule, cap, label, KeycapInset, SidePadding, lip: lip);

        // ---- Icon + text as one centred group ([CHANGED] 2026-12-02, Mistress: icons on tabs and dropdowns too) --------

        /// <summary>The gap between an icon and its text (shared with the bubbles).</summary>
        internal const float IconGap = UIBubbleButton.IconTextGap;

        /// <summary>
        /// [CHANGED] 2026-12-02: places <paramref name="icon"/> and <paramref name="label"/> as one group centred on
        /// <paramref name="host"/> (a capsule; on its face above the lip), the icon at least <paramref name="left"/> from
        /// the left end, the text at most to <paramref name="right"/> from the right end (a long text shrinks). A hidden
        /// icon (inactive, disabled or without a sprite) leaves the text centred alone between the two. Shared by
        /// keycaps, tab icons and dropdown captions.
        /// [CHANGED] 2026-12-03 (Mistress): <paramref name="betweenLimits"/> centres the group between
        /// <paramref name="left"/> and <paramref name="right"/> instead of on the whole host (dropdowns: between the left
        /// end and the arrow); <paramref name="lip"/> false centres the icon on the whole height (bubbles have no lip).
        /// </summary>
        // [PERFORMANCE] One TMP measure per call (build, text / size change), never per frame.
        internal static void CentreGroup(RectTransform host, RectTransform icon, TMP_Text label, float left, float right,
                                         bool betweenLimits = false, bool lip = true)
        {
            Vector2 size = host.rect.size;
            if (size.x <= 0f) size = host.sizeDelta; // not laid out yet
            var labelRect = label.rectTransform;
            if (!Shown(icon))
            {
                label.alignment = TextAlignmentOptions.Center;
                labelRect.offsetMin = new Vector2(left, labelRect.offsetMin.y);
                labelRect.offsetMax = new Vector2(-right, labelRect.offsetMax.y);
                return;
            }
            // [CHANGED] 2026-12-03 (Mistress: "7Zee Emergency Contact Services" sat high): Left (= middle left) centres on
            // the font's line; MidlineLeft centred on the drawn letters, so descenders (g, y) lifted the whole text.
            label.alignment = TextAlignmentOptions.Left;
            float iconWidth = icon.sizeDelta.x;
            float room = Mathf.Max(0f, size.x - left - iconWidth - IconGap - right); // the most the text can have
            float text = Mathf.Min(label.GetPreferredValues(label.text, room, size.y).x, room); // measured at its max size
            float group = iconWidth + IconGap + text;
            float start = betweenLimits
                ? left + Mathf.Max(0f, (size.x - left - right - group) / 2f)
                : Mathf.Max(left, (size.x - group) / 2f);
            icon.anchoredPosition = new Vector2(start, lip ? FaceCentreOffset(size.y) : 0f); // centred on the face, like the text
            labelRect.offsetMin = new Vector2(start + iconWidth + IconGap, labelRect.offsetMin.y);
            labelRect.offsetMax = new Vector2(-right, labelRect.offsetMax.y);
        }

        private static bool Shown(RectTransform icon)
        {
            if (icon == null || !icon.gameObject.activeSelf) return false;
            var image = icon.GetComponent<Image>();
            return image == null || (image.enabled && image.sprite != null);
        }

        /// <summary>
        /// [CHANGED] 2026-12-02: an empty icon image <paramref name="size"/> square on <paramref name="host"/> (hidden
        /// until it gets a sprite). Pair it with <see cref="KeepCentred"/>. Never null.
        /// </summary>
        internal static Image AddIcon(RectTransform host, float size)
        {
            var icon = new GameObject("Icon", typeof(RectTransform)).AddComponent<Image>();
            icon.transform.SetParent(host, false);
            var rect = icon.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 0.5f);
            rect.sizeDelta = new Vector2(size, size);
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            icon.enabled = false;
            return icon;
        }

        /// <summary>
        /// [CHANGED] 2026-12-02: keeps <paramref name="icon"/> and <paramref name="label"/> centred on
        /// <paramref name="host"/> (see <see cref="CentreGroup"/>): now, whenever the host's size changes (layouts), and
        /// on <see cref="Recentre"/> (call it after changing the text or the icon).
        /// </summary>
        internal static void KeepCentred(RectTransform host, RectTransform icon, TMP_Text label, float left, float right,
                                         bool betweenLimits = false)
        {
            var keeper = host.GetComponent<GroupCentring>();
            if (keeper == null) keeper = host.gameObject.AddComponent<GroupCentring>();
            keeper.Icon = icon; keeper.Label = label; keeper.Left = left; keeper.Right = right;
            keeper.BetweenLimits = betweenLimits;
            keeper.Centre();
        }

        /// <summary>[CHANGED] 2026-12-02: centres <paramref name="host"/>'s icon and text again (after a change). Null-safe.</summary>
        internal static void Recentre(RectTransform host)
        {
            var keeper = host != null ? host.GetComponent<GroupCentring>() : null;
            if (keeper != null) keeper.Centre();
        }

        // Re-centres when the host is resized (layouts size tabs after they're built). No Update.
        private sealed class GroupCentring : MonoBehaviour
        {
            internal RectTransform Icon;
            internal TMP_Text Label;
            internal float Left, Right;
            internal bool BetweenLimits;

            internal void Centre()
            {
                if (Label != null) CentreGroup((RectTransform)transform, Icon, Label, Left, Right, BetweenLimits);
            }

            private void OnRectTransformDimensionsChange() => Centre();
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

        // ---- Hold to confirm ([CHANGED] 2026-12-03, Mistress: Travel To The Range, so a fast Next can't start a game) ---

        /// <summary>
        /// Makes <paramref name="button"/> (a capsule from <see cref="Add"/>) confirm by holding it, with the mouse or
        /// <paramref name="key"/> (may be null), for <paramref name="seconds"/>: a lighter fill sweeps across it and it
        /// squishes down; letting go early cancels; at the end it pops and <paramref name="onConfirm"/> runs (once per
        /// hold). Only while the returned hold's <see cref="HoldConfirm.Active"/> is true (on by default); its owner then
        /// ignores the plain click. Returns null (logged) if the button isn't a capsule.
        /// </summary>
        // [SOURCE] UIHoldButton (Boom's hold: ticker while held, one confirm per hold, pop).
        // [PERFORMANCE] While active and shown: one key read per frame; the fill moves only while held.
        public static HoldConfirm HoldToConfirm(Button button, PlayerAction key, float seconds, Action onConfirm)
        {
            var image = button != null ? button.targetGraphic as Image : null;
            if (image == null) { Main.Log.Warn("UICapsuleButton: hold to confirm needs a capsule button."); return null; }
            var hold = button.gameObject.AddComponent<HoldConfirm>();
            hold.Init(button, image, key, seconds, onConfirm);
            return hold;
        }

        /// <summary>A capsule button's hold to confirm (see <see cref="HoldToConfirm"/>).</summary>
        public sealed class HoldConfirm : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
        {
            private const float FillAlpha = 0.35f;   // the sweep: white over the button, lighter (Mistress: a)
            private const float SquishScale = 0.9f;  // pressed size while held (Mistress: b)
            private const float PopStrength = -8f;   // the release pop (UIHoldButton's is -15, Boom-big)

            private Button _button;
            private RectTransform _fill;
            private UIBounce _bounce;
            private MenuKey _key;
            private PlayerAction _action;
            private Action _onConfirm;
            private float _seconds, _progress, _restPress;
            private bool _pointerHeld, _waitForRelease, _active = true;

            /// <summary>Whether holding is needed (and works). Off: the button behaves as a plain button.</summary>
            public bool Active
            {
                get => _active;
                set { if (_active == value) return; _active = value; ResetHold(); }
            }

            internal void Init(Button button, Image image, PlayerAction key, float seconds, Action onConfirm)
            {
                _button = button;
                _action = key;
                // [CHANGED] 2026-12-03 (fix: E did nothing): OnEnable ran at AddComponent, before the key was known
                if (key != null) _key = new MenuKey(key, ignoreHeld: true);
                _seconds = Mathf.Max(0.05f, seconds);
                _onConfirm = onConfirm;
                _bounce = UIBounce.AddTo(button.gameObject);
                _restPress = _bounce.PressScale;
                _fill = AddFill(image);
                Show();
            }

            // A clipping strip from the left that grows with the hold, holding a full-size white capsule.
            private static RectTransform AddFill(Image capsule)
            {
                var strip = (RectTransform)new GameObject("Hold Fill", typeof(RectTransform)).transform;
                strip.SetParent(capsule.transform, false);
                strip.SetAsFirstSibling(); // under the label and keycap
                strip.anchorMin = Vector2.zero;
                strip.anchorMax = new Vector2(0f, 1f);
                strip.pivot = new Vector2(0f, 0.5f);
                strip.offsetMin = strip.offsetMax = Vector2.zero;
                strip.gameObject.AddComponent<RectMask2D>();
                var size = capsule.rectTransform.rect.size;
                if (size.x <= 0f) size = capsule.rectTransform.sizeDelta;
                var fill = UISpriteImage.Add(strip, "Fill", UISpriteLibrary.Capsule, new Color(1f, 1f, 1f, FillAlpha), Corners(size.y));
                fill.raycastTarget = false;
                var rect = fill.rectTransform;
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 0.5f);
                rect.sizeDelta = size;
                return strip;
            }

            private void OnEnable()
            {
                if (_action != null) _key = new MenuKey(_action, ignoreHeld: true); // a key already down doesn't count
                _pointerHeld = _waitForRelease = false;
                ResetHold();
            }

            private void OnDisable() { _pointerHeld = false; ResetHold(); }

            public void OnPointerDown(PointerEventData e)
            {
                if (e.button == PointerEventData.InputButton.Left && _active && _button.IsInteractable()) _pointerHeld = true;
            }

            public void OnPointerUp(PointerEventData e) => _pointerHeld = false;
            public void OnPointerExit(PointerEventData e) => _pointerHeld = false;

            private void Update()
            {
                if (!_active || _button == null) return;
                bool keyHeld = _key != null && _key.IsHeld && !MenuKeyLibrary.TypingInTextField() && OnTop();
                if (_waitForRelease)
                {
                    if (!_pointerHeld && !keyHeld) _waitForRelease = false;
                    return;
                }
                if (!(_pointerHeld || keyHeld) || !_button.IsInteractable()) { if (_progress > 0f) ResetHold(); return; }

                if (_progress <= 0f) { _bounce.PressScale = SquishScale; _bounce.SetPressed(true); }
                _progress = Mathf.Min(1f, _progress + Time.unscaledDeltaTime / _seconds);
                Show();
                if (_progress < 1f) return;

                ResetHold();
                _waitForRelease = true; // one confirm per hold
                _bounce.Jiggle(PopStrength);
                try { _onConfirm?.Invoke(); }
                catch (Exception ex) { Main.Log.Error("UICapsuleButton: the hold's action failed: " + ex); }
            }

            // Only the top layer's button reacts to its key.
            private bool OnTop()
            {
                var layer = GetComponentInParent<UIMenuLayer>();
                return layer == null || UILayerStack.Top == layer;
            }

            private void ResetHold()
            {
                _progress = 0f;
                if (_bounce != null) { _bounce.SetPressed(false); _bounce.PressScale = _restPress; }
                Show();
            }

            private void Show()
            {
                if (_fill != null) _fill.anchorMax = new Vector2(_progress, 1f);
            }
        }

        // Presses the button with its key like the mouse does (see AddKey): key down = the button's pointer down (its
        // pressed shade, the bounce's squish, a hold starting), key up = pointer up and, when it clicks, its click. The key
        // is re-armed on every show, ignoring one already held (the key that opened the window mustn't click it).
        // [CHANGED] 2026-12-03 (Mistress: keys press the button so its animations play): was a click on key down, no look.
        // [SOURCE] Unity ExecuteEvents (the same pointer events the EventSystem sends).
        private sealed class KeyTrigger : MonoBehaviour
        {
            private Button _button;
            private PlayerAction _action;
            private MenuKey _key;
            private UIMenuLayer _layer;
            private bool _clicks, _down;

            internal void Init(Button button, PlayerAction action, bool clicks)
            {
                _button = button;
                _action = action;
                _clicks = clicks;
                _key = new MenuKey(action, ignoreHeld: true);
            }

            private void OnEnable()
            {
                if (_action != null) _key = new MenuKey(_action, ignoreHeld: true);
                _layer = GetComponentInParent<UIMenuLayer>(); // once per show, not per frame
            }

            private void OnDisable()
            {
                if (_down) Release(click: false);
            }

            private void Update()
            {
                if (_key == null) return;
                bool pressed = _key.WasPressed(); // read every frame: it tracks the previous one
                if (_down)
                {
                    if (_key.IsHeld) { if (!Usable()) Release(click: false); return; }
                    Release(click: _clicks && Usable());
                    return;
                }
                if (pressed && Usable()) Press();
            }

            private bool Usable() =>
                _button.IsInteractable() && !MenuKeyLibrary.TypingInTextField() && !UIKeySlot.IsListening
                && (_layer == null || UILayerStack.Top == _layer);

            private void Press()
            {
                _down = true;
                Send(ExecuteEvents.pointerDownHandler);
            }

            private void Release(bool click)
            {
                _down = false;
                Send(ExecuteEvents.pointerUpHandler);
                if (click)
                {
                    try { _button.onClick.Invoke(); } // still selected: a window it opens knows its button (UILayerStack)
                    catch (Exception e) { Main.Log.Error("UICapsuleButton: the key's action failed: " + e); }
                }
                var events = EventSystem.current; // a pointer down selects it: let go, so it doesn't stay in its hover look
                if (events != null && events.currentSelectedGameObject == gameObject) events.SetSelectedGameObject(null);
            }

            private void Send<T>(ExecuteEvents.EventFunction<T> handler) where T : IEventSystemHandler
            {
                var events = EventSystem.current;
                if (events == null) return;
                var data = new PointerEventData(events) { button = PointerEventData.InputButton.Left };
                try { ExecuteEvents.Execute(gameObject, data, handler); }
                catch (Exception e) { Main.Log.Error("UICapsuleButton: the key's press failed: " + e); }
            }
        }
    }
}
