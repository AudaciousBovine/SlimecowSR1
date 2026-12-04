using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Slimecow.Core.Audio;
using Slimecow.Core.SettingsData;

namespace Slimecow.Core.UI
{
    // A dropdown (Mistress's slime roles: Phosphor for a control you press): the game's capsule shape with its hover /
    // pressed shades and a lift bounce, white text above the capsule's lip, Mistress's white arrow. Its popup list:
    // a panel-shade frame clipped to its rounded shape, rows in the row shade (hover lighter), the current choice in
    // Phosphor Core yellow (the same "selected" as the tabs). The open list moves to the top of its canvas, so lists
    // and windows don't clip it, and opens upward when there's no room below. The list also goes on the game's own
    // dropdowns (AttachList; the language selector, later).
    // [CHANGED] 2026-11-27: new; back from KitInputs.Dropdown / BuildDropdownTemplate and KitDropdownPlacer.
    // [CHANGED] 2026-12-02 (Mistress): lists show up to 10 rows, and UIScrollList's scrollbar when there are more
    // (hidden per open when everything fits).
    // [SOURCE] Our old kit dropdown + placer; TextMeshPro TMP_Dropdown (Show: clones the template as "Dropdown List"
    //          next to it; a short list shrinks as if its viewport filled it).
    // [PERFORMANCE] Built once; the list is cloned from the template on each open (TMP) and placed once per open.
    //               Nothing per frame.

    /// <summary>Dropdowns and their popup list.</summary>
    public static class UIDropdown
    {
        /// <summary>Height of a popup row.</summary>
        public const float ItemHeight = 40f;
        // [CHANGED] 2026-12-02 (Mistress): up to 10 rows (was 5), with a scrollbar when there are more.
        private const int VisibleItems = 10;     // rows shown before the list scrolls
        private const float ListInset = 8f;     // rows' inset inside the popup frame
        private const float ListGap = 4f;       // between the dropdown and its list
        private const float ItemGap = 2f;       // top / bottom gap of each row's background
        private const float ItemTextInset = 14f;
        private const float ArrowSize = 20f;
        private const float ArrowInset = 16f;   // from the right round end
        private const float CaptionLeft = ArrowInset; // [CHANGED] 2026-12-03: the caption's room from the left end, like the arrow's
        // [CHANGED] 2026-12-02 (Mistress: icons fill their space): a list row's icon is the row's height inside its gaps.
        private const float RowIconSize = ItemHeight - 2f * ItemGap;
        private const float TextPadding = 4f;   // caption above the lip and below the top
        private const float MinTextSize = 14f;
        private const float LipPixels = 31f;    // the capsule art's bottom lip (as UICapsuleButton)
        private const float CapsuleCornerPixels = 115f; // the capsule sprite's side border
        private const float SlotCornerPixels = 28f;     // the panel / slot sprites' corner border
        private const float ListCornerRadius = 12f;
        private const float ScrollSpeed = 30f;
        private const float BarSpace = UIScrollList.BarWidth + UIScrollList.BarGap; // the scrollbar and its gap to the rows

