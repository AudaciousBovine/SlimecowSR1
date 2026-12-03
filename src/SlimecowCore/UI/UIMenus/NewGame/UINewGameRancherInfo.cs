using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Slimecow.Core.Lang;
using Slimecow.Core.SaveData;
using Slimecow.Core.SettingsData;

namespace Slimecow.Core.UI
{
    // [CHANGED] 2026-12-02: new (Mistress; was the "Boarding" page). The New Game window's Rancher Information page,
    // Mistress's layout (columns 60% / 40%):
    //   [ Trip Sticker ] [ Trip Name (big text box, 24 max)  problem ] | [ Medical History: Health 100 (fixed for   ]
    //   [ (icon picker)] [ Rancher Name (from the career profile)    ] | [ now; later the max health a new game     ]
    //   [ Emergency Contact (dropdown, default 7Zee)                  ] | [ sets, and the perk picks)               ]
    //   [ Contact Perk (its description; 7Zee: None)                  ] |
    // The trip name / sticker are the save slot's name and icon (player-facing names, Mistress).
    // Every field has a small label above it (like the Career button's "Career Profile"). Editable fields are white,
    // read-only ones are cards in the row shade. A bad name greys Next (Problem) and shows the game's own reason.
    // [SOURCE] Old SaveSetupWindow + NewGameUI (24 characters, name taken, the game's error texts); UICareerCreate's
    //          fields; our UITextBox / UIDropdown / UISlotCard / UIIconPicker.
    // [PERFORMANCE] Built on the page's first visit. Typing updates one text and Next (the taken names are a set read
    //               once per open). Nothing per frame.

    /// <summary>The New Game window's Rancher Information page.</summary>
    internal sealed class UINewGameRancherInfo : UINewGamePage
    {
        private const float SectionGap = UIStyle.Spacing;
        private const float ContactHeight = 56f;   // the dropdown's (capsule) height
        private const float IconPadding = 8f;
        private const int MedicalHealth = 100;     // [TEMPORARY] fixed (Mistress); later the max health a new game sets
        // [CHANGED] 2026-12-02 (Mistress: the trip name bigger, more prominent): a 56 box with 32 text (the Career
        // button's name size); text boxes hover small (UITextBox.HoverScale).
        private const float TripNameHeight = 56f, TripNameSize = 32f;
        // The sticker square spans both name fields: two (label + box) and the gap between, minus its own label.
        private const float HeaderSpace = UISlotHeader.Height + UISlotHeader.Gap;
        private const float TopHeight = (HeaderSpace + TripNameHeight) + FieldGap + (HeaderSpace + UITextBox.Height);
        private const float IconSize = TopHeight - HeaderSpace;
        private const float LeftShare = 3f, RightShare = 2f; // 60% / 40% (Mistress)

        private readonly List<SaveSlotOption> _contacts = new List<SaveSlotOption>();
        private SaveSlotSetup _setup;
        private Image _icon;
        private TextMeshProUGUI _nameProblem, _perk;
        private TMP_Dropdown _contact;

        public override string Title => CoreUITexts.NewGameRancherInfo.Value;

        public override string Problem(SaveSlotSetup setup) => setup.NameProblem();

        public override void Build(RectTransform area, Color windowColor, SaveSlotSetup setup)
        {
            _setup = setup;
            var columns = Row(area, SectionGap);
            var left = Stack(NewChild(columns, "Left"), SectionGap);
            Flexible(left, width: true, weight: LeftShare);
            var right = Stack(NewChild(columns, "Right"), SectionGap);
            Flexible(right, width: true, weight: RightShare);

            BuildTop(left, windowColor);
            BuildContact(left, windowColor);
            BuildMedical(right, windowColor);
            _setup.Changed += Refresh;
            Refresh();
        }

        public override void Teardown()
        {
            if (_setup != null) _setup.Changed -= Refresh;
        }

        // ---- Icon | name, rancher ------------------------------------------------------------------------------------

        private void BuildTop(Transform page, Color windowColor)
        {
            var row = Row(NewChild(page, "Top"), SectionGap);
            Fixed(row, -1f, TopHeight);

            var iconField = Field(row, CoreUITexts.SlotIcon.Value, out _, centred: true); // [CHANGED] 2026-12-02 (Mistress)
            Fixed(iconField, IconSize, -1f);
            AddIconButton(iconField);

            var fields = Stack(NewChild(row, "Fields"), FieldGap);
            Flexible(fields, width: true);
            var name = Field(fields, CoreUITexts.SlotName.Value, out var nameLabelRow);
            _nameProblem = UILabel.Add(nameLabelRow, "", UISlotHeader.TextSize, ColorPresetLibrary.Get(ColorPresetLibrary.BoomSlime),
                                       TextAlignmentOptions.MidlineRight);
            Flexible(_nameProblem.transform, width: true);
            AddNameBox(name);
            AddReadOnly(Field(fields, CoreUITexts.SlotRancher.Value, out _), RancherName(), UITextBox.Height, windowColor);
        }

