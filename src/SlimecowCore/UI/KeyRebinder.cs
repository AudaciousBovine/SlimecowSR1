using System;
using System.Collections;
using InControl;
using SlimecowCore.Settings;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SlimecowCore.UI
{
    // [CHANGED] "Press a key…" for key binding rows (Mistress). Like the game's BindingLineUI: InControl listens for the
    // next keyboard / mouse input and replaces the slot's binding (or adds one); meanwhile menu navigation and mouse
    // clicks on the UI are off, so the press isn't also a click. Esc cancels (never bound). Ends one frame later, so
    // the key that was bound doesn't also act in the menu.
    // [SOURCE] BindingLineUI decompile (Bind, EnterBindingState, IsKeyboardMouseBinding, ResetBindingState, SetMode).
    // [PERFORMANCE] A component on the settings window; InControl does the listening (only while waiting).
    //          No per-frame work of ours.

    /// <summary>Rebinds one slot of a key binding at a time. One per settings window.</summary>
    internal sealed class KeyRebinder : MonoBehaviour
    {
        private KeyBindSetting _setting;
        private PlayerAction _action;
        private Action _onEnd;
        private bool _cancelled;

        /// <summary>True while waiting for a key (the window then ignores Esc / Menu Back).</summary>
        public bool IsListening { get; private set; }

        /// <summary>
        /// Waits for a key for <paramref name="slot"/> of <paramref name="setting"/>; <paramref name="onEnd"/> runs when
        /// it's bound, rejected or cancelled. Starting another one cancels the current one.
        /// </summary>
        public void Listen(KeyBindSetting setting, SRInput.ButtonType slot, Action onEnd)
        {
            if (IsListening) Stop();
            var action = setting.Action;
            if (action == null) return;

            _setting = setting;
            _action = action;
            _onEnd = onEnd;
            _cancelled = false;
            var options = SRInput.Actions.ListenOptions;
            options.OnBindingFound += OnFound;
            options.OnBindingAdded += OnAdded;
            options.OnBindingRejected += OnRejected;

            var current = SRInput.GetBinding(action, slot);
            if (current != null) action.ListenForBindingReplacing(current);
            else action.ListenForBinding();
            SetMenuInput(false);
            IsListening = true;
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

        private IEnumerator EndNextFrame()
        {
            Unhook();
            yield return new WaitForEndOfFrame();
            Finish();
        }

        /// <summary>[CHANGED] Stops waiting without binding anything (the settings window closing; it's kept, not destroyed).</summary>
        internal void Cancel()
        {
            if (!IsListening) return;
            _cancelled = true;
            Stop();
        }

        // Ends at once (e.g. another slot clicked, or the window closing).
        private void Stop()
        {
            Unhook();
            Finish();
        }

        private void Unhook()
        {
            var options = SRInput.Actions.ListenOptions;
            options.OnBindingFound -= OnFound;
            options.OnBindingAdded -= OnAdded;
            options.OnBindingRejected -= OnRejected;
        }

        private void Finish()
        {
            if (!IsListening) return;
            IsListening = false;
            if (_action != null && _action.IsListeningForBinding) _action.StopListeningForBinding();
            SetMenuInput(true);
            var setting = _setting;
            var onEnd = _onEnd;
            _setting = null;
            _action = null;
            _onEnd = null;
            if (!_cancelled && setting != null) setting.NoteChanged();
            try { onEnd?.Invoke(); }
            catch (Exception e) { Main.Log.Error("KeyRebinder: end callback failed: " + e); }
        }

        // Same switches the game flips while its binding lines listen.
        private static void SetMenuInput(bool on)
        {
            var events = EventSystem.current;
            if (events == null) return;
            events.sendNavigationEvents = on;
            if (events.currentInputModule is SRStandaloneInputModule module) module.processMouseEvents = on;
        }

        private void OnDestroy()
        {
            if (IsListening) Stop(); // window closed while waiting: don't leave the menu without input
        }
    }

    // [CHANGED] One binding slot of a key row (Mistress): a keycap showing the key's translated name, or a mouse icon.
    // Left-click / Submit: "Press a key…" (KeyRebinder). Right-click: clears the slot (not while waiting).
    // [SOURCE] BindingLineUI (key names via XlateKeyText.XlateKey, "m.press_key"); Unity IPointerClickHandler.
    // [PERFORMANCE] Redrawn only when keys change. No per-frame work.

    /// <summary>A clickable keycap for one slot of a <see cref="KeyBindSetting"/>.</summary>
    internal sealed class KeyBindSlot : MonoBehaviour, IPointerClickHandler, ISubmitHandler
    {
        private const string PressKeyKey = "m.press_key", PressKeyFallback = "Press a key…";
        private const float IconSize = 36f;
        private const float TextInset = 8f;
        private const float MinTextSize = 12f;
        private const float KeyGap = 4f, KeysLift = 1f; // [CHANGED] keycaps in the slot
        private const float FillPadding = 2f;           // [CHANGED] keycaps / mouse icon fill the slot (Mistress)
        private const string ComboJoin = "+";

        private UnityEngine.UI.Image _back;
        private UnityEngine.UI.Selectable _selectable;
        private RectTransform _keys; // [CHANGED] keycaps for a keyboard binding
        private float _width;        // the slot's width (its layout width)
        private TMPro.TextMeshProUGUI _text;
        private UnityEngine.UI.Image _icon;
        private KeyBindSetting _setting;
        private SRInput.ButtonType _slot;
        private bool _waiting;

        /// <summary>Builds the slot (width × row height) and shows its current key.</summary>
        public static KeyBindSlot Create(Transform parent, float width, KeyBindSetting setting, SRInput.ButtonType slot)
        {
            // [CHANGED] Theme (Mistress): row pink, Pink hover / press, bounce; white sprite, the colour block tints it.
            var back = Kit.Kit.Picture(parent, "Key Slot " + slot, UiSprites.Slot, Color.white, Kit.UiStyle.CornersSmall);
            Kit.Kit.Layout(back, width, Kit.UiStyle.RowHeight);
            var selectable = back.gameObject.AddComponent<UnityEngine.UI.Selectable>(); // hover / select look
            selectable.targetGraphic = back;
            Kit.UiStyle.ApplySlimeTransition(selectable, Kit.SlimeColors.Row);
            Kit.KitBounce.AddTo(back.gameObject).Lift = true;

            var s = back.gameObject.AddComponent<KeyBindSlot>();
            s._back = back;
            s._selectable = selectable;
            s._width = width;
            s._setting = setting;
            s._slot = slot;
            s._text = Kit.Kit.Label(back.transform, "", Kit.UiStyle.BodySize, Kit.UiStyle.TextDark, TMPro.TextAlignmentOptions.Center);
            s._text.enableAutoSizing = true;
            s._text.fontSizeMin = MinTextSize;
            s._text.fontSizeMax = Kit.UiStyle.BodySize;
            Kit.Kit.Fill(s._text.rectTransform, TextInset, 0f, TextInset, 0f);
            s._icon = Kit.Kit.Picture(back.transform, "Icon", UiSprites.MouseBlank, Color.white);
            s._icon.preserveAspect = true; // [CHANGED] fills the slot's height (Mistress)
            Kit.Kit.Fill(s._icon.rectTransform, FillPadding, FillPadding, FillPadding, FillPadding);
            s._icon.raycastTarget = false;

            // [CHANGED] Keyboard bindings show as keycaps (Mistress): a centred row, rebuilt when the binding changes.
            s._keys = Kit.Kit.NewRect(back.transform, "Keys");
            s._keys.anchorMin = s._keys.anchorMax = s._keys.pivot = new Vector2(0.5f, 0.5f);
            s._keys.anchoredPosition = new Vector2(0f, KeysLift);
            Kit.Kit.Row(s._keys, KeyGap).childAlignment = TextAnchor.MiddleCenter;
            var fit = s._keys.gameObject.AddComponent<UnityEngine.UI.ContentSizeFitter>();
            fit.horizontalFit = fit.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;
            s.Refresh();
            return s;
        }

        public void OnPointerClick(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Left) StartListening();
            else if (e.button == PointerEventData.InputButton.Right && !_waiting)
            {
                _setting.Clear(_slot);
                StartCoroutine(RefreshNextFrame()); // [CHANGED] InControl applies the removal on its next update
            }
        }

        private IEnumerator RefreshNextFrame()
        {
            yield return null;
            _setting.Refresh(); // this row's slots + reset arrow
        }

        public void OnSubmit(BaseEventData e) => StartListening();

        private void StartListening()
        {
            var rebinder = SettingsWindow.Current != null ? SettingsWindow.Current.Rebinder : null;
            if (rebinder == null || _waiting) return;
            _waiting = true;
            Refresh();
            rebinder.Listen(_setting, _slot, () => { _waiting = false; if (this != null) Refresh(); });
        }

        /// <summary>Shows the slot's current key (or "Press a key…" while waiting).</summary>
        public void Refresh()
        {
            ClearKeys();
            if (_waiting)
            {
                // [CHANGED] Waiting = the "selected / active" look: Phosphor core yellow, dark text (Mistress's roles).
                Kit.UiStyle.ApplySlimeTransition(_selectable, Kit.SlimeColors.PhosphorCore);
                Show(GameText.Get(PressKeyKey, PressKeyFallback), null);
                return;
            }
            Kit.UiStyle.ApplySlimeTransition(_selectable, Kit.SlimeColors.Row);
            var action = _setting.Action;
            var binding = action != null ? SRInput.GetBinding(action, _slot) : null;
            if (binding is KeyBindingSource key) { ShowKeys(key); return; }
            string text = KeyText(binding, out string icon);
            Show(text, icon);
        }

        private void Show(string text, string icon)
        {
            _text.text = text;
            _text.color = Kit.UiStyle.TextDark;
            _icon.gameObject.SetActive(icon != null);
            if (icon != null) _icon.sprite = UiSprites.Get(UiSprites.PinkMouse(icon)) ?? UiSprites.Get(icon); // [CHANGED] pink set
        }

        // [CHANGED] One pink keycap per key of the combination, "+" between (Mistress).
        // [PERFORMANCE] Only when the binding changes (open, rebind, clear).
        private void ShowKeys(KeyBindingSource key)
        {
            Show("", null);
            var combo = key.Control;
            float width = 0f;
            for (int i = 0; i < combo.IncludeCount; i++)
            {
                if (i > 0)
                {
                    var plus = Kit.Kit.Label(_keys, ComboJoin, Kit.UiStyle.KeycapFontSize, Kit.UiStyle.TextDark, TMPro.TextAlignmentOptions.Center);
                    float pw = plus.GetPreferredValues(ComboJoin).x;
                    Kit.Kit.Layout(plus, pw, Kit.UiStyle.KeycapHeight);
                    width += pw + KeyGap;
                }
                var cap = KeyCap.Create(_keys, XlateKeyText.XlateKey(combo.GetInclude(i)), KeyCapSize.Normal,
                                        Kit.SlimeColors.Pink.Regular, Kit.UiStyle.TextLight);
                var size = ((RectTransform)cap.transform).sizeDelta;
                Kit.Kit.Layout(cap, size.x, size.y);
                width += size.x + (i < combo.IncludeCount - 1 ? KeyGap : 0f);
            }
            // [CHANGED] Fill the slot (Mistress): scale the row to the slot's height, smaller only if it's too wide.
            float scale = (Kit.UiStyle.RowHeight - FillPadding * 2f) / Kit.UiStyle.KeycapHeight;
            if (width > 0f) scale = Mathf.Min(scale, (_width - FillPadding * 2f) / width);
            _keys.localScale = new Vector3(scale, scale, 1f);
        }

        private void ClearKeys()
        {
            if (_keys == null) return;
            foreach (Transform child in _keys)
            {
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }
        }

        // The game's translated key name, or a mouse icon (text empty) for the mouse buttons we have icons for.
        private static string KeyText(BindingSource binding, out string icon)
        {
            icon = null;
            switch (binding)
            {
                case null: return "";
                case MouseBindingSource mouse:
                    icon = MouseIcon(mouse.Control);
                    return icon != null ? "" : XlateKeyText.XlateKey(mouse.Control);
                case KeyBindingSource key:
                    var combo = key.Control;
                    var parts = new string[combo.IncludeCount];
                    for (int i = 0; i < parts.Length; i++) parts[i] = XlateKeyText.XlateKey(combo.GetInclude(i));
                    return string.Join(" + ", parts);
                default: return binding.Name;
            }
        }

        private static string MouseIcon(Mouse button)
        {
            switch (button)
            {
                case Mouse.LeftButton: return UiSprites.MouseLeft;
                case Mouse.RightButton: return UiSprites.MouseRight;
                case Mouse.MiddleButton: return UiSprites.MouseMiddle;
                case Mouse.PositiveScrollWheel: return UiSprites.MouseScrollUp;
                case Mouse.NegativeScrollWheel: return UiSprites.MouseScrollDown;
                case Mouse.Button4: return UiSprites.MouseBack;
                case Mouse.Button5: return UiSprites.MouseForward;
                default: return null;
            }
        }
    }
}
