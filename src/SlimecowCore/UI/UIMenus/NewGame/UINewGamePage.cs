using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Slimecow.Core.Audio;
using Slimecow.Core.Lang;
using Slimecow.Core.SaveData;
using Slimecow.Core.SettingsData;

namespace Slimecow.Core.UI
{
    // [CHANGED] 2026-12-02: one page of the New Game window (Mistress: build the page slots now, fill them later).
    // [CHANGED] 2026-12-02 (Mistress): its own file (was in UINewGameMenu.cs).
    // [CHANGED] 2026-12-02 (Summary page): several pages edit the same picks, so the base owns the setup subscription:
    // a page registers refresh actions with OnChange while building; they run after the build and on every change, and
    // are dropped when the window closes or rebuilds. The shared pieces (sticker, trip name, option dropdowns / buttons)
    // live here, so every page shows them the same way.
    // [PERFORMANCE] A change runs every built page's refresh actions (a few text / colour sets each); nothing per frame.

    /// <summary>A New Game page: its tab title and its content.</summary>
    internal abstract class UINewGamePage
    {
        private readonly List<Action> _refreshers = new List<Action>();

        /// <summary>The page's tab text (read on every build, so it follows the language).</summary>
        public abstract string Title { get; }

        /// <summary>The picks every page shares (set while building; read and change it).</summary>
        protected SaveSlotSetup Setup { get; private set; }

        /// <summary>The window's colour (for UIColorShades).</summary>
        protected Color WindowColor { get; private set; }

        /// <summary>
        /// Builds the page into <paramref name="area"/> (fills the panel, padded) on its first visit per open. Register
        /// what follows the picks with <see cref="OnChange"/>. Exceptions are logged by the window.
        /// </summary>
        protected abstract void Build(RectTransform area);

        /// <summary>
        /// [CHANGED] 2026-12-02: why the player can't go on from this page yet (Next greyed, the tooltip shows it), or
        /// null. Asked whenever the setup changes.
        /// </summary>
        public virtual string Problem(SaveSlotSetup setup) => null;

        /// <summary>The window builds the page: Build, then the refresh actions follow the setup.</summary>
        internal void Open(RectTransform area, Color windowColor, SaveSlotSetup setup)
        {
            Close();
            Setup = setup;
            WindowColor = windowColor;
            Build(area);
            setup.Changed += Refresh;
            Refresh();
        }

        /// <summary>The window closes or rebuilds: stop following the setup (it outlives the page's objects).</summary>
        internal void Close()
        {
            if (Setup != null) Setup.Changed -= Refresh;
            _refreshers.Clear();
        }

        /// <summary>Runs <paramref name="refresh"/> after the build and after every change of the setup.</summary>
        protected void OnChange(Action refresh)
        {
            if (refresh != null) _refreshers.Add(refresh);
        }

        private void Refresh()
        {
            for (int i = 0; i < _refreshers.Count; i++)
            {
                try { _refreshers[i](); }
                catch (Exception e) { Main.Log.Error($"{GetType().Name}: a refresh failed: {e}"); }
            }
        }

        // ---- Shared pieces ([CHANGED] 2026-12-02: Rancher Information and the Summary show the same ones) ------------

        /// <summary>Gap between fields stacked in one column.</summary>
        protected const float FieldGap = UIWindow.Padding;
        /// <summary>The Trip Name box (Mistress: big, prominent): 56 tall, 32 text (the Career button's name size).</summary>
        protected const float TripNameHeight = 56f, TripNameSize = 32f;
        /// <summary>Option dropdowns' height (capsule).</summary>
        protected const float DropdownHeight = 56f;
        /// <summary>A header and its gap (above every slot).</summary>
        protected const float HeaderSpace = UISlotHeader.Height + UISlotHeader.Gap;
        /// <summary>The trip sticker block: as tall as the Trip Name and Rancher Name fields together.</summary>
        protected const float StickerBlockHeight = (HeaderSpace + TripNameHeight) + FieldGap + (HeaderSpace + UITextBox.Height);
        /// <summary>The sticker square (the block minus its header).</summary>
        protected const float StickerSize = StickerBlockHeight - HeaderSpace;
        private const float StickerPadding = 8f;