        /// <summary>
        /// Adds a dropdown under <paramref name="parent"/> listing <paramref name="options"/>,
        /// <paramref name="size"/> big (also its layout size); its list derives from <paramref name="windowColor"/>.
        /// Not positioned. Never null.
        /// </summary>
        public static TMP_Dropdown Add(Transform parent, IList<string> options, Color windowColor, Vector2 size)
        {
            float corners = CapsuleCornerPixels / (size.y / 2f); // round ends at any height
            var image = UISpriteImage.Add(parent, "Dropdown", UISpriteLibrary.Capsule, Color.white, corners);
            image.rectTransform.sizeDelta = size;
            var layout = image.gameObject.AddComponent<LayoutElement>();
            layout.minWidth = layout.preferredWidth = size.x;
            layout.minHeight = layout.preferredHeight = size.y;

            var dropdown = image.gameObject.AddComponent<TMP_Dropdown>();
            dropdown.targetGraphic = image;
            UIColorShades.ApplyStates(dropdown, ColorPresetLibrary.Get(ColorPresetLibrary.PhosphorSlime));
            UIBounce.AddTo(image.gameObject).Lift = true;
            SoundEffectTrigger.ClickSoundOnPointer(image.gameObject); // [CHANGED] 2026-12-03: click sound on opening

            float lip = LipPixels / corners; // the lip on screen, scaled like the corners
            // [CHANGED] 2026-12-02 (Mistress: centred like buttons): the caption is centred, with the arrow's room on both
            // sides so it sits in the middle of the dropdown and never under the arrow; it still shrinks to fit.
            var caption = UILabel.Add(image.transform, "", UIStyle.BodySize, UILabel.TextOnDark, TextAlignmentOptions.Center);
            caption.enableAutoSizing = true;
            caption.fontSizeMax = UIStyle.BodySize;
            caption.fontSizeMin = MinTextSize;
            // [CHANGED] 2026-12-03 (Mistress): icon + caption centred between the left end and the arrow (were centred on
            // the whole dropdown with the arrow's room on both sides; a long caption started far from the left).
            float arrowRoom = ArrowInset + ArrowSize + UIBubbleButton.IconTextGap;
            UIStretch.Fill(caption.rectTransform, CaptionLeft, lip + TextPadding, arrowRoom, TextPadding);
            dropdown.captionText = caption;
            // [CHANGED] 2026-12-02 (Mistress): an option's icon shows before the caption, centred with it as one group
            // (TMP shows the option's image in captionImage and hides it when the option has none).
            var captionIcon = UICapsuleButton.AddIcon(image.rectTransform, UICapsuleButton.FaceHeight(size.y)); // the face
            dropdown.captionImage = captionIcon;
            UICapsuleButton.KeepCentred(image.rectTransform, captionIcon.rectTransform, caption, CaptionLeft, arrowRoom,
                                        betweenLimits: true);
            dropdown.onValueChanged.AddListener(_ => Recentre(dropdown));

            var arrow = UISpriteImage.Add(image.transform, "Arrow", UISpriteLibrary.IconDropdownArrow, UILabel.TextOnDark);
            arrow.raycastTarget = false;
            var ar = arrow.rectTransform;
            ar.anchorMin = ar.anchorMax = ar.pivot = new Vector2(1f, 0.5f);
            ar.sizeDelta = new Vector2(ArrowSize, ArrowSize);
            ar.anchoredPosition = new Vector2(-ArrowInset, lip / 2f); // centred on the face, above the lip

            AttachList(dropdown, windowColor);
            dropdown.ClearOptions();
            dropdown.AddOptions(new List<string>(options));
            Recentre(dropdown);
            return dropdown;
        }

        /// <summary>
        /// [CHANGED] 2026-12-02: gives the options icons (same order; null entries none) and shows the current one's.
        /// Null-safe.
        /// </summary>
        public static void SetIcons(TMP_Dropdown dropdown, IList<Sprite> icons)
        {
            if (dropdown == null || icons == null) return;
            bool any = false;
            for (int i = 0; i < dropdown.options.Count && i < icons.Count; i++)
            {
                dropdown.options[i].image = icons[i];
                any |= icons[i] != null;
            }
            // [CHANGED] 2026-12-02 (Mistress: icons overlapped the text): with icons, every row's text starts after the
            // icon's place (set on the row template, so every row copies it; was per row on open, which the list's
            // layout undid).
            if (any && dropdown.itemText != null)
            {
                var rect = dropdown.itemText.rectTransform;
                rect.offsetMin = new Vector2(ItemTextInset + RowIconSize + UIBubbleButton.IconTextGap, rect.offsetMin.y);
            }
            dropdown.RefreshShownValue();
            Recentre(dropdown);
        }

        /// <summary>
        /// [CHANGED] 2026-12-02: centres the caption (and its icon) again: after SetValueWithoutNotify, which shows the
        /// new value without the change event. Null-safe.
        /// </summary>
        public static void Recentre(TMP_Dropdown dropdown)
        {
            if (dropdown != null) UICapsuleButton.Recentre((RectTransform)dropdown.transform);
        }

        /// <summary>
        /// Gives <paramref name="dropdown"/> (ours or one of the game's) our popup list, its colours derived from
        /// <paramref name="windowColor"/>, and the list placement. Replaces its template and item text; the caption
        /// stays. Returns the new template. Null dropdown is ignored (returns null).
        /// </summary>
        public static RectTransform AttachList(TMP_Dropdown dropdown, Color windowColor)
        {
            if (dropdown == null) return null;
            var template = BuildTemplate(dropdown.transform, windowColor, out var itemText, out var itemImage);
            dropdown.template = template;
            dropdown.itemText = itemText;
            dropdown.itemImage = itemImage; // [CHANGED] 2026-12-02: rows show their option's icon
            if (dropdown.GetComponent<Placer>() == null) dropdown.gameObject.AddComponent<Placer>();
            return template;
        }

