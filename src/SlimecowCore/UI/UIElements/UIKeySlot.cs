using System;
using System.Collections;
using InControl;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Slimecow.Core.Foundation;
using Slimecow.Core.SettingsData;

namespace Slimecow.Core.UI
{
    // One binding slot of a key setting (Mistress): a box in the slider track's shade (the panel shade) showing the key as Pink keycaps ("+" between the
    // keys of a combination), or Mistress's two-layer mouse icon for mouse buttons, or the game's key name as text.
    // Left-click / Submit: "Press a key…" (the box turns Phosphor Core yellow, the selected look) and the next keyboard
    // or mouse press is bound, the game's own way; Esc cancels (never bound). Right-click clears the slot.
    // While listening, menu navigation and UI clicks are off (so the press isn't also a click) and the layer stack
    // ignores Esc / Menu Back (see IsListening).
    // [CHANGED] 2026-11-29 (slice 4b): new; back from Legacy KeyBindSlot + KeyRebinder (one file: a slot is the only
    // thing that listens) and KitMouse.
    // [SOURCE] BindingLineUI decompile (Bind, EnterBindingState, IsKeyboardMouseBinding, ResetBindingState, SetMode;
    //          key names via XlateKeyText.XlateKey, "m.press_key"); InControl ListenOptions; our old KeyBindSlot.
    // [PERFORMANCE] Redrawn only when keys change (open, rebind, clear). InControl does the listening (only while
    //               waiting); nothing of ours per frame.

    /// <summary>A clickable slot showing one binding of a <see cref="KeyBindSetting"/>.</summary>
    public sealed class UIKeySlot : MonoBehaviour, IPointerClickHandler, ISubmitHandler
    {
        /// <summary>Slot height: a full-size keycap plus its padding (Mistress: keycaps and mouse icons at full size, 56).</summary>
        public const float Height = UIKeycap.Height + 2f * FillPadding;
        private const string PressKeyKey = "m.press_key", PressKeyFallback = "Press a key…";
        private const float TextInset = 8f;
        private const float MinTextSize = 12f;
        private const float KeyGap = 4f;
        private const float FillPadding = 2f;   // keycaps / mouse fill the slot
        private const string ComboJoin = "+";
        private static readonly Color MouseBaseTint = new Color32(0xFF, 0x99, 0xAF, 0xFF); // old: Pink's hover shade
        private static readonly Color MouseClickTint = Color.white;

        /// <summary>The slot waiting for a key, if any (one at a time).</summary>
        public static UIKeySlot Listening { get; private set; }

        /// <summary>True while a slot waits for a key (menus then ignore Esc / Menu Back: the key is for the binding).</summary>
        public static bool IsListening => Listening != null;

        private Selectable _selectable;
        private RectTransform _keys;
        private TextMeshProUGUI _text;
        private Image _mouseBase, _mouseClick;
        private KeyBindSetting _setting;
        private SRInput.ButtonType _slot;
        private Color _boxColor; // the slider track's shade (Mistress)
        private PlayerAction _action;     // while listening
        private bool _cancelled;

