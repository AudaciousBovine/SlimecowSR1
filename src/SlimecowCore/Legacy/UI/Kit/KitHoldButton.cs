using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using InControl;

namespace SlimecowCore.UI.Kit
{
    // [CHANGED] Hold-to-confirm button for destructive actions, in the Boom slime's look (Mistress, slime roles): hold
    // the mouse on it, or hold its key; Boom's cracks spread from the centre outward and the button shakes harder; when
    // full it "pops" (quick scale burst) and the action runs. Releasing early resets it. A keycap in a darker Boom shows
    // the key. The key is ignored while the player types in a text field.
    // [SOURCE] Common "hold to confirm" UI pattern; Unity Selectable for hover colours; KitCracks for the cracks.
    // [PERFORMANCE] Update runs while the button is active (one key read; nothing else unless held). While held: one
    //               clip width and a rotation per frame.

    /// <summary>A Boom capsule button that confirms by holding (mouse or its key) for <see cref="HoldSeconds"/>.</summary>
    public sealed class KitHoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public const float HoldSeconds = 1f;
        private const float ShakeDegrees = 3f, ShakeSpeed = 60f; // at full progress
        private const float PopScale = 1.15f, PopSeconds = 0.18f;

        private Selectable _selectable;
        private CanvasGroup _group;
        private KitCracks _cracks;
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
        /// Creates the button in the Boom look. <paramref name="key"/> (may be null) can be held instead of the mouse;
        /// its key name is shown on a keycap at the left.
        /// </summary>
        public static KitHoldButton Create(Transform parent, string text, PlayerAction key, Action onConfirm, float width)
        {
            var slime = SlimeColors.Boom;
            var image = Kit.Picture(parent, "HoldButton " + text, UiSprites.Capsule, Color.white, UiStyle.CornersCapsule);
            Kit.Layout(image, width, UiStyle.RowHeight);
            var button = image.gameObject.AddComponent<KitHoldButton>();
            button._selectable = image.gameObject.AddComponent<Selectable>();
            button._selectable.targetGraphic = image;
            UiStyle.ApplySlimeTransition(button._selectable, slime);
            // No press darkening: while held, the cracks show the progress instead (Mistress).
            var colors = button._selectable.colors;
            colors.pressedColor = colors.highlightedColor;
            button._selectable.colors = colors;
            button._group = image.gameObject.AddComponent<CanvasGroup>();
            button._onConfirm = onConfirm;
            button._key = key != null ? new MenuKey(key) : null;
            button._cracks = KitCracks.AddTo(image, onHover: false); // driven by the hold

            // With a key: keycap at the left, text left-aligned after it. Without: text centred.
            float labelLeft = 0f;
            var align = TextAlignmentOptions.Center;
            if (key != null)
            {
                labelLeft = KeyCap.PlaceInButton(image.transform, MenuKeys.KeyName(key), slime.Regular, UiStyle.TextLight);
                align = TextAlignmentOptions.MidlineLeft;
            }

            var label = Kit.Label(image.transform, text, UiStyle.BodySize, UiStyle.TextLight, align);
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
            transform.localScale = Vector3.one;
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
            StartCoroutine(Pop());
            try { _onConfirm?.Invoke(); }
            catch (Exception ex) { Main.Log.Error("KitHoldButton: confirm action failed: " + ex); }
        }

        // Cracks spread with the progress; the shake grows with it (rotation: layout doesn't own it).
        private void SetProgress(float value)
        {
            _progress = Mathf.Clamp01(value);
            if (_cracks != null) _cracks.SetReveal(_progress);
            float angle = _progress > 0f ? Mathf.Sin(Time.unscaledTime * ShakeSpeed) * ShakeDegrees * _progress : 0f;
            transform.localEulerAngles = new Vector3(0f, 0f, angle);
        }

