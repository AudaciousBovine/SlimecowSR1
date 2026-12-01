using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Slimecow.Core.SettingsData;

namespace Slimecow.Core.UI
{
    // [CHANGED] 2026-12-01: new (Mistress: feedback for the language export; reusable, modular: a look per context, a
    // header, a description and an icon). A short note that pops in at a screen corner / edge (the style's Position + Offset; top left by default) on the Popups
    // band (above every window), stays a few seconds and fades. One at a time: a new one replaces the current one.
    // A click dismisses it. Works while the game is paused (real time).
    // [SOURCE] UITooltip (Popups band, panel shade + white outline); UIBounce intro; general "toast" UI practice.
    // [PERFORMANCE] Built per Show (a handful of objects). While one shows, a coroutine waits (no per-frame work), then
    //               fades it over FadeSeconds (one alpha write per frame for that time only).

    /// <summary>Where toasts appear on screen.</summary>
    public enum UIToastPosition { TopLeft, Top, TopRight, BottomLeft, Bottom, BottomRight }

    /// <summary>The look of a toast, chosen per context (e.g. <see cref="Success"/>). Make your own for new contexts.</summary>
    public sealed class UIToastStyle
    {
        /// <summary>The card's fill.</summary>
        public Color Background;
        /// <summary>The outline around the card (alpha 0 = none).</summary>
        public Color Outline;
        /// <summary>Header text colour.</summary>
        public Color TitleColor;
        /// <summary>Description text colour.</summary>
        public Color TextColor;
        /// <summary>
        /// The icon's tint, multiplied into every pixel. White = the art as drawn (the built-in styles: icons are drawn in
        /// their own colours, Mistress); a colour only suits plain white icons.
        /// </summary>
        public Color IconTint;
        /// <summary>How long it stays before fading (seconds, real time).</summary>
        public float Seconds;
        /// <summary>
        /// [CHANGED] 2026-12-01 (Mistress: each context its own place, e.g. Slimepedia popups): the screen corner / edge
        /// it appears at. Default top left.
        /// </summary>
        public UIToastPosition Position = UIToastPosition.TopLeft;
        /// <summary>
        /// [CHANGED] 2026-12-01 (Mistress): moves it from its place, in pixels (x right, y up), on top of the 40 px margin
        /// from the screen's edges.
        /// </summary>
        public Vector2 Offset;

        public UIToastStyle(Color background, Color outline, Color titleColor, Color textColor, Color iconTint, float seconds)
        {
            Background = background;
            Outline = outline;
            TitleColor = titleColor;
            TextColor = textColor;
            IconTint = iconTint;
            Seconds = seconds;
        }

        private const float DefaultSeconds = 3f;

        // [CHANGED] 2026-12-01 (Mistress): icons untinted (white) in every built-in style; the icon itself says the context
        // (e.g. her green checkmark with its white outline).
        /// <summary>Neutral information: Pink's panel shade, white outline, black text.</summary>
        public static UIToastStyle Info => Make();

        /// <summary>Something worked (e.g. saved, exported). Same look as <see cref="Info"/>; pair it with a fitting icon.</summary>
        public static UIToastStyle Success => Make();

        /// <summary>Something went wrong: like <see cref="Info"/>, staying twice as long.</summary>
        public static UIToastStyle Warning
        {
            get
            {
                var style = Make();
                style.Seconds = DefaultSeconds * 2f;
                return style;
            }
        }

        // Built on use (the preset library is ready by then), so a caller may change its copy freely.
        private static UIToastStyle Make()
        {
            var pink = ColorPresetLibrary.Get(ColorPresetLibrary.PinkSlime);
            var white = ColorPresetLibrary.Get(ColorPresetLibrary.White);
            return new UIToastStyle(UIColorShades.Panel(pink), white, UILabel.TextOnLight, UILabel.TextOnLight, white, DefaultSeconds);
        }
    }

    /// <summary>A short note at the bottom of the screen. Show with <see cref="Show"/>.</summary>
    public sealed class UIToast : MonoBehaviour, IPointerClickHandler
    {
        private const string RootName = "Slimecow Toast";
        private const float Width = 560f;
        private const float Margin = 40f; // from the screen's edges (like the language selector)
        private const int Padding = 12;
        private const float IconSize = 48f;
        private const float IconTextGap = 8f;
        private const float OutlineWidth = 3f;   // like the tooltip (Mistress: tabs 4, windows 6)
        private const float SlotArtCorner = 28f; // the slot sprite's corner border, in art pixels
        private const float FadeSeconds = 0.25f;

        private static Canvas _canvas;
        private static UIToast _current;

        private CanvasGroup _group;
        private float _seconds;

        /// <summary>
        /// Shows a toast with <paramref name="title"/> and <paramref name="description"/> (either may be empty) and
        /// <paramref name="icon"/> (a <see cref="UISpriteLibrary"/> name; null = none), in <paramref name="style"/>
        /// (null = <see cref="UIToastStyle.Info"/>). Replaces a toast still showing. <paramref name="scaleFrom"/>: a
        /// canvas to scale like the first time (null = the top menu layer's). Fails soft (logged).
        /// </summary>
        public static void Show(string title, string description, string icon = null, UIToastStyle style = null, Canvas scaleFrom = null)
        {
            try
            {
                EnsureCanvas(scaleFrom);
                if (_current != null) Destroy(_current.gameObject);
                _current = Build(title, description, icon, style ?? UIToastStyle.Info);
            }
            catch (System.Exception e) { Main.Log.Error("UIToast: showing failed: " + e); }
        }

