using System;
using InControl;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SlimecowCore.UI.Kit
{
    // [CHANGED] Hold-to-confirm button for destructive actions (Mistress): hold the mouse on it, or hold its key, and
    // a darker shade fills it from the left; when full the action runs. Releasing early resets it. A keycap in the
    // same darker shade shows the key. The key is ignored while the player types in a text field.
    // [SOURCE] Common "hold to confirm" UI pattern; Unity Selectable for hover / press colours; RectMask2D clipping.
    // [PERFORMANCE] Update runs while the button is active (one key read; nothing else unless held). The fill only
    //          changes while held or resetting.

    /// <summary>A capsule button that confirms by holding (mouse or its key) for <see cref="HoldSeconds"/>.</summary>
    public sealed class KitHoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public const float HoldSeconds = 1f;

        private Selectable _selectable;
        private CanvasGroup _group;
        private RectTransform _fillMask;
        private MenuKey _key;
        private Action _onConfirm;
        private bool _pointerHeld;
        private bool _waitForRelease; // after confirming, until mouse and key are released
        private float _progress;

        /// <summary>Whether it can be used (dimmed when not).</summary>
        public bool Interactable
        {
            get => _selectable.interactable;
            set
            {
                _selectable.interactable = value;
                _group.alpha = value ? 1f : 0.5f;
                if (!value) SetProgress(0f);
            }
        }

        /// <summary>
        /// Creates the button. <paramref name="key"/> (may be null) can be held instead of the mouse; its key name is
        /// shown on a keycap at the left.
        /// </summary>
        public static KitHoldButton Create(Transform parent, string text, Color tint, Color textColor, PlayerAction key,
                                           Action onConfirm, float width)
        {
            var image = Kit.Picture(parent, "HoldButton " + text, UiSprites.Capsule, tint, UiStyle.CornersCapsule);
            Kit.Layout(image, width, UiStyle.RowHeight);
            var button = image.gameObject.AddComponent<KitHoldButton>();
            button._selectable = image.gameObject.AddComponent<Selectable>();
            button._selectable.targetGraphic = image;
            UiStyle.ApplyVanillaTransition(button._selectable);
            // [CHANGED] No press darkening: while held, the fill shows the progress instead (Mistress).
            var colors = button._selectable.colors;
            colors.pressedColor = colors.normalColor;
            button._selectable.colors = colors;
            button._group = image.gameObject.AddComponent<CanvasGroup>();
            button._onConfirm = onConfirm;
            button._key = key != null ? new MenuKey(key) : null;

            // Fill: a full-size darker capsule, revealed from the left by a growing clip rect.
            button._fillMask = Kit.NewRect(image.transform, "Fill Mask");
            button._fillMask.anchorMin = Vector2.zero;
            button._fillMask.anchorMax = new Vector2(0f, 1f);
            button._fillMask.pivot = new Vector2(0f, 0.5f);
            button._fillMask.offsetMin = button._fillMask.offsetMax = Vector2.zero;
            button._fillMask.gameObject.AddComponent<RectMask2D>();
            var fill = Kit.Picture(button._fillMask, "Fill", UiSprites.Capsule, UiStyle.Darker(tint), UiStyle.CornersCapsule);
            var fr = fill.rectTransform;
            fr.anchorMin = Vector2.zero;
            fr.anchorMax = new Vector2(0f, 1f);
            fr.pivot = new Vector2(0f, 0.5f);
            fr.offsetMin = Vector2.zero;
            fr.offsetMax = new Vector2(width, 0f);
            fill.raycastTarget = false;

            // [CHANGED] With a key: keycap at the left (UiStyle.ButtonKeycapInset), text left-aligned a fixed gap after
            // it (UiStyle.ButtonKeycapGap). Without: text centred.
            float labelLeft = 0f;
            var align = TextAlignmentOptions.Center;
            if (key != null)
            {
                var cap = KeyCap.Create(image.transform, MenuKeys.KeyName(key), KeyCapSize.Small, UiStyle.Darker(tint), textColor);
                var cr = (RectTransform)cap.transform;
                cr.anchorMin = cr.anchorMax = new Vector2(0f, 0.5f);
                cr.pivot = new Vector2(0f, 0.5f);
                cr.anchoredPosition = new Vector2(UiStyle.ButtonKeycapInset, 2f); // on the capsule face, above its lip
                labelLeft = UiStyle.ButtonKeycapInset + cr.sizeDelta.x + UiStyle.ButtonKeycapGap;
                align = TextAlignmentOptions.MidlineLeft;
            }

            var label = Kit.Label(image.transform, text, UiStyle.BodySize, textColor, align);
            Kit.Fill(label.rectTransform, labelLeft, 6f, 0f, 0f);
            return button;
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Left) _pointerHeld = true;
        }

        public void OnPointerUp(PointerEventData e) => _pointerHeld = false;

        public void OnPointerExit(PointerEventData e) => _pointerHeld = false;

        private void OnDisable()
        {
            _pointerHeld = false;
            SetProgress(0f);
        }

        private void Update()
        {
            bool keyHeld = _key != null && _key.IsHeld && !MenuKeys.TypingInTextField();
            bool holding = (_pointerHeld || keyHeld) && _selectable.interactable;

            if (_waitForRelease)
            {
                if (!_pointerHeld && !keyHeld) _waitForRelease = false;
                return;
            }
            if (!holding)
            {
                if (_progress > 0f) SetProgress(0f);
                return;
            }

            SetProgress(_progress + Time.unscaledDeltaTime / HoldSeconds);
            if (_progress < 1f) return;

            SetProgress(0f);
            _waitForRelease = true;
            try { _onConfirm?.Invoke(); }
            catch (Exception ex) { Main.Log.Error("KitHoldButton: confirm action failed: " + ex); }
        }

        private void SetProgress(float value)
        {
            _progress = Mathf.Clamp01(value);
            if (_fillMask != null) _fillMask.anchorMax = new Vector2(_progress, 1f);
        }
    }
}
