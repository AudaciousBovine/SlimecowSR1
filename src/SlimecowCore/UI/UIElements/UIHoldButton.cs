using System;
using InControl;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Slimecow.Core.Audio;
using Slimecow.Core.Foundation;
using Slimecow.Core.SettingsData;

namespace Slimecow.Core.UI
{
    // A hold-to-confirm button for destructive actions (Mistress's slime roles: Boom for danger): a Boom capsule (the
    // capsule button's size and text) that confirms only after being held for HoldSeconds. While held, Boom's cracks
    // spread from the centre outward and it shakes harder; when they reach the ends it pops (a big bounce) and the
    // action runs. Releasing (or leaving) early resets it. No press darkening: the cracks are the press feedback.
    // Disabled = the dimmed shade, ignores the mouse.
    // [CHANGED] 2026-11-29: new; back from KitHoldButton without its key (Mistress, option A: the key returns with
    // MenuKey). Cracks back the same day with Mistress's UI_Overlay_BoomCracks (replacing the stand-in dark fill), and
    // a bigger pop (Mistress). Used by the colour picker's Delete; Reset Options later.
    // [CHANGED] 2026-11-29: the cracks moved to the shared UICracks behaviour (the Esc keycap uses them too).
    // [SOURCE] Our old KitHoldButton; UICracks; the common "hold to confirm" pattern; UICapsuleButton for shape and text.
    // [PERFORMANCE] A small Ticker runs per frame only while held (one reveal width and a rotation); with a key, also
    //               while shown (one key read per frame). The
    //               button itself stays enabled: Unity sends pointer events only to enabled components (switching it
    //               off made Delete deaf, 2026-11-29). Cracks: UICracks (two tiled images and a mask).

    /// <summary>A hold-to-confirm Boom button. Build with <see cref="Add"/>.</summary>
    public sealed class UIHoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        /// <summary>Seconds to hold (Mistress: 1, as before).</summary>
        public const float HoldSeconds = 1f;
        private const float ShakeDegrees = 3f;   // at full progress
        private const float ShakeSpeed = 60f;
        private const float PopStrength = -15f;  // a UIBounce jiggle that grows first (Mistress: big, bombastic; was 5)
        private const float PopWobble = 0.1f;    // squash-and-stretch on the pop (the title logo uses 0.05)

        /// <summary>
        /// [CHANGED] 2026-12-03 (Mistress): the sound when the hold finishes (a SoundEffectLibrary name; null: none). Hold
        /// buttons delete or reset, so the Boom explosion by default.
        /// </summary>
        public string ConfirmSound = SoundEffectLibrary.DeleteFinish;
        /// <summary>[CHANGED] 2026-12-03 (Mistress): plays while held, stopped on release or when it finishes. Null: none.</summary>
        public string HoldSound = SoundEffectLibrary.HoldCharge;
        private SECTR_AudioCueInstance _holdPlaying;
        private bool _holdSoundOn;

        private Button _button;
        private UICracks _cracks;
        private UIBounce _bounce;
        private Action _onConfirm;
        private Ticker _ticker;
        private TextMeshProUGUI _label;
        private RectTransform _keycap;   // null: no key
        private MenuKey _key;            // null: mouse only
        private bool _pointerHeld;
        private bool _waitForRelease;    // after confirming, until mouse and key are let go
        private float _progress;

        /// <summary>[CHANGED] 2026-11-29: the button's text (e.g. "Reset Core Settings"); it shrinks to fit.</summary>
        public string Text
        {
            get => _label != null ? _label.text : "";
            set
            {
                if (_label == null) return;
                _label.text = value ?? "";
                // [CHANGED] 2026-12-02: keycap and text stay centred together
                if (_keycap != null) UICapsuleButton.CentreKeyAndLabel((RectTransform)transform, _keycap, _label);
            }
        }

        /// <summary>Whether it can be used (dimmed and ignoring the mouse when not).</summary>
        public bool Interactable
        {
            get => _button.interactable;
            set
            {
                UICapsuleButton.SetInteractable(_button, value); // [CHANGED] 2026-12-02: its keycap darkens too
                if (!value) ResetHold();
            }
        }

