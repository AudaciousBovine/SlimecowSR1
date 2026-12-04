using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Slimecow.Core.Lang;
using Slimecow.Core.SaveData;
using Slimecow.Core.SettingsData;

namespace Slimecow.Core.UI
{
    // [CHANGED] 2026-12-01: new (Mistress, Career slice 3b; docs/design.md → profile creation). The New Career Profile
    // window, opened from the Career Profiles menu. Create makes the profile and selects it (Mistress: no New Game yet),
    // then closes.
    // [CHANGED] 2026-12-04 (Mistress): the New Game field style:
    //   [ Career Sticker ] [ Profile Name (big box; empty = "First Last", a faded hint) ]
    //   [  (icon picker) ] [ First Name (required) ] [ Last Name (optional) ]
    // The sticker is the shared UISticker (the shared UIIconPicker); no Earth contact any more. First name starts as the
    // next free "Rancher N"; Create stays greyed without one.
    // [CHANGED] 2026-12-04 (Mistress: an Edit button): the same window edits a profile (OpenEdit): filled in from it,
    // titled "Edit Career Profile", Save instead of Create; its id, saves and achievements stay. Its footer has a hold
    // (Boom) Reset Achievements, centred: it clears the profile's career achievements and closes the window. Beatrix
    // (built in) can be edited only that way: her names and sticker are shown greyed and there's no Save.
    // [SOURCE] Mistress's design; UINewGameRancherInfo's layout; UISticker, UISlotHeader, UITextBox.
    // [PERFORMANCE] Built once per open; typing updates one hint text and one button state. Nothing per frame.

    /// <summary>The New Career Profile window. Open with <see cref="Open"/>.</summary>
    internal sealed class UICareerCreate
    {
        /// <summary>The window's layer id (one at a time).</summary>
        public const string LayerId = "CareerCreate";
        private const float WindowWidth = 720f;
        private const int NameLimit = 32;
        private const float CreateWidth = 200f;
        private const float HintAlpha = 0.4f; // [CHANGED] Mistress: the hint reads as a faded grey, not as typed text
        // Mistress's field sizes (the New Game window's): a big name box, then the two names side by side.
        private const float Gap = UIWindow.Padding;
        private const float NameHeight = 56f, NameTextSize = 32f;
        private const float HeaderSpace = UISlotHeader.Height + UISlotHeader.Gap;
        private const float FieldsHeight = HeaderSpace + NameHeight + Gap + HeaderSpace + UITextBox.Height;
        private const float StickerSize = FieldsHeight - HeaderSpace; // the sticker's square, under its header
        private static readonly Vector2 WindowSize = new Vector2(WindowWidth,
            UIWindow.HeaderHeight + UIWindow.Padding + FieldsHeight + UIWindow.Padding + UIWindow.FooterHeight + UIWindow.Padding);

        private readonly Action<CareerProfile> _created;
        private InputField _first, _last, _name;
        private TextMeshProUGUI _nameHint;
        private Button _create;
        private string _icon; // "game:<id>"; the game's first save icon to start with

        private readonly CareerProfile _editing; // null: a new profile

        private UICareerCreate(Action<CareerProfile> created, CareerProfile editing = null) { _created = created; _editing = editing; }

        /// <summary>
        /// [CHANGED] 2026-12-04: opens the window on <paramref name="profile"/> to change its names and icon (Beatrix or
        /// null: nothing). <paramref name="edited"/> gets it after Save. <paramref name="scaleFrom"/>: a game canvas.
        /// </summary>
        public static void OpenEdit(CareerProfile profile, Canvas scaleFrom, Action<CareerProfile> edited)
        {
            if (profile == null) return; // [CHANGED] 2026-12-04: Beatrix too (only Reset Achievements works for her)
            var window = new UICareerCreate(edited, profile);
            UILayerStack.OpenLayer(LayerId, window.Build, scaleFrom);
        }

        /// <summary>
        /// Opens the window on top. <paramref name="created"/> gets the new (already selected) profile.
        /// <paramref name="scaleFrom"/>: a game canvas.
        /// </summary>
        public static void Open(Canvas scaleFrom, Action<CareerProfile> created)
        {
            var window = new UICareerCreate(created);
            UILayerStack.OpenLayer(LayerId, window.Build, scaleFrom);
        }