        /// <summary>
        /// Adds a slot for <paramref name="slot"/> of <paramref name="setting"/> under <paramref name="parent"/>,
        /// <paramref name="width"/> × <see cref="Height"/> (also its layout size), its box in the panel shade of
        /// <paramref name="windowColor"/> (like the slider track). Shows the current key. Never null.
        /// </summary>
        public static UIKeySlot Add(Transform parent, float width, KeyBindSetting setting, SRInput.ButtonType slot, Color windowColor)
        {
            var back = UISpriteImage.Add(parent, "Key Slot " + slot, UISpriteLibrary.Slot, Color.white, UIStyle.CornersSmall);
            back.rectTransform.sizeDelta = new Vector2(width, Height);
            var size = back.gameObject.AddComponent<LayoutElement>();
            size.minWidth = size.preferredWidth = width;
            size.minHeight = size.preferredHeight = Height;

            var s = back.gameObject.AddComponent<UIKeySlot>();
            s._setting = setting;
            s._slot = slot;
            s._boxColor = UIColorShades.Panel(windowColor);
            s._selectable = back.gameObject.AddComponent<Selectable>(); // hover / pressed look
            s._selectable.targetGraphic = back;
            UIBounce.AddTo(back.gameObject).Lift = true;

            s._text = UILabel.Add(back.transform, "", UIStyle.BodySize, UILabel.TextOnLight, TextAlignmentOptions.Center);
            s._text.enableAutoSizing = true;
            s._text.fontSizeMin = MinTextSize;
            s._text.fontSizeMax = UIStyle.BodySize;
            UIStretch.Fill(s._text.rectTransform, TextInset, 0f, TextInset, 0f);

            s._mouseBase = MouseLayer(back.transform, "Mouse", MouseBaseTint);
            s._mouseBase.sprite = UISpriteLibrary.Get(UISpriteLibrary.MouseBase);
            s._mouseClick = MouseLayer(back.transform, "Mouse Click", MouseClickTint);

            s._keys = (RectTransform)new GameObject("Keys", typeof(RectTransform)).transform;
            s._keys.SetParent(back.transform, false);
            s._keys.anchorMin = s._keys.anchorMax = s._keys.pivot = new Vector2(0.5f, 0.5f);
            var row = s._keys.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.spacing = KeyGap;
            row.childAlignment = TextAnchor.MiddleCenter;
            row.childControlWidth = row.childControlHeight = false;
            var fit = s._keys.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            s.Refresh();
            return s;
        }

        private static Image MouseLayer(Transform parent, string name, Color tint)
        {
            var image = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
            image.transform.SetParent(parent, false);
            image.color = tint;
            image.preserveAspect = true;
            image.raycastTarget = false;
            UIStretch.Fill(image.rectTransform, FillPadding, FillPadding, FillPadding, FillPadding);
            return image;
        }

        // ---- Clicks -------------------------------------------------------------------------------------------------

        public void OnPointerClick(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Left) StartListening();
            else if (e.button == PointerEventData.InputButton.Right && Listening != this)
            {
                _setting.Clear(_slot);
                StartCoroutine(RefreshNextFrame()); // InControl applies the removal on its next update
            }
        }

        public void OnSubmit(BaseEventData e) => StartListening();

        private IEnumerator RefreshNextFrame()
        {
            yield return null;
            _setting.Refresh(); // this row's slots + reset arrow
        }

        // ---- Listening ----------------------------------------------------------------------------------------------

        private void StartListening()
        {
            if (Listening == this) return;
            if (Listening != null) Listening.Stop(cancelled: true); // another slot was waiting
            var action = _setting.Action;
            if (action == null) return;

            Listening = this;
            _action = action;
            _cancelled = false;
            var options = SRInput.Actions.ListenOptions;
            options.OnBindingFound += OnFound;
            options.OnBindingAdded += OnAdded;
            options.OnBindingRejected += OnRejected;
            var current = SRInput.GetBinding(action, _slot);
            if (current != null) action.ListenForBindingReplacing(current);
            else action.ListenForBinding();
            SetMenuInput(false);
            Refresh();
        }

        // Keyboard / mouse only; Esc cancels instead of binding.
        private bool OnFound(PlayerAction action, BindingSource binding)
        {
            if (action != _action) return true;
            if (binding is KeyBindingSource key && key.Control.IncludeCount == 1 && key.Control.GetInclude(0) == Key.Escape)
            {
                _cancelled = true;
                StartCoroutine(EndNextFrame());
                return false;
            }
            return KeyBindSetting.IsKeyboardMouse(binding);
        }

        private void OnAdded(PlayerAction action, BindingSource binding)
        {
            if (action == _action) StartCoroutine(EndNextFrame());
        }

        private void OnRejected(PlayerAction action, BindingSource binding, BindingSourceRejectionType reason)
        {
            if (action == _action) StartCoroutine(EndNextFrame());
        }

        // Ends a frame later, so the key just bound (or Esc) doesn't also act in the menu.
        private IEnumerator EndNextFrame()
        {
            Unhook();
            yield return new WaitForEndOfFrame();
            Stop(_cancelled);
        }

