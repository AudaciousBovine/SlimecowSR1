using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SlimecowCore.UI.Kit
{
    // [CHANGED] Reusable modal confirm dialog (Mistress: our own instead of the game's ConfirmResolutionUI):
    //   title / message (optional countdown) / [Confirm (Menu Proceed key)] [Cancel (Menu Back key)]
    // Confirm: its button or Menu Proceed. Cancel: its button, the Esc keycap, Esc / Menu Back (handled by the owning
    // window, which closes the frontmost popup first), or the countdown running out. Clicking outside does nothing
    // (no accidental confirm / cancel).
    // [SOURCE] ConfirmResolutionUI decompile (countdown, cancel on expiry); layout like KitColorPicker (shade sibling).
    // [PERFORMANCE] Built once per window, hidden / shown after that. Update runs only while shown: one key read and a
    //          time check; the countdown text changes once per second.

    /// <summary>A modal confirm dialog. Create once under a canvas, then <see cref="Show"/> per question.</summary>
    public sealed class KitDialog : MonoBehaviour
    {
        private static readonly Vector2 WindowSize = new Vector2(760f, 360f);
        private const float TitleSpace = 80f;
        private const float Padding = 28f;
        private const int InnerPadding = 20;
        private const float LineGap = 20f;
        private const float ButtonWidth = 260f;

        private TMP_Text _title;
        private TMP_Text _message;
        private TMP_Text _confirmText;
        private TMP_Text _cancelText;
        private string _messageFormat;
        private Action _onConfirm;
        private Action _onCancel;
        private float _expireAt; // unscaled time; 0 = no countdown
        private int _shownSeconds;
        private MenuKey _proceed;

        /// <summary>True while the dialog is shown.</summary>
        public bool IsOpen => this != null && gameObject.activeSelf;

        /// <summary>Builds the (hidden) dialog as a child of <paramref name="canvasRoot"/>.</summary>
        public static KitDialog Create(Transform canvasRoot)
        {
            var root = Kit.NewRect(canvasRoot, "Dialog");
            Kit.Fill(root, 0f, 0f, 0f, 0f);
            var dialog = root.gameObject.AddComponent<KitDialog>();
            dialog.Build(root);
            root.gameObject.SetActive(false);
            return dialog;
        }

        /// <summary>
        /// Shows a question. <paramref name="message"/> may contain {0}: the seconds left when
        /// <paramref name="countdownSeconds"/> &gt; 0 (then running out cancels). Callbacks may be null.
        /// </summary>
        public void Show(string title, string message, string confirmText, string cancelText,
                         Action onConfirm, Action onCancel, float countdownSeconds = 0f)
        {
            _title.text = title;
            _messageFormat = message ?? "";
            _confirmText.text = confirmText;
            _cancelText.text = cancelText;
            _onConfirm = onConfirm;
            _onCancel = onCancel;
            _expireAt = countdownSeconds > 0f ? Time.unscaledTime + countdownSeconds : 0f;
            _shownSeconds = -1;
            _proceed = new MenuKey(MenuKeys.Proceed);
            UpdateMessage();
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
        }

        /// <summary>Closes and runs the confirm callback.</summary>
        public void Confirm() => Finish(_onConfirm);

        /// <summary>Closes and runs the cancel callback. Safe to call when closed (does nothing).</summary>
        public void Cancel() => Finish(_onCancel);

        private void Finish(Action callback)
        {
            if (!IsOpen) return;
            gameObject.SetActive(false);
            _onConfirm = _onCancel = null;
            try { callback?.Invoke(); }
            catch (Exception e) { Main.Log.Error("KitDialog: callback failed: " + e); }
        }

        private void Update()
        {
            if (_proceed != null && _proceed.WasPressed() && !MenuKeys.TypingInTextField()) { Confirm(); return; }
            if (_expireAt <= 0f) return;
            if (Time.unscaledTime >= _expireAt) { Cancel(); return; }
            UpdateMessage();
        }

        // Rewrites the text only when the shown number of seconds changes.
        private void UpdateMessage()
        {
            int seconds = _expireAt > 0f ? Mathf.CeilToInt(_expireAt - Time.unscaledTime) : 0;
            if (seconds == _shownSeconds) return;
            _shownSeconds = seconds;
            _message.text = _expireAt > 0f ? string.Format(_messageFormat, seconds) : _messageFormat;
        }

        // ---- Build -----------------------------------------------------------------------------------------------

        private void Build(RectTransform root)
        {
            // Shade: blocks clicks to the window behind. A sibling of the dialog window (see KitColorPicker).
            var shade = Kit.NewRect(root, "Shade").gameObject.AddComponent<Image>();
            shade.color = UiStyle.ModalShade;
            Kit.Fill(shade.rectTransform, 0f, 0f, 0f, 0f);

            var frame = Kit.Window(root, "", WindowSize);
            _title = frame.GetComponentInChildren<TMP_Text>();
            KeyCap.CloseKey(frame, Cancel);

            var body = Kit.Panel(frame);
            Kit.Fill(body.rectTransform, Padding, Padding, Padding, TitleSpace);
            var column = Kit.Column(body, LineGap, new RectOffset(InnerPadding, InnerPadding, InnerPadding, InnerPadding));
            column.childForceExpandHeight = false;

            _message = Kit.Label(body.transform, "", UiStyle.BodySize, UiStyle.TextDark, TextAlignmentOptions.Center);
            _message.enableWordWrapping = true;
            Kit.Layout(_message).flexibleHeight = 1f;

            var buttons = Kit.NewRect(body.transform, "Buttons");
            var row = Kit.Row(buttons, UiStyle.Spacing);
            row.childAlignment = TextAnchor.MiddleCenter;
            Kit.Layout(buttons, preferredHeight: UiStyle.RowHeight, minHeight: UiStyle.RowHeight);
            _confirmText = KeyButton(buttons, MenuKeys.Proceed, UiStyle.TabIdle, UiStyle.TextDark, Confirm);
            _cancelText = KeyButton(buttons, MenuKeys.Back, UiStyle.Pink, UiStyle.TextLight, Cancel);
        }

        // A capsule button with its key on a keycap at the left; returns its text (set per Show).
        private static TMP_Text KeyButton(Transform parent, InControl.PlayerAction key, Color tint, Color textColor, Action onClick)
        {
            var button = Kit.CapsuleButton(parent, "", tint, textColor, onClick);
            Kit.Layout(button, ButtonWidth, UiStyle.RowHeight);
            var label = button.GetComponentInChildren<TMP_Text>();
            float left = KeyCap.PlaceInButton(button.transform, MenuKeys.KeyName(key), tint, textColor);
            label.rectTransform.offsetMin = new Vector2(left, label.rectTransform.offsetMin.y);
            label.alignment = TextAlignmentOptions.MidlineLeft;
            return label;
        }
    }
}