        /// <summary>The trip sticker: a white square showing the icon; a click opens the icon picker.</summary>
        protected void AddSticker(Transform field)
        {
            var box = UISpriteImage.Add(field, "Sticker", UISpriteLibrary.Slot, Color.white, UIStyle.CornersSmall);
            Fixed(box.transform, StickerSize, StickerSize);
            var button = box.gameObject.AddComponent<Button>();
            button.targetGraphic = box;
            UIColorShades.ApplyStates(button, Color.white);
            SoundEffectTrigger.ClickSound(button); // [CHANGED] 2026-12-03: click sound (mouse or key)
            UIBounce.AddTo(box.gameObject).Lift = true;
            UITooltip.AddTo(box.gameObject, CoreUITexts.IconPickerTitle.Value);

            var image = new GameObject("Image", typeof(RectTransform)).AddComponent<Image>();
            image.transform.SetParent(box.transform, false);
            UIStretch.Fill(image.rectTransform, StickerPadding, StickerPadding, StickerPadding, StickerPadding);
            image.preserveAspect = true;
            image.raycastTarget = false;

            // [CHANGED] 2026-12-03 (Mistress): a click while the picker is open closes it.
            button.onClick.AddListener(() => UILayerStack.Toggle(UIIconPicker.LayerId, () =>
            {
                var layer = box.GetComponentInParent<UIMenuLayer>();
                UIIconPicker.Open(UIIconPicker.GameIcons(), Setup.Icon, id => Setup.Icon = id, layer != null ? layer.ScaleFrom : null);
            }));
            OnChange(() =>
            {
                image.sprite = UIIconPicker.SpriteFor(Setup.Icon);
                image.enabled = image.sprite != null;
            });
        }

        /// <summary>
        /// The Trip Name box (24 max, the game's) under <paramref name="field"/>; the name's problem shows in Boom red on
        /// the right of <paramref name="headerRow"/>. Follows changes made on other pages.
        /// </summary>
        protected void AddTripName(Transform field, Transform headerRow)
        {
            var problem = UILabel.Add(headerRow, "", UISlotHeader.TextSize, ColorPresetLibrary.Get(ColorPresetLibrary.BoomSlime),
                                      TextAlignmentOptions.Right);
            Flexible(problem.transform, width: true);
            var box = UITextBox.Add(field, 0f, InputField.ContentType.Standard, centred: false, TripNameHeight, TripNameSize);
            Flexible(box.transform, width: true);
            box.characterLimit = SaveSlotSetup.NameMaxLength;
            box.text = Setup.SlotName;
            box.onValueChanged.AddListener(text => Setup.SlotName = text);
            OnChange(() =>
            {
                // Edited on another page. Set with notify: our box's visible text follows the change event (the setup
                // ignores the echo, the name is the same).
                if (box.text != Setup.SlotName) box.text = Setup.SlotName;
                problem.text = Setup.NameProblem() ?? "";
            });
        }

        /// <summary>
        /// A dropdown of the options in <paramref name="column"/> (one pick). Greyed while the column is locked (e.g. Rush
        /// locks the difficulty; the tooltip says why), otherwise its tooltip is the pick's description. Never null.
        /// </summary>
        protected TMP_Dropdown AddOptionDropdown(Transform field, SaveSlotColumn column)
        {
            var options = new List<SaveSlotOption>();
            SaveSlotOptions.In(column, options);
            var names = new List<string>(options.Count);
            foreach (var o in options) names.Add(o.Name);
            var dropdown = UIDropdown.Add(field, names, WindowColor, new Vector2(0f, DropdownHeight));
            var icons = new List<Sprite>(options.Count); // [CHANGED] 2026-12-02 (Mistress): each option's icon
            foreach (var o in options) icons.Add(IconSprite(o.Icon));
            UIDropdown.SetIcons(dropdown, icons);
            Flexible(dropdown.transform, width: true);
            dropdown.onValueChanged.AddListener(i => { if (i >= 0 && i < options.Count) Setup.Pick(options[i]); });
            OnChange(() =>
            {
                string locked = null, description = "";
                for (int i = 0; i < options.Count; i++)
                {
                    if (locked == null) locked = Setup.BlockedReason(options[i]);
                    if (!Setup.IsPicked(options[i])) continue;
                    if (dropdown.value != i) { dropdown.SetValueWithoutNotify(i); UIDropdown.Recentre(dropdown); }
                    description = options[i].Description;
                }
                dropdown.interactable = locked == null;
                UITooltip.SetText(dropdown.gameObject, locked ?? description);
            });
            return dropdown;
        }

