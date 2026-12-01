using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Slimecow.Core.SettingsData;

namespace Slimecow.Core.UI
{
    // Tooltips (Mistress): one shared tooltip on its own canvas in the Popups band (above every window), shown after a
    // short hover next to the mouse, or at once beside a control selected with keyboard / gamepad. Kept on screen.
    // The box is the window pink's panel shade (Mistress), black text, never taking the mouse from what's under it.
    // Attach with AddTo: a trigger on any element (the Settings rows use the whole row).
    // [CHANGED] 2026-11-29: new; back from KitTooltip / KitTooltipTrigger. One tooltip on the Popups band instead of
    // one per canvas; the "borrowed panel" mode (the Continue save card) returns with the Continue tooltip.
    // [SOURCE] Our old KitTooltip; Unity EventSystem pointer enter / exit and select / deselect; TMP GetPreferredValues.
    // [CHANGED] 2026-11-29 (Mistress): a hover tooltip follows the mouse (keyboard / gamepad ones stay beside their
    // control).
    // [PERFORMANCE] The delay is a short coroutine while hovering. While a hover tooltip shows, a small Follower moves
    //               it each frame (one mouse read and a clamp); off otherwise. Text and size are set once per showing.

    /// <summary>The shared tooltip. Attach tooltips to elements with <see cref="AddTo"/>.</summary>
    public sealed class UITooltip : MonoBehaviour
    {
        /// <summary>Hover time before it shows (Mistress: 0.4 s).</summary>
        public const float Delay = 0.4f;
        private const string RootName = "Slimecow Tooltip";
        private const float MaxWidth = 400f;
        private const float Padding = 12f;
        private const float TargetGap = 12f;
        private const float OutlineWidth = 3f;     // Mistress: a small white outline (tabs 4, windows 6)
        private const float SlotArtCorner = 28f;   // the slot sprite's corner border, in art pixels
        private static readonly Vector2 CursorOffset = new Vector2(16f, -20f);

        private static UITooltip _instance;

        private RectTransform _canvasRect, _box;
        private TextMeshProUGUI _text;
        private Coroutine _pending;
        private object _owner; // the trigger it's shown for (only that one hides it on disable)
        private Follower _follower;

        /// <summary>
        /// Gives <paramref name="element"/> a tooltip with <paramref name="text"/> (hover, or keyboard / gamepad
        /// selection). Empty text or a null element adds nothing.
        /// </summary>
        public static void AddTo(GameObject element, string text)
        {
            if (element == null || string.IsNullOrEmpty(text)) return;
            element.AddComponent<Trigger>().Text = text;
        }

        /// <summary>
        /// [CHANGED] 2026-11-29: changes <paramref name="element"/>'s tooltip text (adds one if it has none). Null element
        /// is ignored; empty text removes nothing but shows nothing.
        /// </summary>
        public static void SetText(GameObject element, string text)
        {
            if (element == null) return;
            var trigger = element.GetComponent<Trigger>();
            if (trigger == null) trigger = element.AddComponent<Trigger>();
            trigger.Text = text;
        }

        // The shared tooltip, built on first use, scaled like the element's canvas (all ours copy the game's scaler).
        private static UITooltip Get(Transform element)
        {
            if (_instance != null) return _instance;
            var from = element.GetComponentInParent<Canvas>();
            var canvas = UILayerCanvas.Create(RootName, UIBand.Popups, from != null ? from.rootCanvas : null);
            Destroy(canvas.GetComponent<GraphicRaycaster>()); // never takes clicks
            _instance = canvas.gameObject.AddComponent<UITooltip>();
            _instance.Build((RectTransform)canvas.transform);
            return _instance;
        }