        private void AddIconButton(Transform field)
        {
            var box = UISpriteImage.Add(field, "Icon", UISpriteLibrary.Slot, Color.white, UIStyle.CornersSmall);
            Fixed(box.transform, IconSize, IconSize);
            var button = box.gameObject.AddComponent<Button>();
            button.targetGraphic = box;
            UIColorShades.ApplyStates(button, Color.white);
            button.onClick.AddListener(OpenIconPicker);
            UIBounce.AddTo(box.gameObject).Lift = true;
            UITooltip.AddTo(box.gameObject, CoreUITexts.IconPickerTitle.Value);

            _icon = new GameObject("Image", typeof(RectTransform)).AddComponent<Image>();
            _icon.transform.SetParent(box.transform, false);
            UIStretch.Fill(_icon.rectTransform, IconPadding, IconPadding, IconPadding, IconPadding);
            _icon.preserveAspect = true;
            _icon.raycastTarget = false;
        }

        private void OpenIconPicker()
        {
            var layer = _icon != null ? _icon.GetComponentInParent<UIMenuLayer>() : null;
            UIIconPicker.Open(UIIconPicker.GameIcons(), _setup.Icon, id => _setup.Icon = id, layer != null ? layer.ScaleFrom : null);
        }

        private void AddNameBox(Transform field)
        {
            var box = UITextBox.Add(field, 0f, InputField.ContentType.Standard, centred: false, TripNameHeight, TripNameSize);
            Flexible(box.transform, width: true);
            box.characterLimit = SaveSlotSetup.NameMaxLength; // the game's 24 (Mistress)
            box.text = _setup.SlotName;
            box.onValueChanged.AddListener(text => _setup.SlotName = text);
        }

        // The current profile's first and last name (Beatrix: "Beatrix LeBeau").
        private static string RancherName()
        {
            var profile = CareerLibrary.Current;
            if (profile == null) return "";
            string name = (profile.FirstName + " " + profile.LastName).Trim();
            return name.Length > 0 ? name : profile.Name;
        }

        // ---- Emergency contact | perk -------------------------------------------------------------------------------

        // [CHANGED] 2026-12-02 (Mistress): the contact, then its perk below it (was side by side); the perk takes the
        // rest of the column.
        private void BuildContact(Transform column, Color windowColor)
        {
            var contactField = Field(column, CoreUITexts.SlotEmergencyContact.Value, out _);
            SaveSlotOptions.In(SaveSlotColumn.EmergencyContact, _contacts);
            var names = new List<string>(_contacts.Count);
            foreach (var c in _contacts) names.Add(c.Name);
            _contact = UIDropdown.Add(contactField, names, windowColor, new Vector2(0f, ContactHeight));
            Flexible(_contact.transform, width: true);
            _contact.onValueChanged.AddListener(i => { if (i >= 0 && i < _contacts.Count) _setup.Pick(_contacts[i]); });

            var perkField = Field(column, CoreUITexts.SlotContactPerk.Value, out _);
            Flexible(perkField, width: false, height: true);
            _perk = AddReadOnly(perkField, "", -1f, windowColor);
            Flexible(_perk.transform.parent, width: false, height: true); // its card fills the field
            _perk.alignment = TextAlignmentOptions.TopLeft;
            _perk.enableWordWrapping = true;
        }

        // ---- Medical history ----------------------------------------------------------------------------------------

        // [CHANGED] 2026-12-02 (Mistress): every entry is its own slot (a light card), stacked from the top; for now
        // just Health. Later the starting stats and the perk picks.
        private static void BuildMedical(Transform page, Color windowColor)
        {
            var field = Field(page, CoreUITexts.SlotMedicalHistory.Value, out _);
            Flexible(field, width: false, height: true);
            AddReadOnly(field, CoreUITexts.SlotHealth.Format(MedicalHealth), UITextBox.Height, windowColor);
        }

        // ---- Refresh (on every setup change) ------------------------------------------------------------------------

        private void Refresh()
        {
            if (_icon != null)
            {
                _icon.sprite = UIIconPicker.SpriteFor(_setup.Icon);
                _icon.enabled = _icon.sprite != null;
            }
            if (_nameProblem != null) _nameProblem.text = _setup.NameProblem() ?? "";

            for (int i = 0; i < _contacts.Count; i++)
            {
                if (!_setup.IsPicked(_contacts[i])) continue;
                if (_contact != null && _contact.value != i) _contact.SetValueWithoutNotify(i);
                if (_perk != null) _perk.text = _contacts[i].Description;
            }
        }
    }
}