        /// <summary>
        /// The options in <paramref name="column"/> as tab buttons (selected = yellow; a blocked one greyed, its tooltip
        /// says why, otherwise its description).
        /// </summary>
        protected void AddOptionTabs(Transform field, SaveSlotColumn column)
        {
            var options = new List<SaveSlotOption>();
            SaveSlotOptions.In(column, options);
            var tabs = new List<UITabButton>(options.Count);
            foreach (var option in options)
            {
                var picked = option;
                var tab = UITabButton.Add(field, option.Name, () => Setup.Pick(picked));
                tab.SetIcon(IconSprite(option.Icon)); // [CHANGED] 2026-12-02 (Mistress): centred with the text
                tabs.Add(tab);
            }
            OnChange(() =>
            {
                for (int i = 0; i < tabs.Count; i++)
                {
                    string blocked = Setup.BlockedReason(options[i]);
                    tabs[i].SetSelected(Setup.IsPicked(options[i]));
                    tabs[i].Button.interactable = blocked == null;
                    UITooltip.SetText(tabs[i].Root.gameObject, blocked ?? options[i].Description);
                }
            });
        }

        /// <summary>
        /// The Add Modifier button (design: opens the modifiers pop-up): built now so pages never need rearranging
        /// (Mistress's rule); greyed until modifiers exist.
        /// </summary>
        protected static void AddModifierButton(Transform field)
        {
            var pink = ColorPresetLibrary.Get(ColorPresetLibrary.PinkSlime);
            var button = UICapsuleButton.Add(field, CoreUITexts.SlotAddModifier.Value, pink, Vector2.zero, null);
            UICapsuleButton.SetInteractable(button, false);
        }

        /// <summary>A column's player-facing name ("Game Mode", …).</summary>
        protected static string ColumnName(SaveSlotColumn column)
        {
            switch (column)
            {
                case SaveSlotColumn.GameMode: return CoreUITexts.SlotColumnGameMode.Value;
                case SaveSlotColumn.Difficulty: return CoreUITexts.SlotColumnDifficulty.Value;
                case SaveSlotColumn.EmergencyContact: return CoreUITexts.SlotEmergencyContact.Value;
                default: return CoreUITexts.SlotColumnGameplay.Value;
            }
        }

        // ---- Building blocks ([CHANGED] 2026-12-02: shared by the pages; were UINewGameRancherInfo's) ---------------
        // Mistress's field style: a UISlotHeader above each slot.

        // A field: a UISlotHeader (its row has room for more on its right) over its slot(s), stacked.
        // [CHANGED] 2026-12-02 (Mistress): the header is the shared UISlotHeader component.
        protected static Transform Field(Transform parent, string label, out Transform labelRow, bool centred = false)
        {
            var field = Stack(NewChild(parent, label), UISlotHeader.Gap);
            labelRow = UISlotHeader.Add(field, label, centred);
            return field;
        }

        // A read-only value: a card in the row shade holding one text, height fixed (or -1: from the layout).
        // [CHANGED] 2026-12-02: the text overflows instead of "…" (a 40 card left 28 px for 24 text and the ellipsis
        // hid the whole name).
        // [CHANGED] 2026-12-02 (Mistress): icon (a UISpriteLibrary name, null: none) at the slot's left, the text after it.
        protected static TextMeshProUGUI AddReadOnly(Transform field, string value, float height, Color windowColor,
                                                     string icon = null)
        {
            var card = UISlotCard.Add(field, windowColor);
            Fixed(card.transform, -1f, height);
            UIBounce.AddIntroOnly(card.gameObject);
            SetSlotIcon(card, icon);
            var text = UILabel.Add(card.transform, value, UIStyle.BodySize, UILabel.TextOnLight, TextAlignmentOptions.Left);
            text.enableWordWrapping = false;
            text.overflowMode = TextOverflowModes.Overflow;
            Flexible(text.transform, width: false, height: true);
            return text;
        }

