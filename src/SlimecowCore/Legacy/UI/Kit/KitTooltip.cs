using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SlimecowCore.UI.Kit
{
    // [CHANGED] Tooltips for the UI kit: one shared tooltip per canvas (created on first use, reused), shown after a
    // short delay next to the mouse, or immediately beside a control selected with keyboard / gamepad. Kept on screen.
    // [SOURCE] Unity EventSystem pointer enter / exit and select / deselect events; TMP GetPreferredValues for sizing.
    // [PERFORMANCE] No per-frame work: the tooltip doesn't follow the cursor; the delay is a short coroutine that only
    //          runs while hovering. Showing = set text, size, position.

    /// <summary>The shared tooltip of one canvas. Use <see cref="Kit.AddTooltip"/> to attach tooltips to elements.</summary>
    public sealed class KitTooltip : MonoBehaviour
    {
        public const float Delay = 0.4f;          // Mistress's choice
        private const float MaxWidth = 400f;
        private const float Padding = 12f;
        private static readonly Vector2 CursorOffset = new Vector2(16f, -20f);
        private const float TargetGap = 12f;

        private RectTransform _canvasRect;
        private RectTransform _rect;
        private Image _box;
        private TextMeshProUGUI _text;
        private Coroutine _pending;
        // [CHANGED] Content mode (Mistress: the Continue button shows a save card): a borrowed panel is shown instead of
        // text, on its own (no box), and handed back to where it came from when hidden.
        private RectTransform _content;
        private Transform _contentHome;

        /// <summary>The tooltip for the canvas containing <paramref name="element"/> (created on first use). Null if no canvas.</summary>
        public static KitTooltip For(Transform element)
        {
            var canvas = element.GetComponentInParent<Canvas>();
            if (canvas == null) return null;
            canvas = canvas.rootCanvas;
            return canvas.GetComponent<KitTooltip>() ?? Create(canvas);
        }

        private static KitTooltip Create(Canvas canvas)
        {
            var tooltip = canvas.gameObject.AddComponent<KitTooltip>();
            tooltip._canvasRect = (RectTransform)canvas.transform;

            var box = Kit.Picture(canvas.transform, "Tooltip", UiSprites.Slot, UiStyle.MenuWhite, UiStyle.CornersSmall * 2f);
            box.raycastTarget = false; // never steals hover from what's underneath
            tooltip._box = box;
            tooltip._rect = box.rectTransform;
            tooltip._rect.anchorMin = tooltip._rect.anchorMax = new Vector2(0.5f, 0.5f);

            tooltip._text = Kit.Label(box.transform, "", UiStyle.SmallSize, UiStyle.TextDark, TextAlignmentOptions.TopLeft);
            tooltip._text.enableWordWrapping = true;
            Kit.Fill(tooltip._text.rectTransform, Padding, Padding, Padding, Padding);

            // [CHANGED] Own sorting canvas above everything, incl. TMP dropdown lists (Mistress: it drew under them).
            // Set while the box is still active (a nested canvas can drop overrideSorting set while inactive).
            var sorting = box.gameObject.AddComponent<Canvas>();
            sorting.overrideSorting = true;
            sorting.sortingOrder = UiStyle.TooltipSorting;

            box.gameObject.SetActive(false);
            return tooltip;
        }

        /// <summary>Shows <paramref name="text"/> next to the mouse after <see cref="Delay"/>.</summary>
        public void ShowAtCursor(string text) => ShowAtCursor(text, null);

        /// <summary>
        /// [CHANGED] Shows <paramref name="content"/> (a panel with a fixed size, owned by the caller) next to the mouse
        /// after <see cref="Delay"/>, on its own. It is borrowed and returned to its parent, inactive, when hidden.
        /// Its graphics should not be raycast targets (it would take the hover from the element underneath).
        /// </summary>
        public void ShowContentAtCursor(RectTransform content) => ShowAtCursor(null, content);

        /// <summary>Shows <paramref name="text"/> immediately beside <paramref name="target"/> (keyboard / gamepad).</summary>
        public void ShowBeside(RectTransform target, string text) => ShowBeside(target, text, null);

        /// <summary>[CHANGED] Shows <paramref name="content"/> immediately beside <paramref name="target"/> (see above).</summary>
        public void ShowContentBeside(RectTransform target, RectTransform content) => ShowBeside(target, null, content);

        private void ShowAtCursor(string text, RectTransform content)
        {
            CancelPending();
            _pending = StartCoroutine(ShowLater(text, content));
        }

        private void ShowBeside(RectTransform target, string text, RectTransform content)
        {
            CancelPending();
            Fill(text, content);
            var corners = new Vector3[4];
            target.GetWorldCorners(corners); // overlay canvas: world = screen
            Vector2 right = Local(new Vector2(corners[2].x, (corners[0].y + corners[1].y) / 2f));
            Vector2 left = Local(new Vector2(corners[0].x, (corners[0].y + corners[1].y) / 2f));
            Place(right + new Vector2(TargetGap, 0f), new Vector2(0f, 0.5f), left - new Vector2(TargetGap, 0f));
        }

        public void Hide()
        {
            CancelPending();
            ReleaseContent();
            if (_rect != null) _rect.gameObject.SetActive(false);
        }

        private IEnumerator ShowLater(string text, RectTransform content)
        {
            yield return new WaitForSecondsRealtime(Delay); // real time: works while the game is paused
            _pending = null;
            Fill(text, content);
            Vector2 cursor = Local(Input.mousePosition);
            Place(cursor + CursorOffset, new Vector2(0f, 1f), cursor - CursorOffset);
        }

        // Text: sets it and sizes the box (natural width up to MaxWidth, then wrapped height).
        // [CHANGED] Content: borrows the panel and takes its size; the box itself isn't drawn.
        private void Fill(string text, RectTransform content)
        {
            ReleaseContent();
            if (content != null) FillContent(content);
            else
            {
                _box.enabled = true;
                _text.gameObject.SetActive(true);
                _text.text = text;
                float inner = Mathf.Min(_text.GetPreferredValues(text).x, MaxWidth);
                float height = _text.GetPreferredValues(text, inner, 0f).y;
                _rect.sizeDelta = new Vector2(inner + Padding * 2f, height + Padding * 2f);
            }
            _rect.SetAsLastSibling(); // on top of everything in the window
            _rect.gameObject.SetActive(true);
        }

        private void FillContent(RectTransform content)
        {
            var size = content.rect.size; // its own fixed size, before it is stretched into the box
            _content = content;
            _contentHome = content.parent;
            _box.enabled = false;
            _text.gameObject.SetActive(false);
            content.SetParent(_rect, false);
            Kit.Fill(content, 0f, 0f, 0f, 0f);
            _rect.sizeDelta = size;
            content.gameObject.SetActive(true);
        }

        // Hands borrowed content back (inactive, its own size again). Safe if it was destroyed meanwhile.
        private void ReleaseContent()
        {
            var content = _content;
            _content = null;
            if (content == null) return;
            var size = _rect.sizeDelta;
            content.gameObject.SetActive(false);
            if (_contentHome != null) content.SetParent(_contentHome, false);
            content.anchorMin = content.anchorMax = content.pivot = new Vector2(0.5f, 0.5f);
            content.sizeDelta = size;
            _contentHome = null;
        }

        // Places the box with the given pivot at `preferred`; flips to `alternative` (mirrored pivot) if it would
        // leave the canvas, then clamps inside.
        private void Place(Vector2 preferred, Vector2 pivot, Vector2 alternative)
        {
            Vector2 size = _rect.sizeDelta;
            Rect bounds = _canvasRect.rect;

            _rect.pivot = pivot;
            _rect.anchoredPosition = preferred;
            if (preferred.x + size.x * (1f - pivot.x) > bounds.xMax)
            {
                _rect.pivot = new Vector2(1f - pivot.x, pivot.y);
                _rect.anchoredPosition = new Vector2(alternative.x, _rect.anchoredPosition.y);
            }
            if (_rect.anchoredPosition.y - size.y * _rect.pivot.y < bounds.yMin)
            {
                _rect.pivot = new Vector2(_rect.pivot.x, 1f - _rect.pivot.y);
                _rect.anchoredPosition = new Vector2(_rect.anchoredPosition.x, alternative.y);
            }

            Vector2 p = _rect.anchoredPosition;
            p.x = Mathf.Clamp(p.x, bounds.xMin + size.x * _rect.pivot.x, bounds.xMax - size.x * (1f - _rect.pivot.x));
            p.y = Mathf.Clamp(p.y, bounds.yMin + size.y * _rect.pivot.y, bounds.yMax - size.y * (1f - _rect.pivot.y));
            _rect.anchoredPosition = p;
        }

        private Vector2 Local(Vector2 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, screen, null, out var local);
            return local;
        }

        private void CancelPending()
        {
            if (_pending != null) StopCoroutine(_pending);
            _pending = null;
        }
    }

    /// <summary>Shows a tooltip for its object: on mouse hover and/or on keyboard / gamepad selection.</summary>
    public sealed class KitTooltipTrigger : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        public string Text;
        public bool ShowOnHover = true;
        public bool ShowOnSelect = true;
        /// <summary>[CHANGED] Optional panel shown instead of <see cref="Text"/> (see KitTooltip.ShowContentAtCursor).</summary>
        public RectTransform Content;

        public void OnPointerEnter(PointerEventData e)
        {
            if (!ShowOnHover) return;
            var tooltip = KitTooltip.For(transform);
            if (tooltip == null) return;
            if (Content != null) tooltip.ShowContentAtCursor(Content);
            else if (!string.IsNullOrEmpty(Text)) tooltip.ShowAtCursor(Text);
        }

        public void OnPointerExit(PointerEventData e) { if (ShowOnHover) KitTooltip.For(transform)?.Hide(); }
        // [CHANGED] Keyboard / gamepad selection only: a mouse click also selects, which flashed the tooltip (e.g. as a
        // dropdown opened). Mouse users get the hover tooltip.
        public void OnSelect(BaseEventData e)
        {
            if (!ShowOnSelect || e is PointerEventData) return;
            var tooltip = KitTooltip.For(transform);
            if (tooltip == null) return;
            if (Content != null) tooltip.ShowContentBeside((RectTransform)transform, Content);
            else if (!string.IsNullOrEmpty(Text)) tooltip.ShowBeside((RectTransform)transform, Text);
        }
        public void OnDeselect(BaseEventData e) { if (ShowOnSelect) KitTooltip.For(transform)?.Hide(); }

        private void OnDisable() => KitTooltip.For(transform)?.Hide(); // e.g. page switched while hovering
    }
}