        private bool Build(UIMenuLayer layer)
        {
            // A rebuild (language change) keeps what was typed and picked.
            // [CHANGED] 2026-12-03 (Mistress): a new profile starts as the next free "Rancher N"
            string first = _first != null ? _first.text : CareerLibrary.NextRancherName(), last = _last?.text, name = _name?.text;
            if (_first == null && _editing != null) // [CHANGED] 2026-12-04: editing starts from the profile
            {
                first = _editing.FirstName;
                last = _editing.LastName;
                name = _editing.Name == CareerProfile.DefaultName(first, last) ? "" : _editing.Name; // default: the hint
                _icon = _editing.BuiltIn ? UISpriteLibrary.IconCareerBeatrix : _editing.Icon; // her art, shown only
            }
            if (_icon == null) _icon = FirstGameIcon();

            string title = _editing != null ? CoreUITexts.CareerEditTitle.Value : CoreUITexts.CareerCreateTitle.Value;
            var window = UIWindow.Add(layer.Content, title, WindowSize, layer.Close, footer: true);
            var row = Row(window.Content, Gap);
            var sticker = Field(row, CoreUITexts.CareerSticker.Value, centred: true);
            var stickerSize = sticker.gameObject.AddComponent<LayoutElement>(); // [CHANGED] 2026-12-04: its header is
            stickerSize.minWidth = stickerSize.preferredWidth = StickerSize;    // flexible; without this the column took
            stickerSize.flexibleWidth = 0f;                                     // half the row (Mistress: too big)
            bool locked = _editing != null && _editing.BuiltIn; // Beatrix: shown, not changed
            UISticker.Add(sticker, StickerSize, () => _icon, id => _icon = id, interactable: !locked);

            var fields = Stack(NewRect(row, "Fields"), Gap);
            fields.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            _name = Box(Field(fields, CoreUITexts.CareerProfileName.Value), name, NameHeight, NameTextSize);
            _nameHint = AddHint(_name, NameTextSize);
            var names = Row(NewRect(fields, "Names"), Gap);
            _first = Box(Flexible(Field(names, CoreUITexts.CareerFirstName.Value)), first, UITextBox.Height, UIStyle.BodySize);
            _last = Box(Flexible(Field(names, CoreUITexts.CareerLastName.Value)), last, UITextBox.Height, UIStyle.BodySize);
            if (locked) _name.interactable = _first.interactable = _last.interactable = false;
            AddFooter(window.Footer, locked);

            _first.onValueChanged.AddListener(_ => Changed());
            _last.onValueChanged.AddListener(_ => Changed());
            _name.onValueChanged.AddListener(_ => Changed());
            Changed();

            UIBounce.AddIntroOnly(window.Root.gameObject);
            UIStagger.AddTo(window.Root.gameObject).Play();
            return true;
        }

        // ---- Fields -------------------------------------------------------------------------------------------------

        // A field: the small header (UISlotHeader) over its slot, stacked.
        private static RectTransform Field(Transform parent, string label, bool centred = false)
        {
            var field = Stack(NewRect(parent, label), UISlotHeader.Gap);
            UISlotHeader.Add(field, label, centred);
            return field;
        }

        private static InputField Box(Transform field, string value, float height, float textSize)
        {
            var box = UITextBox.Add(field, 0f, InputField.ContentType.Standard, centred: false, height, textSize);
            box.characterLimit = NameLimit;
            if (!string.IsNullOrEmpty(value)) box.text = value;
            return box;
        }

        // The profile name's hint: the default name, greyed, while the box is empty.
        private static TextMeshProUGUI AddHint(InputField field, float size)
        {
            var area = field.transform.Find("Text Area") as RectTransform ?? (RectTransform)field.transform;
            var faded = UILabel.TextOnLight;
            faded.a = HintAlpha;
            var hint = UILabel.Add(area, "", size, faded);
            UIStretch.Fill(hint.rectTransform);
            hint.transform.SetAsFirstSibling(); // under the typed text
            return hint;
        }

        private void Changed()
        {
            string def = CareerProfile.DefaultName(_first.text, _last.text);
            _nameHint.text = def;
            _nameHint.gameObject.SetActive(string.IsNullOrEmpty(_name.text));
            UICapsuleButton.SetInteractable(_create, !string.IsNullOrEmpty(_first.text?.Trim())); // greyed until there's a first name (Mistress)
        }