        // The "boom": a quick scale burst and back.
        private IEnumerator Pop()
        {
            for (float t = 0f; t < PopSeconds; t += Time.unscaledDeltaTime)
            {
                float s = 1f + (PopScale - 1f) * Mathf.Sin(t / PopSeconds * Mathf.PI);
                transform.localScale = new Vector3(s, s, 1f);
                yield return null;
            }
            transform.localScale = Vector3.one;
        }
    }

    // [CHANGED] Boom's cracks over any image (Mistress): UI_Overlay_BoomCracks (SR1's crack mask as white + alpha), tinted
    // UiStyle.BoomCracks, tiled at its own scale (not stretched), clipped to the image's own shape (a stencil Mask with
    // the same sprite), revealed from the centre outward (a centred RectMask2D whose width follows the reveal).
    // Two uses: driven (hold buttons call SetReveal) or onHover (click buttons: cracks spread in on hover, retract on exit).
    // [SOURCE] Unity UI Mask + RectMask2D; tiled Image.
    // [PERFORMANCE] Two extra images per button. Update is a single bool check when idle; hover mode animates only
    //               while the reveal changes (~0.12 s).

    /// <summary>Boom cracks over an image, revealed from the centre.</summary>
    public sealed class KitCracks : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private const string CracksSprite = "UI_Overlay_BoomCracks";
        private const float TileScale = 2f;       // pixelsPerUnitMultiplier: a 512 px tile shows at ~256 px (Mistress: 2x)
        private const float TilePixels = 512f / TileScale; // one tile on screen
        // [CHANGED] The texture's centre is faded (Mistress): the pattern is pinned so the host's bottom-right corner shows
        // the texture's bottom-right corner, where the cracks are dense.
        private static readonly Vector2 ShadowOffset = new Vector2(2f, -2f); // dark copy under the yellow, for contrast
        private static readonly Color ShadowColor = new Color(0f, 0f, 0f, 0.55f);
        private const float RevealSeconds = 0.12f; // hover in / out

        private RectTransform _host, _reveal, _crack, _shadow;
        private Image _hostImage, _mask;
        private bool _onHover;
        private float _shown, _target;

        /// <summary>
        /// Adds cracks under <paramref name="host"/>'s other children (labels, keycaps stay on top).
        /// <paramref name="onHover"/>: spread in while hovered; otherwise call <see cref="SetReveal"/>.
        /// </summary>
        public static KitCracks AddTo(Image host, bool onHover)
        {
            var cracks = host.gameObject.AddComponent<KitCracks>();
            cracks._host = host.rectTransform;
            cracks._onHover = onHover;

            var mask = Kit.NewRect(host.transform, "Crack Mask").gameObject.AddComponent<Image>();
            cracks._hostImage = host;
            cracks._mask = mask;
            cracks.SyncShape();
            mask.raycastTarget = false;
            Kit.Fill(mask.rectTransform, 0f, 0f, 0f, 0f);
            mask.gameObject.AddComponent<Mask>().showMaskGraphic = false; // clip to the host's own shape
            mask.transform.SetAsFirstSibling();

            cracks._reveal = Kit.NewRect(mask.transform, "Crack Reveal");
            cracks._reveal.anchorMin = new Vector2(0.5f, 0f);
            cracks._reveal.anchorMax = new Vector2(0.5f, 1f);
            cracks._reveal.pivot = new Vector2(0.5f, 0.5f);
            cracks._reveal.sizeDelta = Vector2.zero;
            cracks._reveal.gameObject.AddComponent<RectMask2D>();

            cracks._shadow = Layer(cracks._reveal, "Crack Shadow", ShadowColor);
            cracks._crack = Layer(cracks._reveal, "Cracks", UiStyle.BoomCracks);
            cracks.SetReveal(0f);
            return cracks;
        }

        // One tiled crack layer; SetReveal sizes and places it.
        private static RectTransform Layer(Transform parent, string name, Color tint)
        {
            var image = Kit.NewRect(parent, name).gameObject.AddComponent<Image>();
            image.sprite = UiSprites.Get(CracksSprite);
            image.type = Image.Type.Tiled;
            image.pixelsPerUnitMultiplier = TileScale;
            image.color = tint;
            image.raycastTarget = false;
            var rect = image.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f); // the reveal's centre = the host's centre
            rect.pivot = new Vector2(1f, 0f);                          // placed by its bottom-right corner
            return rect;
        }

        /// <summary>
        /// [CHANGED] Switches the cracks on / off (e.g. Icons mode: no cracks). Switching on re-reads the host's shape, in
        /// case its sprite changed meanwhile.
        /// </summary>
        public bool Active
        {
            get => enabled;
            set
            {
                if (value) SyncShape();
                else { _target = 0f; _animating = false; SetReveal(0f); }
                enabled = value;
            }
        }

        // The clip shape = the host's current sprite and settings.
        private void SyncShape()
        {
            _mask.sprite = _hostImage.sprite;
            _mask.type = _hostImage.type;
            _mask.pixelsPerUnitMultiplier = _hostImage.pixelsPerUnitMultiplier;
            _mask.preserveAspect = _hostImage.preserveAspect;
        }

        /// <summary>Shows the cracks from the centre outward: 0 = none, 1 = the whole width.</summary>
        public void SetReveal(float amount)
        {
            _shown = Mathf.Clamp01(amount);
            var size = _host.rect.size;
            _reveal.sizeDelta = new Vector2(size.x * _shown, 0f);
            // Whole tiles covering the host, ending at its bottom-right corner: tiling starts at the layer's bottom-left,
            // so a whole number of tiles puts a tile's bottom-right (the texture's) exactly there.
            var tiles = new Vector2(Mathf.Ceil(size.x / TilePixels) * TilePixels, Mathf.Ceil(size.y / TilePixels) * TilePixels);
            var corner = new Vector2(size.x * 0.5f, -size.y * 0.5f);
            _crack.sizeDelta = _shadow.sizeDelta = tiles;
            _crack.anchoredPosition = corner;
            _shadow.anchoredPosition = corner + ShadowOffset;
            _reveal.gameObject.SetActive(_shown > 0f);
        }

        public void OnPointerEnter(PointerEventData e) => Animate(1f);
        public void OnPointerExit(PointerEventData e) => Animate(0f);

        // Stays enabled: Unity sends pointer events only to enabled components. Update returns at once when idle.
        private void Animate(float target)
        {
            if (!_onHover) return;
            _target = target;
            _animating = true;
        }

        private void Update()
        {
            if (!_animating) return;
            SetReveal(Mathf.MoveTowards(_shown, _target, Time.unscaledDeltaTime / RevealSeconds));
            if (Mathf.Approximately(_shown, _target)) _animating = false;
        }

        private void OnDisable()
        {
            if (!_onHover) return; // hidden while hovered (e.g. window closed): start clean next time
            _target = 0f;
            _animating = false;
            SetReveal(0f);
        }

        private bool _animating;
    }
}