        /// <summary>
        /// Adds a hold button labelled <paramref name="text"/> under <paramref name="parent"/>, <paramref name="width"/>
        /// wide and <see cref="UICapsuleButton.Height"/> tall (also its layout size). Holding it (or
        /// <paramref name="key"/>, shown on a small keycap at its left; null = mouse only) calls
        /// <paramref name="onConfirm"/>. The key is ignored while typing. Not positioned. Never null.
        /// </summary>
        public static UIHoldButton Add(Transform parent, string text, float width, Action onConfirm, PlayerAction key = null)
        {
            const float height = UICapsuleButton.Height;
            float corners = UICapsuleButton.Corners(height);
            var image = UISpriteImage.Add(parent, "Hold " + text, UISpriteLibrary.Capsule, Color.white, corners);
            image.rectTransform.sizeDelta = new Vector2(width, height);
            var layout = image.gameObject.AddComponent<LayoutElement>();
            layout.minWidth = layout.preferredWidth = width;
            layout.minHeight = layout.preferredHeight = height;

            var hold = image.gameObject.AddComponent<UIHoldButton>();
            hold._onConfirm = onConfirm;
            hold._button = image.gameObject.AddComponent<Button>(); // hover / disabled shades only
            hold._button.targetGraphic = image;
            UIColorShades.ApplyStates(hold._button, ColorPresetLibrary.Get(ColorPresetLibrary.BoomSlime));
            var states = hold._button.colors;
            states.pressedColor = states.normalColor; // no press darkening: the cracks are the feedback (Mistress)
            hold._button.colors = states;

            hold._cracks = UICracks.AddTo(image, onHover: false); // driven by the hold
            var label = UICapsuleButton.AddLabel(image, text, height, UILabel.TextOnDark);
            hold._label = label;
            if (key != null) hold.AddKeycap(image, label, key);
            hold._bounce = UIBounce.AddTo(image.gameObject);
            hold._bounce.Lift = true;
            hold._bounce.Wobble = PopWobble;
            hold._ticker = image.gameObject.AddComponent<Ticker>();
            hold._ticker.Owner = hold;
            hold._ticker.enabled = hold._key != null; // per frame only while held; with a key, while shown (OnEnable)
            return hold;
        }

        // [CHANGED] 2026-11-29 (slice 4a): the key is back. A small darker-Boom keycap at the left shows it, the text
        // moves after it (left-aligned). Its name is read when built. [CHANGED] 2026-12-02: the keycap is
        // UICapsuleButton.AddKeycap (shared with the Back / Delete buttons).
        private void AddKeycap(Image button, TextMeshProUGUI label, PlayerAction key)
        {
            _key = new MenuKey(key, ignoreHeld: true);
            _keycap = UICapsuleButton.AddKeycap(button, label, MenuKeyLibrary.KeyName(key), ColorPresetLibrary.Get(ColorPresetLibrary.BoomSlime));
        }

        // With a key the hold is checked every frame while shown (the key can start it); without, only while pressed.
        private void OnEnable() { if (_key != null && _ticker != null) _ticker.enabled = true; }

        private void OnDisable()
        {
            _pointerHeld = false;
            _waitForRelease = false;
            ResetHold();
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (!_button.interactable || e.button != PointerEventData.InputButton.Left) return;
            _pointerHeld = true;
            _ticker.enabled = true;
        }

        public void OnPointerUp(PointerEventData e) => _pointerHeld = false;
        public void OnPointerExit(PointerEventData e) => _pointerHeld = false;

        // One frame (called by the Ticker): mouse or key held → the cracks grow; let go → back to rest.
        private void Tick()
        {
            bool keyHeld = _key != null && _key.IsHeld && !MenuKeyLibrary.TypingInTextField();
            if (_waitForRelease)
            {
                if (!_pointerHeld && !keyHeld) _waitForRelease = false;
                return;
            }
            if (!(_pointerHeld || keyHeld) || !_button.interactable) { ResetHold(); return; }

            if (_progress <= 0f) StartHoldSound(); // the hold begins
            _progress = Mathf.Min(1f, _progress + Time.unscaledDeltaTime / HoldSeconds);
            Show();
            if (_progress < 1f) return;

            ResetHold();
            _waitForRelease = true; // one confirm per hold
            _bounce.Jiggle(PopStrength);
            if (!string.IsNullOrEmpty(ConfirmSound)) SoundEffectLibrary.Play(ConfirmSound);
            try { _onConfirm?.Invoke(); }
            catch (Exception ex) { Main.Log.Error("UIHoldButton: the action failed: " + ex); }
        }

        // Back to rest: no cracks, no shake; the Ticker off unless a key keeps watch (or a release is awaited).
        private void ResetHold()
        {
            StopHoldSound();
            if (_progress > 0f || transform.localRotation != Quaternion.identity)
            {
                _progress = 0f;
                if (_cracks != null) Show();
            }
            if (_ticker != null && _key == null && !_waitForRelease && !_pointerHeld) _ticker.enabled = false;
        }

        private void StartHoldSound()
        {
            if (string.IsNullOrEmpty(HoldSound)) return;
            _holdSoundOn = SoundEffectLibrary.Start(HoldSound, out _holdPlaying);
        }

        private void StopHoldSound()
        {
            if (!_holdSoundOn) return;
            _holdSoundOn = false;
            SoundEffectLibrary.Stop(_holdPlaying);
        }

        private void Show()
        {
            _cracks.SetReveal(_progress);
            float angle = _progress > 0f ? Mathf.Sin(Time.unscaledTime * ShakeSpeed) * ShakeDegrees * _progress : 0f;
            transform.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        // Runs the hold per frame; enabled only while held (or, with a key, while shown).
        private sealed class Ticker : MonoBehaviour
        {
            internal UIHoldButton Owner;
            private void Update() => Owner.Tick();
        }
    }
}