        private void Stop(bool cancelled)
        {
            if (Listening != this) return;
            Unhook();
            Listening = null;
            if (_action != null && _action.IsListeningForBinding) _action.StopListeningForBinding();
            _action = null;
            SetMenuInput(true);
            if (!cancelled) _setting.NoteChanged(); // the game saves it; every display refreshes
            Refresh();
        }

        private void Unhook()
        {
            var options = SRInput.Actions.ListenOptions;
            options.OnBindingFound -= OnFound;
            options.OnBindingAdded -= OnAdded;
            options.OnBindingRejected -= OnRejected;
        }

        // The same switches the game flips while its binding lines listen.
        private static void SetMenuInput(bool on)
        {
            var events = EventSystem.current;
            if (events == null) return;
            events.sendNavigationEvents = on;
            if (events.currentInputModule is SRStandaloneInputModule module) module.processMouseEvents = on;
        }

        private void OnDestroy()
        {
            if (Listening == this) Stop(cancelled: true); // closed while waiting: never leave the menu without input
        }

        // ---- Showing ------------------------------------------------------------------------------------------------

        /// <summary>Shows the slot's current key (or "Press a key…" while waiting).</summary>
        public void Refresh()
        {
            ClearKeys();
            if (Listening == this)
            {
                UIColorShades.ApplyStates(_selectable, ColorPresetLibrary.Get(ColorPresetLibrary.PhosphorCore));
                ShowText(VanillaText.Get(PressKeyKey, PressKeyFallback), null);
                return;
            }
            UIColorShades.ApplyStates(_selectable, _boxColor);
            var action = _setting.Action;
            var binding = action != null ? SRInput.GetBinding(action, _slot) : null;
            switch (binding)
            {
                case null: ShowText("", null); break;
                case KeyBindingSource key: ShowKeys(key); break;
                case MouseBindingSource mouse:
                    string icon = MouseIcon(mouse.Control);
                    ShowText(icon != null ? "" : XlateKeyText.XlateKey(mouse.Control), icon);
                    break;
                default: ShowText(binding.Name, null); break;
            }
        }

        private void ShowText(string text, string mouseIcon)
        {
            _text.text = text;
            bool mouse = mouseIcon != null;
            _mouseBase.enabled = mouse;
            _mouseClick.sprite = mouse ? UISpriteLibrary.Get(mouseIcon) : null;
            _mouseClick.enabled = mouse && _mouseClick.sprite != null;
        }

        // One Pink keycap per key of the combination, "+" between; full size (smaller only if too wide).
        // [PERFORMANCE] Only when the binding changes.
        private void ShowKeys(KeyBindingSource key)
        {
            ShowText("", null);
            var combo = key.Control;
            var pink = ColorPresetLibrary.Get(ColorPresetLibrary.PinkSlime);
            float width = 0f;
            for (int i = 0; i < combo.IncludeCount; i++)
            {
                if (i > 0)
                {
                    var plus = UILabel.Add(_keys, ComboJoin, UIKeycap.FontSize, UILabel.TextOnLight, TextAlignmentOptions.Center);
                    float w = plus.GetPreferredValues(ComboJoin).x;
                    plus.rectTransform.sizeDelta = new Vector2(w, UIKeycap.Height);
                    width += w + KeyGap;
                }
                var cap = UIKeycap.Add(_keys, XlateKeyText.XlateKey(combo.GetInclude(i)), pink, UILabel.TextOnDark);
                width += cap.rectTransform.sizeDelta.x + (i < combo.IncludeCount - 1 ? KeyGap : 0f);
            }
            float slotWidth = ((RectTransform)transform).rect.width;
            float scale = 1f; // full size (Mistress); smaller only when a long combination is too wide
            if (width > 0f && slotWidth > 0f) scale = Mathf.Min(scale, (slotWidth - FillPadding * 2f) / width);
            _keys.localScale = new Vector3(scale, scale, 1f);
        }

        private void ClearKeys()
        {
            for (int i = _keys.childCount - 1; i >= 0; i--)
            {
                var child = _keys.GetChild(i).gameObject;
                child.SetActive(false); // out of the row now; destroyed at the frame's end
                Destroy(child);
            }
        }

        private static string MouseIcon(Mouse button)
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
