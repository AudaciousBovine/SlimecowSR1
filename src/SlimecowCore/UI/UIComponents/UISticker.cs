using System;
using UnityEngine;
using UnityEngine.UI;
using Slimecow.Core.Audio;
using Slimecow.Core.Lang;

namespace Slimecow.Core.UI
{
    // [CHANGED] 2026-12-04: new (Mistress: the Career Create window uses the icon picker like the Trip Sticker). A
    // sticker: a white square showing an icon; clicking it opens the shared UIIconPicker (the game's save-slot set), and
    // clicking again while the picker is open closes it. The owner keeps the icon: the sticker reads it with get and
    // stores a pick with set. Used by the New Game window (Trip Sticker) and Career Create (Career Sticker).
    // [SOURCE] Moved from UINewGamePage.AddSticker (Trip Sticker, 2026-12-02/03).
    // [PERFORMANCE] Built once; the picture is set on Refresh only. Nothing per frame.

    /// <summary>The shared icon sticker. Add with <see cref="Add"/>.</summary>
    public static class UISticker
    {
        private const float Padding = 8f; // the icon inside the square

        /// <summary>
        /// Adds a sticker <paramref name="size"/> square under <paramref name="parent"/> (its layout size too). It shows
        /// the icon id <paramref name="get"/> returns; a pick in the picker goes to <paramref name="set"/>. Returns the
        /// refresh: call it when the icon changes elsewhere (the sticker calls it itself after a pick). Never null.
        /// </summary>
        // [CHANGED] 2026-12-04: interactable false = shown only (greyed, no picker), e.g. Beatrix's.
        public static Action Add(Transform parent, float size, Func<string> get, Action<string> set, bool interactable = true)
        {
            var box = UISpriteImage.Add(parent, "Sticker", UISpriteLibrary.Slot, Color.white, UIStyle.CornersSmall);
            var layout = box.gameObject.AddComponent<LayoutElement>();
            layout.minWidth = layout.preferredWidth = layout.minHeight = layout.preferredHeight = size;
            layout.flexibleWidth = layout.flexibleHeight = 0f;
            box.rectTransform.sizeDelta = new Vector2(size, size);
            var button = box.gameObject.AddComponent<Button>();
            button.targetGraphic = box;
            UIColorShades.ApplyStates(button, Color.white);
            UIBounce.AddTo(box.gameObject).Lift = true;
            UITooltip.AddTo(box.gameObject, CoreUITexts.IconPickerTitle.Value);

            var image = new GameObject("Image", typeof(RectTransform)).AddComponent<Image>();
            image.transform.SetParent(box.transform, false);
            UIStretch.Fill(image.rectTransform, Padding, Padding, Padding, Padding);
            image.preserveAspect = true;
            image.raycastTarget = false;

            Action refresh = () =>
            {
                if (image == null) return; // destroyed with its window
                image.sprite = UIIconPicker.SpriteFor(get());
                image.enabled = image.sprite != null;
            };
            // Mistress (2026-12-03): a click while the picker is open closes it.
            button.onClick.AddListener(() => UILayerStack.Toggle(UIIconPicker.LayerId, () =>
            {
                var layer = box.GetComponentInParent<UIMenuLayer>();
                UIIconPicker.Open(UIIconPicker.GameIcons(), get(), id => { set(id); refresh(); },
                                  layer != null ? layer.ScaleFrom : null);
            }));
            SoundEffectTrigger.ClickSound(button); // click sound (mouse or key)
            button.interactable = interactable;
            refresh();
            return refresh;
        }
    }
}