        // Template (frame + ScrollRect) > Viewport (rounded mask) > Content > Item (Toggle: background, selected, label).
        private static RectTransform BuildTemplate(Transform parent, Color windowColor, out TMP_Text itemText, out Image itemImage)
        {
            float corners = SlotCornerPixels / ListCornerRadius;
            var template = UISpriteImage.Add(parent, "Template", UISpriteLibrary.Panel, UIColorShades.Panel(windowColor), corners).rectTransform;
            template.anchorMin = Vector2.zero;
            template.anchorMax = new Vector2(1f, 0f);
            template.pivot = new Vector2(0.5f, 1f);
            template.sizeDelta = new Vector2(0f, VisibleItems * ItemHeight + 2f * ListInset);
            template.anchoredPosition = new Vector2(0f, -ListGap);
            var scroll = template.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = ScrollSpeed;

            var viewport = UISpriteImage.Add(template, "Viewport", UISpriteLibrary.Panel, Color.white, corners).rectTransform;
            UIStretch.Fill(viewport, ListInset, ListInset, ListInset + BarSpace, ListInset); // the bar's room; freed when it isn't needed (Placer)
            viewport.gameObject.AddComponent<Mask>().showMaskGraphic = false; // rounded clip, not a rectangle

            var content = NewRect(viewport, "Content");
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = Vector2.one;
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = new Vector2(0f, ItemHeight);

            var item = NewRect(content, "Item");
            item.anchorMin = new Vector2(0f, 0.5f);
            item.anchorMax = new Vector2(1f, 0.5f);
            item.sizeDelta = new Vector2(0f, ItemHeight);
            var toggle = item.gameObject.AddComponent<Toggle>();
            SoundEffectTrigger.ClickSoundOnPointer(item.gameObject); // [CHANGED] 2026-12-03: click sound on picking a row (cloned with the template)

            var back = UISpriteImage.Add(item, "Item Background", UISpriteLibrary.Slot, Color.white, corners);
            UIStretch.Fill(back.rectTransform, 0f, ItemGap, 0f, ItemGap);
            toggle.targetGraphic = back;
            UIColorShades.ApplyStates(toggle, UIColorShades.Row(windowColor));

            // The current choice: a yellow background instead of a tick (Mistress), so the text needs no left gap.
            var selected = UISpriteImage.Add(item, "Item Selected", UISpriteLibrary.Slot,
                                             ColorPresetLibrary.Get(ColorPresetLibrary.PhosphorCore), corners);
            UIStretch.Fill(selected.rectTransform, 0f, ItemGap, 0f, ItemGap);
            selected.raycastTarget = false;
            toggle.graphic = selected;

            var label = UILabel.Add(item, "", UIStyle.BodySize, UILabel.TextOnLight, TextAlignmentOptions.Left);
            UIStretch.Fill(label.rectTransform, ItemTextInset, 0f, ItemTextInset, 0f);
            itemText = label;

            // [CHANGED] 2026-12-02 (Mistress): the option's icon at the row's left (TMP hides it on rows without one, e.g.
            // every Settings dropdown); SetIcons moves the text after it.
            itemImage = new GameObject("Item Icon", typeof(RectTransform)).AddComponent<Image>();
            itemImage.transform.SetParent(item, false);
            var iconRect = itemImage.rectTransform;
            iconRect.anchorMin = iconRect.anchorMax = iconRect.pivot = new Vector2(0f, 0.5f);
            iconRect.sizeDelta = new Vector2(RowIconSize, RowIconSize);
            iconRect.anchoredPosition = new Vector2(ItemTextInset, 0f);
            itemImage.preserveAspect = true;
            itemImage.raycastTarget = false;

            scroll.viewport = viewport;
            scroll.content = content;
            AddScrollbar(scroll, template);
            template.gameObject.SetActive(false); // TMP_Dropdown shows clones of it
            return template;
        }

        // [CHANGED] 2026-12-02 (Mistress: show there's more): the scroll list's bar, inside the frame on the right.
        // Always on in the template; the Placer hides it (and widens the rows) when every row fits.
        private static void AddScrollbar(ScrollRect scroll, RectTransform template)
        {
            var bar = UIScrollList.AddScrollbar(template);
            var rect = (RectTransform)bar.transform;
            rect.offsetMin = new Vector2(-(ListInset + UIScrollList.BarWidth), ListInset);
            rect.offsetMax = new Vector2(-ListInset, -ListInset);
            scroll.verticalScrollbar = bar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
        }

        private static RectTransform NewRect(Transform parent, string name)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            return rect;
        }