        private void Build(RectTransform canvasRect)
        {
            _canvasRect = canvasRect;
            // A holder that's placed and sized; inside it the outline (behind) and the box fill it, so both follow.
            _box = (RectTransform)new GameObject("Tooltip", typeof(RectTransform)).transform;
            _box.SetParent(canvasRect, false);
            _box.anchorMin = _box.anchorMax = new Vector2(0.5f, 0.5f);
            var pink = ColorPresetLibrary.Get(ColorPresetLibrary.PinkSlime);
            var box = UISpriteImage.Add(_box, "Box", UISpriteLibrary.Slot, UIColorShades.Panel(pink), UIStyle.CornersSmall);
            box.raycastTarget = false;
            UIStretch.Fill(box.rectTransform);
            // [CHANGED] 2026-11-29 (Mistress): a small white outline.
            UIOutline.Behind(box, ColorPresetLibrary.Get(ColorPresetLibrary.White), OutlineWidth, SlotArtCorner / UIStyle.CornersSmall);
            _text = UILabel.Add(_box, "", UIStyle.SmallSize, UILabel.TextOnLight, TextAlignmentOptions.TopLeft);
            _text.enableWordWrapping = true;
            UIStretch.Fill(_text.rectTransform, Padding, Padding, Padding, Padding);
            _box.gameObject.SetActive(false);
            _follower = gameObject.AddComponent<Follower>();
            _follower.Owner = this;
            _follower.enabled = false;
        }

        // After the delay, at the mouse.
        private void ShowAtCursor(object owner, string text)
        {
            Hide(null);
            _owner = owner;
            _pending = StartCoroutine(ShowLater(text));
        }

        private IEnumerator ShowLater(string text)
        {
            yield return new WaitForSecondsRealtime(Delay);
            _pending = null;
            Fill(text);
            FollowMouse();
            _follower.enabled = true;
        }

        // At the mouse (called each frame while a hover tooltip shows).
        private void FollowMouse()
        {
            Vector2 mouse;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, Input.mousePosition, null, out mouse);
            Place(mouse + CursorOffset);
        }

        // At once, to the right of target (keyboard / gamepad).
        private void ShowBeside(object owner, RectTransform target, string text)
        {
            Hide(null);
            _owner = owner;
            Fill(text);
            var corners = new Vector3[4];
            target.GetWorldCorners(corners);
            Vector2 topRight = _canvasRect.InverseTransformPoint(corners[2]);
            Place(topRight + new Vector2(TargetGap, 0f));
        }

        /// <summary>Hides it (only if it's shown for <paramref name="owner"/>; null = whoever).</summary>
        private void Hide(object owner)
        {
            if (owner != null && owner != _owner) return;
            if (_pending != null) { StopCoroutine(_pending); _pending = null; }
            if (_follower != null) _follower.enabled = false;
            _owner = null;
            if (_box != null) _box.gameObject.SetActive(false);
        }

        // Text and size: as wide as the text needs, at most MaxWidth, wrapping beyond.
        private void Fill(string text)
        {
            _text.text = text;
            float inner = MaxWidth - 2f * Padding;
            float width = Mathf.Min(_text.GetPreferredValues(text, inner, 0f).x, inner);
            float height = _text.GetPreferredValues(text, width, 0f).y;
            _box.sizeDelta = new Vector2(width + 2f * Padding, height + 2f * Padding);
            _box.gameObject.SetActive(true);
        }

        // Its top-left corner at topLeft (canvas-local), kept inside the screen.
        private void Place(Vector2 topLeft)
        {
            var size = _box.sizeDelta;
            var bounds = _canvasRect.rect;
            float x = Mathf.Clamp(topLeft.x, bounds.xMin, bounds.xMax - size.x);
            float y = Mathf.Clamp(topLeft.y, bounds.yMin + size.y, bounds.yMax);
            _box.pivot = new Vector2(0f, 1f);
            _box.anchoredPosition = new Vector2(x, y);
        }

        // Moves a hover tooltip with the mouse; enabled only while one shows.
        private sealed class Follower : MonoBehaviour
        {
            internal UITooltip Owner;
            private void Update() => Owner.FollowMouse();
        }

        // Shows its element's text on hover (after the delay) or keyboard / gamepad selection.
        private sealed class Trigger : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
        {
            internal string Text;

            public void OnPointerEnter(PointerEventData e) { if (!string.IsNullOrEmpty(Text)) Get(transform).ShowAtCursor(this, Text); }
            public void OnPointerExit(PointerEventData e) { if (_instance != null) _instance.Hide(this); }

            // Keyboard / gamepad only: a mouse click also selects, which flashed it (e.g. as a dropdown opened).
            public void OnSelect(BaseEventData e)
            {
                if (e is PointerEventData || string.IsNullOrEmpty(Text)) return;
                Get(transform).ShowBeside(this, (RectTransform)transform, Text);
            }

            public void OnDeselect(BaseEventData e) { if (_instance != null) _instance.Hide(this); }
            private void OnDisable() { if (_instance != null) _instance.Hide(this); } // e.g. page switched while hovering
        }
    }
}