        /// <summary>[CHANGED] 2026-12-02: the sprite for a UISpriteLibrary name, or null for none / not found.</summary>
        protected static Sprite IconSprite(string icon) => string.IsNullOrEmpty(icon) ? null : UISpriteLibrary.Get(icon);

        /// <summary>
        /// [CHANGED] 2026-12-02 (Mistress): an entry slot's height (summary, bag, medical history): a button's face, so
        /// slots and buttons read alike (~48; text 24 like buttons).
        /// </summary>
        protected static readonly float EntryHeight = UICapsuleButton.FaceHeight(UICapsuleButton.Height);

        /// <summary>A slot icon's size: the entry slot's whole height (like a button's icon fills its face).</summary>
        protected static readonly float SlotIconSize = EntryHeight;
        private const string SlotIconName = "Slot Icon";

        /// <summary>
        /// [CHANGED] 2026-12-02 (Mistress): shows <paramref name="icon"/> (a UISpriteLibrary name; null: none) at the
        /// left of a light slot (UISlotCard) and moves its text after it; can be called again (reused slots).
        /// </summary>
        protected static void SetSlotIcon(Component card, string icon)
        {
            var sprite = IconSprite(icon);
            var existing = card.transform.Find(SlotIconName);
            var image = existing != null ? existing.GetComponent<Image>() : null;
            if (image == null)
            {
                if (sprite == null) return;
                image = new GameObject(SlotIconName, typeof(RectTransform)).AddComponent<Image>();
                image.transform.SetParent(card.transform, false);
                image.gameObject.AddComponent<LayoutElement>().ignoreLayout = true; // beside the card's column, not in it
                var rect = image.rectTransform;
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 0.5f);
                rect.sizeDelta = new Vector2(SlotIconSize, SlotIconSize);
                rect.anchoredPosition = new Vector2(UISlotCard.SidePadding, 0f);
                image.preserveAspect = true;
                image.raycastTarget = false;
            }
            image.sprite = sprite;
            image.enabled = sprite != null;
            var column = card.GetComponent<VerticalLayoutGroup>();
            if (column == null) return;
            int left = UISlotCard.SidePadding + (sprite != null ? (int)(SlotIconSize + UICapsuleButton.IconGap) : 0);
            if (column.padding.left == left) return;
            column.padding = new RectOffset(left, column.padding.right, column.padding.top, column.padding.bottom);
        }

        protected static RectTransform NewChild(Transform parent, string name)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            return rect;
        }

        protected static Transform Stack(Transform t, float spacing)
        {
            var layout = t.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = spacing;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            return t;
        }

        protected static Transform Row(Transform t, float spacing)
        {
            var layout = t.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = spacing;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = true;
            return t;
        }

        protected static LayoutElement Size(Transform t)
        {
            var size = t.GetComponent<LayoutElement>(); // not ??: Unity objects compare to null their own way
            return size != null ? size : t.gameObject.AddComponent<LayoutElement>();
        }

        // A fixed width and / or height (-1: leave it).
        protected static void Fixed(Transform t, float width, float height)
        {
            var size = Size(t);
            if (width >= 0f) { size.minWidth = size.preferredWidth = width; size.flexibleWidth = 0f; }
            if (height >= 0f) { size.minHeight = size.preferredHeight = height; size.flexibleHeight = 0f; }
        }

        // Takes a share (weight) of the free width / height whatever its content (preferred 0).
        protected static void Flexible(Transform t, bool width, bool height = false, float weight = 1f)
        {
            var size = Size(t);
            if (width) { size.minWidth = size.preferredWidth = 0f; size.flexibleWidth = weight; }
            if (height) { size.minHeight = size.preferredHeight = 0f; size.flexibleHeight = weight; }
        }
    }
}