        // Places the list TMP just opened: onto the root canvas (unclipped by lists / masks), tall enough for short
        // lists, and above the dropdown when there's no room below. Runs after TMP_Dropdown's own click / submit (it's
        // added after it, so it's called after it on the same object).
        private sealed class Placer : MonoBehaviour, IPointerClickHandler, ISubmitHandler
        {
            private const string ListName = "Dropdown List"; // TMP_Dropdown's name for the open list
            private const string BlockerName = "Blocker";     // TMP_Dropdown's full-screen catcher that closes the list
            private static readonly Vector3[] Corners = new Vector3[4]; // reused

            private TMP_Dropdown _dropdown;

            private void Awake() => _dropdown = GetComponent<TMP_Dropdown>();

            public void OnPointerClick(PointerEventData e) => Place();
            public void OnSubmit(BaseEventData e) => Place();

            private void Place()
            {
                try
                {
                    if (_dropdown == null || _dropdown.template == null) return;
                    var list = _dropdown.template.parent.Find(ListName) as RectTransform;
                    if (list == null) return; // not opened (or already placed)
                    var canvas = _dropdown.GetComponentInParent<Canvas>();
                    if (canvas == null) return;
                    var root = (RectTransform)canvas.rootCanvas.transform;
                    MoveToRoot(list, root);
                    // [CHANGED] 2026-12-03 (Mistress): closing the list by clicking (the dropdown again, or anywhere
                    // outside) plays the close sound: those clicks land on TMP's blocker, which hides the list.
                    var blocker = root.Find(BlockerName);
                    if (blocker != null) SoundEffectTrigger.AddTo(blocker.gameObject, click: SoundEffectLibrary.WindowClose);
                    FixHeight(list, _dropdown.template, root);
                    HideBarIfAllFit(list);
                    PlaceVertically(list, root);
                }
                catch (System.Exception ex) { Main.Log.Error("UIDropdown: placing the list failed: " + ex); }
            }

            // Onto the root canvas with the same on-screen rect, anchored at its centre.
            private static void MoveToRoot(RectTransform list, RectTransform root)
            {
                var rect = RectIn(list, root);
                list.SetParent(root, false);
                list.localScale = Vector3.one;
                list.anchorMin = list.anchorMax = list.pivot = new Vector2(0.5f, 0.5f);
                list.sizeDelta = rect.size;
                list.anchoredPosition = rect.center - root.rect.center;
            }

            // TMP shrinks a short list to its rows as if the viewport filled the list; ours is inset, so the last row
            // was cut off (old test). Add the insets back, never above the template's height.
            private static void FixHeight(RectTransform list, RectTransform template, RectTransform root)
            {
                var scroll = list.GetComponent<ScrollRect>();
                if (scroll == null || scroll.viewport == null || scroll.content == null) return;
                float insets = list.rect.height - scroll.viewport.rect.height;
                float needed = scroll.content.rect.height + insets;
                float height = Mathf.Min(RectIn(template, root).height, needed);
                if (height > list.sizeDelta.y) list.sizeDelta = new Vector2(list.sizeDelta.x, height);
            }

            // [CHANGED] 2026-12-02: every row fits: no bar, the rows take its room.
            private static void HideBarIfAllFit(RectTransform list)
            {
                var scroll = list.GetComponent<ScrollRect>();
                if (scroll == null || scroll.verticalScrollbar == null || scroll.viewport == null || scroll.content == null) return;
                float insets = list.rect.height - scroll.viewport.rect.height;
                if (scroll.content.rect.height > list.sizeDelta.y - insets + 0.5f) return; // scrolls: keep the bar
                scroll.verticalScrollbar.gameObject.SetActive(false);
                scroll.verticalScrollbar = null;
                var view = scroll.viewport;
                view.offsetMax = new Vector2(view.offsetMax.x + BarSpace, view.offsetMax.y);
            }

            private void PlaceVertically(RectTransform list, RectTransform root)
            {
                var own = RectIn((RectTransform)transform, root);
                var bounds = root.rect;
                float height = list.sizeDelta.y;
                float below = own.yMin - ListGap - bounds.yMin;
                float above = bounds.yMax - (own.yMax + ListGap);
                bool up = below < height && above > below;
                float centreY = up ? own.yMax + ListGap + height / 2f : own.yMin - ListGap - height / 2f;
                list.anchoredPosition = new Vector2(own.center.x, centreY) - bounds.center;
            }

            // A rect's on-screen area in another rect's local space.
            private static Rect RectIn(RectTransform rect, RectTransform space)
            {
                rect.GetWorldCorners(Corners);
                Vector2 min = space.InverseTransformPoint(Corners[0]);
                Vector2 max = space.InverseTransformPoint(Corners[2]);
                return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            }
        }
    }
}
