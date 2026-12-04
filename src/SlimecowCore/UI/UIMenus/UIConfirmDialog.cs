using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Slimecow.Core.SettingsData;

namespace Slimecow.Core.UI
{
    // A yes / no question as a small layer window (Mistress: our own instead of the game's ConfirmResolutionUI):
    //   title (the window's) / message (with an optional live countdown) / [Confirm (Pink)] [Cancel (Boom)]
    // Cancel: its button, the Esc keycap, Esc (the layer stack closes the top layer), or the countdown running out.
    // Clicking outside does nothing (no accidental confirm / cancel). Exactly one answer is given per question.
    // [CHANGED] 2026-11-29 (slice 3d-3): new; back from KitDialog as a layer of its own (one at a time).
    // [SOURCE] Our old KitDialog; ConfirmResolutionUI decompile (countdown, cancel on expiry).
    // [PERFORMANCE] Built per question. With a countdown, a small Ticker runs while it's open and changes the text
    //               once per second; nothing otherwise.

    /// <summary>A confirm dialog. Ask with <see cref="Show"/>.</summary>
    internal sealed class UIConfirmDialog
    {
        /// <summary>The dialog's layer id (one at a time).</summary>
        public const string LayerId = "Confirm Dialog";
        private static readonly Vector2 WindowSize = new Vector2(760f, 360f); // the old size
        private const float ButtonWidth = 260f;
        private const float ButtonGap = 16f;
        private const float MessagePadding = 16f;

        private readonly Func<string> _message; // [CHANGED] 2026-12-01: asked on each showing (language changes)
        private readonly Action _onConfirm, _onCancel;
        private readonly float _seconds;
        private TextMeshProUGUI _text;
        private UIMenuLayer _layer;
        private bool _answered;
        private float _endTime;
        private int _shownSeconds = -1;

        private UIConfirmDialog(Func<string> message, Action onConfirm, Action onCancel, float seconds)
        {
            _message = message;
            _onConfirm = onConfirm;
            _onCancel = onCancel;
            _seconds = seconds;
        }

        /// <summary>
        /// Asks <paramref name="title"/> / <paramref name="message"/> with <paramref name="confirmText"/> and
        /// <paramref name="cancelText"/> buttons. <paramref name="seconds"/> &gt; 0: a countdown, cancelling when it runs
        /// out; the message may hold "{0}" for the seconds left. Exactly one of the two callbacks runs (a dialog already
        /// open is cancelled first). <paramref name="scaleFrom"/>: a canvas to scale like (may be null).
        /// </summary>
        // [CHANGED] 2026-12-01: the texts are providers, asked again when a language change rebuilds the dialog; the same
        // dialog object is rebuilt, so its countdown and answers stay.
        public static void Show(Func<string> title, Func<string> message, Func<string> confirmText, Func<string> cancelText,
                                Action onConfirm, Action onCancel, float seconds, Canvas scaleFrom)
        {
            Close(); // its own Closed handler cancels it
            var dialog = new UIConfirmDialog(message, onConfirm, onCancel, seconds);
            UILayerStack.OpenLayer(LayerId, layer => dialog.Build(layer, Ask(title), Ask(confirmText), Ask(cancelText)), scaleFrom);
        }

        private static string Ask(Func<string> text) => text != null ? text() ?? "" : "";

        /// <summary>Closes (cancels) an open dialog, if any.</summary>
        public static void Close() => UILayerStack.Close(UILayerStack.Find(LayerId));

        private bool Build(UIMenuLayer layer, string title, string confirmText, string cancelText)
        {
            _layer = layer;
            // [CHANGED] 2026-12-02 (Mistress): no Back button, Cancel already does it.
            var window = UIWindow.Add(layer.Content, title, WindowSize, layer.Close, footer: true, back: false);
            var panel = UISpriteImage.Add(window.Content, "Panel", UISpriteLibrary.Panel, UIColorShades.Panel(window.Color));
            UIStretch.Fill(panel.rectTransform);
            _text = UILabel.Add(panel.transform, "", UIStyle.BodySize, UILabel.TextOnLight, TextAlignmentOptions.Center);
            _text.enableWordWrapping = true;
            UIStretch.Fill(_text.rectTransform, MessagePadding, MessagePadding, MessagePadding, MessagePadding);

            // [CHANGED] 2026-12-04 (Mistress's roles): confirm = Proceed, cancel = Back (were Pink / Boom)
            AddButton(window.Footer, confirmText, UIColorRoles.Proceed, -(ButtonWidth + ButtonGap) / 2f, Confirm);
            AddButton(window.Footer, cancelText, UIColorRoles.Back, (ButtonWidth + ButtonGap) / 2f, layer.Close);
            layer.Closed += OnClosed;

            if (_seconds > 0f)
            {
                if (_endTime <= 0f) _endTime = Time.unscaledTime + _seconds; // [CHANGED] a rebuild keeps the time left
                _shownSeconds = -1; // the rebuilt text shows it again
                var ticker = layer.gameObject.AddComponent<Ticker>();
                ticker.Owner = this;
            }
            UpdateText();
            UIBounce.AddIntroOnly(window.Root.gameObject);
            UIStagger.AddTo(window.Root.gameObject).Play();
            return true;
        }

        private static void AddButton(RectTransform footer, string text, Color color, float x, Action onClick)
        {
            var button = UICapsuleButton.Add(footer, text, color, new Vector2(ButtonWidth, 0f), onClick);
            var rect = (RectTransform)button.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(x, 0f);
        }

        private void Confirm()
        {
            if (_answered) return;
            _answered = true;
            Run(_onConfirm);
            _layer.Close();
        }

        // Closed any other way (Cancel, Esc, the keycap, the countdown, replaced): cancelled.
        private void OnClosed(UIMenuLayer layer)
        {
            layer.Closed -= OnClosed;
            if (_answered || layer.IsRebuilding) return; // [CHANGED] 2026-12-01: a rebuild isn't an answer
            _answered = true;
            Run(_onCancel);
        }

        private static void Run(Action action)
        {
            try { action?.Invoke(); }
            catch (Exception e) { Main.Log.Error("UIConfirmDialog: an answer handler failed: " + e); }
        }

        // The message, with the seconds left (only when they change).
        private void UpdateText()
        {
            if (_seconds <= 0f) { _text.text = Ask(_message); return; }
            int left = Mathf.Max(0, Mathf.CeilToInt(_endTime - Time.unscaledTime));
            if (left == _shownSeconds) return;
            _shownSeconds = left;
            _text.text = string.Format(Ask(_message), left);
        }

        private void Tick()
        {
            UpdateText();
            if (!_answered && Time.unscaledTime >= _endTime) _layer.Close(); // ran out: cancelled
        }

        private sealed class Ticker : MonoBehaviour
        {
            internal UIConfirmDialog Owner;
            private void Update() => Owner.Tick();
        }
    }
}