        private static void EnsureCanvas(Canvas scaleFrom)
        {
            if (_canvas != null) return;
            if (scaleFrom == null && UILayerStack.Top != null) scaleFrom = UILayerStack.Top.Canvas;
            _canvas = UILayerCanvas.Create(RootName, UIBand.Popups, scaleFrom);
        }

        // [CHANGED] 2026-12-01 (Mistress: a white line was left over): a holder that sizes to its content, with the box
        // and its outline inside it filling it (like the tooltip), so the outline follows the size and goes with it.
        private static UIToast Build(string title, string description, string icon, UIToastStyle style)
        {
            var holder = (RectTransform)new GameObject("Toast", typeof(RectTransform)).transform;
            holder.SetParent(_canvas.transform, false);
            Place(holder, style);
            holder.sizeDelta = new Vector2(Width, 0f);

            var box = UISpriteImage.Add(holder, "Box", UISpriteLibrary.Slot, style.Background, UIStyle.CornersSmall);
            UIStretch.Fill(box.rectTransform);
            IgnoreLayout(box.gameObject); // a backdrop, not a row item; also takes the click
            if (style.Outline.a > 0f)
            {
                var outline = UIOutline.Behind(box, style.Outline, OutlineWidth, SlotArtCorner / UIStyle.CornersSmall);
                if (outline != null) IgnoreLayout(outline.gameObject);
            }

            var row = holder.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.padding = new RectOffset(Padding, Padding, Padding, Padding);
            row.spacing = IconTextGap;
            row.childAlignment = TextAnchor.MiddleLeft;
            row.childControlWidth = row.childControlHeight = true;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = false;
            var fit = holder.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize; // width fixed, height from the text

            if (!string.IsNullOrEmpty(icon)) AddIcon(holder, icon, style.IconTint);
            AddTexts(holder, title, description, style, string.IsNullOrEmpty(icon) ? 0f : IconSize + IconTextGap);

            var toast = holder.gameObject.AddComponent<UIToast>();
            toast._group = holder.gameObject.AddComponent<CanvasGroup>();
            toast._seconds = style.Seconds;
            UIBounce.AddIntroOnly(holder.gameObject).PlayIntro(0f);
            return toast;
        }

        private static void IgnoreLayout(GameObject go) => go.AddComponent<LayoutElement>().ignoreLayout = true;

        // [CHANGED] 2026-12-01 (Mistress: configurable per context, top left for now): anchored to the style's screen
        // corner / edge, the margin in from the edges, then its offset.
        private static void Place(RectTransform rect, UIToastStyle style)
        {
            Vector2 at;
            switch (style.Position)
            {
                case UIToastPosition.TopRight: at = new Vector2(1f, 1f); break;
                case UIToastPosition.Top: at = new Vector2(0.5f, 1f); break;
                case UIToastPosition.BottomLeft: at = new Vector2(0f, 0f); break;
                case UIToastPosition.BottomRight: at = new Vector2(1f, 0f); break;
                case UIToastPosition.Bottom: at = new Vector2(0.5f, 0f); break;
                default: at = new Vector2(0f, 1f); break; // TopLeft
            }
            rect.anchorMin = rect.anchorMax = rect.pivot = at;
            float x = at.x == 0f ? Margin : at.x == 1f ? -Margin : 0f;
            float y = at.y == 0f ? Margin : -Margin;
            rect.anchoredPosition = new Vector2(x, y) + style.Offset;
        }

        private static void AddIcon(Transform parent, string sprite, Color tint)
        {
            var image = UISpriteImage.Add(parent, "Icon", sprite, tint);
            image.preserveAspect = true;
            image.raycastTarget = false;
            var size = image.gameObject.AddComponent<LayoutElement>();
            size.minWidth = size.preferredWidth = IconSize;
            size.minHeight = size.preferredHeight = IconSize;
        }

        // Header above description, wrapping within the card.
        private static void AddTexts(Transform parent, string title, string description, UIToastStyle style, float iconWidth)
        {
            var column = new GameObject("Texts", typeof(RectTransform)).AddComponent<VerticalLayoutGroup>();
            column.transform.SetParent(parent, false);
            column.childControlWidth = column.childControlHeight = true;
            column.childForceExpandWidth = true;
            column.childForceExpandHeight = false;
            var width = column.gameObject.AddComponent<LayoutElement>();
            width.preferredWidth = width.minWidth = Width - 2f * Padding - iconWidth;

            if (!string.IsNullOrEmpty(title)) AddText(column.transform, title, UIStyle.BodySize, style.TitleColor, FontStyles.Bold);
            if (!string.IsNullOrEmpty(description)) AddText(column.transform, description, UIStyle.SmallSize, style.TextColor, FontStyles.Normal);
        }

        private static void AddText(Transform parent, string text, float size, Color color, FontStyles fontStyle)
        {
            var label = UILabel.Add(parent, text, size, color, TextAlignmentOptions.TopLeft);
            label.enableWordWrapping = true;
            label.fontStyle = fontStyle;
            label.raycastTarget = false;
        }

        private IEnumerator Start()
        {
            yield return new WaitForSecondsRealtime(_seconds);
            for (float t = 0f; t < FadeSeconds; t += Time.unscaledDeltaTime)
            {
                _group.alpha = 1f - t / FadeSeconds;
                yield return null;
            }
            Dismiss();
        }

        /// <summary>A click dismisses it.</summary>
        public void OnPointerClick(PointerEventData eventData) => Dismiss();

        private void Dismiss()
        {
            if (_current == this) _current = null;
            Destroy(gameObject);
        }
    }
}
