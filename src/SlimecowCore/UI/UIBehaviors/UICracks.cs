using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Slimecow.Core.UI
{
    // Boom's cracks over any image (Mistress's slime roles: Boom = danger): her UI_Overlay_BoomCracks, tinted yellow with
    // a soft dark shadow, tiled at its own scale (not stretched), clipped to the image's own shape (a stencil mask with
    // the same sprite), revealed from the centre outward (a centred clip whose width is the reveal). Drawn above the
    // image's art, under its text (the first child). Two uses:
    //  - driven: hold buttons call SetReveal with their progress;
    //  - on hover: click buttons (the window's Esc keycap) spread them in while hovered and pull them back on exit.
    // [CHANGED] 2026-11-29: new (Mistress); back from KitCracks, first inside UIHoldButton, shared now that the Esc
    // keycap uses it too. The pattern is centred on the image (the old one pinned the texture's dense corner).
    // [SOURCE] Our old KitCracks; Unity UI Mask (stencil) + RectMask2D + tiled Image.
    // [PERFORMANCE] Two tiled images and a mask per image. A small Ticker runs per frame only while a hover reveal is
    //               moving (~0.12 s); the component itself stays enabled for pointer events (an off component gets none).

    /// <summary>Boom cracks over an image, revealed from the centre. Add with <see cref="AddTo"/>.</summary>
    public sealed class UICracks : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private const float TileScale = 2f;        // a 512 px tile shows at 256 (old)
        private const float RevealSeconds = 0.12f; // hover in / out (old)
        private static readonly Color CrackColor = new Color32(0xFF, 0xFF, 0x00, 0xFF); // old BoomCracks yellow
        private static readonly Color ShadowColor = new Color(0f, 0f, 0f, 0.55f);
        private static readonly Vector2 ShadowOffset = new Vector2(2f, -2f);

        private RectTransform _host, _reveal, _cracks, _shadow;
        private Ticker _ticker;
        private bool _onHover;
        private float _shown, _target;

        /// <summary>
        /// Adds cracks over <paramref name="host"/>, clipped to its shape, under its other children (labels stay on
        /// top). <paramref name="onHover"/>: they spread in while hovered; otherwise call <see cref="SetReveal"/>.
        /// Without the crack art: nothing is shown (the library logs it). Null host: returns null.
        /// </summary>
        public static UICracks AddTo(Image host, bool onHover)
        {
            if (host == null) return null;
            var cracks = host.gameObject.AddComponent<UICracks>();
            cracks._host = host.rectTransform;
            cracks._onHover = onHover;

            var mask = new GameObject("Crack Mask", typeof(RectTransform)).AddComponent<Image>();
            mask.transform.SetParent(host.transform, false);
            mask.transform.SetAsFirstSibling(); // under the text
            mask.sprite = host.sprite;
            mask.type = host.type;
            mask.pixelsPerUnitMultiplier = host.pixelsPerUnitMultiplier;
            mask.preserveAspect = host.preserveAspect;
            mask.raycastTarget = false;
            UIStretch.Fill(mask.rectTransform);
            mask.gameObject.AddComponent<Mask>().showMaskGraphic = false;

            cracks._reveal = (RectTransform)new GameObject("Crack Reveal", typeof(RectTransform)).transform;
            cracks._reveal.SetParent(mask.transform, false);
            cracks._reveal.anchorMin = new Vector2(0.5f, 0f);
            cracks._reveal.anchorMax = new Vector2(0.5f, 1f);
            cracks._reveal.sizeDelta = Vector2.zero;
            cracks._reveal.gameObject.AddComponent<RectMask2D>();

            var sprite = UISpriteLibrary.Get(UISpriteLibrary.OverlayBoomCracks);
            if (sprite != null)
            {
                sprite.texture.wrapMode = TextureWrapMode.Repeat; // tiled past one texture
                cracks._shadow = Layer(cracks._reveal, sprite, "Crack Shadow", ShadowColor);
                cracks._cracks = Layer(cracks._reveal, sprite, "Cracks", CrackColor);
            }
            cracks._ticker = host.gameObject.AddComponent<Ticker>();
            cracks._ticker.Owner = cracks;
            cracks._ticker.enabled = false;
            cracks.SetReveal(0f);
            return cracks;
        }

        /// <summary>Shows the cracks from the centre outward: 0 = none, 1 = the whole width.</summary>
        public void SetReveal(float amount)
        {
            _shown = Mathf.Clamp01(amount);
            var size = _host.rect.size;
            _reveal.sizeDelta = new Vector2(size.x * _shown, 0f);
            if (_cracks != null)
            {
                _cracks.sizeDelta = _shadow.sizeDelta = size; // covers the host, centred on it
                _shadow.anchoredPosition = ShadowOffset;
            }
            _reveal.gameObject.SetActive(_shown > 0f);
        }

        public void OnPointerEnter(PointerEventData e) => Animate(1f);
        public void OnPointerExit(PointerEventData e) => Animate(0f);

        private void Animate(float target)
        {
            if (!_onHover) return;
            _target = target;
            _ticker.enabled = true;
        }

        // One frame of a hover reveal (called by the Ticker while it moves).
        private void Tick()
        {
            SetReveal(Mathf.MoveTowards(_shown, _target, Time.unscaledDeltaTime / RevealSeconds));
            if (Mathf.Approximately(_shown, _target)) _ticker.enabled = false;
        }

        // Hidden while hovered (e.g. its window closed): start clean next time.
        private void OnDisable()
        {
            if (!_onHover) return;
            _target = 0f;
            if (_ticker != null) _ticker.enabled = false;
            SetReveal(0f);
        }

        // One tiled crack layer, centred on the host.
        private static RectTransform Layer(Transform parent, Sprite sprite, string name, Color tint)
        {
            var image = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
            image.transform.SetParent(parent, false);
            image.sprite = sprite;
            image.type = Image.Type.Tiled;
            image.pixelsPerUnitMultiplier = TileScale;
            image.color = tint;
            image.raycastTarget = false;
            var rect = image.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            return rect;
        }

        private sealed class Ticker : MonoBehaviour
        {
            internal UICracks Owner;
            private void Update() => Owner.Tick();
        }
    }
}