        // The game's first save-slot icon, or null (the profile then gets the placeholder).
        private static string FirstGameIcon()
        {
            var icons = UIIconPicker.GameIcons();
            return icons.Count > 0 ? icons[0].Id : null;
        }

        // ---- Layout helpers -----------------------------------------------------------------------------------------

        private static RectTransform NewRect(Transform parent, string name)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            return rect;
        }

        private static RectTransform Stack(RectTransform t, float spacing)
        {
            var layout = t.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = spacing;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            return t;
        }

        // Children side by side, top-aligned (the sticker's header lines up with the name's).
        private static RectTransform Row(RectTransform t, float spacing)
        {
            var layout = t.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = spacing;
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            return t;
        }

        private static RectTransform Flexible(RectTransform t)
        {
            var size = t.gameObject.AddComponent<LayoutElement>();
            size.minWidth = size.preferredWidth = 0f;
            size.flexibleWidth = 1f;
            return t;
        }

        // ---- Footer: Create -----------------------------------------------------------------------------------------

        private void AddFooter(RectTransform footer, bool locked)
        {
            if (_editing != null) AddResetAchievements(footer);
            if (locked) return; // Beatrix: nothing to save
            var pink = _editing != null ? UIColorRoles.Edit : UIColorRoles.Proceed; // [CHANGED] 2026-12-04 (Mistress)
            string text = _editing != null ? CoreUITexts.CareerSave.Value : CoreUITexts.CareerCreate.Value;
            _create = UICapsuleButton.Add(footer, text, pink, new Vector2(CreateWidth, 0f), Create);
            var rect = (RectTransform)_create.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
        }

        private void Create()
        {
            if (_editing != null) { Save(); return; }
            var profile = CareerLibrary.Create(_first.text, _last.text, _name.text, _icon);
            if (profile == null) return; // no first name (the button is greyed then)
            CareerLibrary.Select(profile);
            UILayerStack.Close(UILayerStack.Find(LayerId));
            try { _created?.Invoke(profile); }
            catch (Exception e) { Main.Log.Error("UICareerCreate: the created handler failed: " + e); }
        }

        // [CHANGED] 2026-12-04 (Mistress): Reset Achievements, a hold (Boom) button centred in the footer. Done: the
        // profile's career achievements are cleared, the window closes (the menu refreshes) and a toast says so.
        private const float ResetWidth = 260f;

        private void AddResetAchievements(RectTransform footer)
        {
            var reset = UIHoldButton.Add(footer, CoreUITexts.CareerResetAchievements.Value, ResetWidth, ResetAchievements);
            UITooltip.SetText(reset.gameObject, CoreUITexts.CareerResetAchievementsTip.Value);
            var rect = (RectTransform)reset.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f); // shakes and pops around its centre
            rect.anchoredPosition = Vector2.zero;
        }

        private void ResetAchievements()
        {
            bool done = CareerGameProfile.ResetAchievements(_editing);
            UILayerStack.Close(UILayerStack.Find(LayerId));
            if (!done)
            {
                UIToast.Show(CoreUITexts.CareerResetFailed.Value, CoreUITexts.CareerResetFailedText.Value, UISpriteLibrary.IconRevert, UIToastStyle.Warning);
                return;
            }
            CareerLibrary.NotifyChanged(); // the Career button's count
            UIToast.Show(CoreUITexts.CareerResetDone.Value, CoreUITexts.CareerResetDoneText.Format(_editing.Name),
                         UISpriteLibrary.IconCheckmark, UIToastStyle.Success);
            try { _created?.Invoke(_editing); } // the Career menu rebuilds (its cards' counts)
            catch (Exception e) { Main.Log.Error("UICareerCreate: the edited handler failed: " + e); }
        }

        // [CHANGED] 2026-12-04: the edit's Save.
        private void Save()
        {
            if (!CareerLibrary.Edit(_editing, _first.text, _last.text, _name.text, _icon)) return; // no first name: greyed
            UILayerStack.Close(UILayerStack.Find(LayerId));
            try { _created?.Invoke(_editing); }
            catch (Exception e) { Main.Log.Error("UICareerCreate: the edited handler failed: " + e); }
        }
    }
}
