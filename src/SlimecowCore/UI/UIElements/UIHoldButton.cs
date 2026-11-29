using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SlimecowCore
{
    // A hold-to-confirm button for destructive actions (Mistress's slime roles: Boom for danger): a Boom capsule (the
    // capsule button's size and text) that confirms only after being held for HoldSeconds. While held, Boom's cracks
    // spread from the centre outward and it shakes harder; when they reach the ends it pops (a big bounce) and the
    // action runs. Releasing (or leaving) early resets it. No press darkening: the cracks are the press feedback.
    // Disabled = the dimmed shade, ignores the mouse.
    // [CHANGED] 2026-11-29: new; back from KitHoldButton without its key (Mistress, option A: the key returns with
    // MenuKey). Cracks back the same day with Mistress's UI_Overlay_BoomCracks (replacing the stand-in dark fill), and
    // a bigger pop (Mistress). Used by the colour picker's Delete; Reset Options later.
    // [SOURCE] Our old KitHoldButton + KitCracks (yellow tiled cracks + shadow, clipped to the shape, revealed from the
    //          centre); the common "hold to confirm" pattern; UICapsuleButton for shape and text.
    // [PERFORMANCE] A small Ticker runs per frame only while held (one reveal width and a rotation); off otherwise. The
    //               button itself stays enabled: Unity sends pointer events only to enabled components (switching it
    //               off made Delete deaf, 2026-11-29). Cracks: two tiled images and a stencil mask per button.

    /// <summary>A hold-to-confirm Boom button. Build with <see cref="Add"/>.</summary>
    public sealed class UIHoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        /// <summary>Seconds to hold (Mistress: 1, as before).</summary>
        public const float HoldSeconds = 1f;
        private const float ShakeDegrees = 3f;   // at full progress
        private const float ShakeSpeed = 60f;
        private const float PopStrength = -15f;  // a UIBounce jiggle that grows first (Mistress: big, bombastic; was 5)
        private const float PopWobble = 0.1f;    // squash-and-stretch on the pop (the title logo uses 0.05)
        private const float CrackTileScale = 2f; // a 512 px tile shows at 256 (old)
        private static readonly Color CrackColor = new Color32(0xFF, 0xFF, 0x00, 0xFF); // old BoomCracks yellow
        private static readonly Color CrackShadowColor = new Color(0f, 0f, 0f, 0.55f);
        private static readonly Vector2 CrackShadowOffset = new Vector2(2f, -2f);

        private Button _button;
        private RectTransform _reveal;
        private UIBounce _bounce;
        private Action _onConfirm;
        private Ticker _ticker;
        private bool _held;
        private float _progress;

        /// <summary>Whether it can be used (dimmed and ignoring the mouse when not).</summary>
        public bool Interactable
        {
            get => _button.interactable;
            set
            {
                _button.interactable = value;
                if (!value) ResetHold();
            }
        }

        /// <summary>
        /// Adds a hold button labelled <paramref name="text"/> under <paramref name="parent"/>, <paramref name="width"/>
        /// wide and <see cref="UICapsuleButton.Height"/> tall (also its layout size). Holding it calls
        /// <paramref name="onConfirm"/>. Not positioned. Never null.
        /// </summary>
        public static UIHoldButton Add(Transform parent, string text, float width, Action onConfirm)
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

            hold._reveal = AddCracks(image, width, height);
            UICapsuleButton.AddLabel(image, text, height, UILabel.TextOnDark);
            hold._bounce = UIBounce.AddTo(image.gameObject);
            hold._bounce.Lift = true;
            hold._bounce.Wobble = PopWobble;
            hold._ticker = image.gameObject.AddComponent<Ticker>();
            hold._ticker.Owner = hold;
            hold._ticker.enabled = false; // per frame only while held
            return hold;
        }

        // Cracks over the button (under its text), clipped to its capsule shape by a stencil mask, inside a centred clip
        // whose width is the progress (so they spread from the centre). Returns that clip. Without the art: no cracks.
        private static RectTransform AddCracks(Image button, float width, float height)
        {
            var mask = UISpriteImage.Add(button.transform, "Crack Mask", UISpriteLibrary.Capsule, Color.white,
                                         button.pixelsPerUnitMultiplier);
            UIStretch.Fill(mask.rectTransform);
            mask.raycastTarget = false;
            mask.gameObject.AddComponent<Mask>().showMaskGraphic = false;

            var reveal = (RectTransform)new GameObject("Crack Reveal", typeof(RectTransform)).transform;
            reveal.SetParent(mask.transform, false);
            reveal.anchorMin = new Vector2(0.5f, 0f);
            reveal.anchorMax = new Vector2(0.5f, 1f);
            reveal.sizeDelta = Vector2.zero;
            reveal.gameObject.AddComponent<RectMask2D>();

            var sprite = UISpriteLibrary.Get(UISpriteLibrary.OverlayBoomCracks);
            if (sprite == null) return reveal; // logged by the library: the button still works, without cracks
            sprite.texture.wrapMode = TextureWrapMode.Repeat; // tiled past one texture
            CrackLayer(reveal, sprite, "Crack Shadow", CrackShadowColor, width, height, CrackShadowOffset);
            CrackLayer(reveal, sprite, "Cracks", CrackColor, width, height, Vector2.zero);
            return reveal;
        }

        // One tiled crack layer covering the whole button, centred on it (the reveal only shows its middle part).
        private static void CrackLayer(Transform parent, Sprite sprite, string name, Color tint, float width, float height,
                                       Vector2 offset)
        {
            var image = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
            image.transform.SetParent(parent, false);
            image.sprite = sprite;
            image.type = Image.Type.Tiled;
            image.pixelsPerUnitMultiplier = CrackTileScale;
            image.color = tint;
            image.raycastTarget = false;
            var rect = image.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = offset;
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (!_button.interactable || e.button != PointerEventData.InputButton.Left) return;
            _held = true;
            _ticker.enabled = true;
        }

        public void OnPointerUp(PointerEventData e) => ResetHold();
        public void OnPointerExit(PointerEventData e) => ResetHold();

        // One frame of holding (called by the Ticker).
        private void Tick()
        {
            if (!_held) { ResetHold(); return; }
            _progress = Mathf.Min(1f, _progress + Time.unscaledDeltaTime / HoldSeconds);
            Show();
            if (_progress < 1f) return;

            ResetHold();
            _bounce.Jiggle(PopStrength);
            try { _onConfirm?.Invoke(); }
            catch (Exception ex) { Main.Log.Error("UIHoldButton: the action failed: " + ex); }
        }

        // Back to rest: no cracks, no shake, the Ticker off.
        private void ResetHold()
        {
            _held = false;
            _progress = 0f;
            if (_reveal != null) Show();
            if (_ticker != null) _ticker.enabled = false;
        }

        private void Show()
        {
            float width = ((RectTransform)transform).rect.width;
            _reveal.sizeDelta = new Vector2(width * _progress, 0f);
            float angle = _progress > 0f ? Mathf.Sin(Time.unscaledTime * ShakeSpeed) * ShakeDegrees * _progress : 0f;
            transform.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        // Runs the hold per frame; enabled only while held.
        private sealed class Ticker : MonoBehaviour
        {
            internal UIHoldButton Owner;
            private void Update() => Owner.Tick();
        }
    }
}
