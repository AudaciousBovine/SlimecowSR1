using TMPro;
using UnityEngine;
using Slimecow.Core.Lang;
using Slimecow.Core.SaveData;

namespace Slimecow.Core.UI
{
    // [CHANGED] 2026-12-02: new (Mistress; was the "Boarding" page). The New Game window's Rancher Information page,
    // Mistress's layout (columns 60% / 40%):
    //   [ Trip Sticker ] [ Trip Name (big text box, 24 max)  problem ] | [ Medical History: one light slot per entry  ]
    //   [ (icon picker)] [ Rancher Name (from the career profile)    ] | [ (Health 100 for now; later the starting    ]
    //   [ Emergency Contact (dropdown, default 7Zee)                  ] | [ stats and the perk picks)                 ]
    //   [ Emergency Contact Perk (its description; 7Zee: None)        ] |
    // The trip name / sticker are the save slot's name and icon (player-facing names, Mistress). Every field has a
    // UISlotHeader above it. Editable fields are white, read-only ones are cards in the row shade. A bad name greys Next
    // (Problem) and shows the game's own reason. Sticker, trip name and contact are UINewGamePage's shared pieces (the
    // Summary shows them too; edits on either page show on both).
    // [SOURCE] Old SaveSetupWindow + NewGameUI (24 characters, name taken, the game's error texts); UICareerCreate's
    //          fields; our UITextBox / UIDropdown / UISlotCard / UIIconPicker.
    // [PERFORMANCE] Built on the page's first visit. Typing updates one text and Next (the taken names are a set read
    //               once per open). Nothing per frame.

    /// <summary>The New Game window's Rancher Information page.</summary>
    internal sealed class UINewGameRancherInfo : UINewGamePage
    {
        private const float SectionGap = UIStyle.Spacing;
        private const float LeftShare = 3f, RightShare = 2f; // 60% / 40% (Mistress)

        public override string Title => CoreUITexts.NewGameRancherInfo.Value;

        public override string Problem(SaveSlotSetup setup) => setup.NameProblem();

        protected override void Build(RectTransform area)
        {
            var columns = Row(area, SectionGap);
            var left = Stack(NewChild(columns, "Left"), SectionGap);
            Flexible(left, width: true, weight: LeftShare);
            var right = Stack(NewChild(columns, "Right"), SectionGap);
            Flexible(right, width: true, weight: RightShare);

            BuildTop(left);
            BuildContact(left);
            BuildMedical(right);
        }

        // ---- Sticker | trip name, rancher ---------------------------------------------------------------------------

        private void BuildTop(Transform column)
        {
            var row = Row(NewChild(column, "Top"), SectionGap);
            Fixed(row, -1f, StickerBlockHeight);

            var sticker = Field(row, CoreUITexts.SlotIcon.Value, out _, centred: true); // [CHANGED] 2026-12-02 (Mistress)
            Fixed(sticker, StickerSize, -1f);
            AddSticker(sticker);

            var fields = Stack(NewChild(row, "Fields"), FieldGap);
            Flexible(fields, width: true);
            var name = Field(fields, CoreUITexts.SlotName.Value, out var nameHeader);
            AddTripName(name, nameHeader);
            AddReadOnly(Field(fields, CoreUITexts.SlotRancher.Value, out _), RancherName(), UITextBox.Height, WindowColor);
        }

        // The current profile's first and last name (Beatrix: "Beatrix LeBeau").
        private static string RancherName()
        {
            var profile = CareerLibrary.Current;
            if (profile == null) return "";
            string name = (profile.FirstName + " " + profile.LastName).Trim();
            return name.Length > 0 ? name : profile.Name;
        }

        // ---- Emergency contact, its perk ----------------------------------------------------------------------------

        // [CHANGED] 2026-12-02 (Mistress): the contact, then its perk below it; the perk takes the rest of the column.
        private void BuildContact(Transform column)
        {
            AddOptionDropdown(Field(column, CoreUITexts.SlotEmergencyContact.Value, out _), SaveSlotColumn.EmergencyContact);

            var perkField = Field(column, CoreUITexts.SlotContactPerk.Value, out _);
            Flexible(perkField, width: false, height: true);
            var perk = AddReadOnly(perkField, "", -1f, WindowColor);
            Flexible(perk.transform.parent, width: false, height: true); // its card fills the field
            perk.alignment = TextAlignmentOptions.TopLeft;
            perk.enableWordWrapping = true;
            OnChange(() =>
            {
                var contact = SaveSlotOptions.Find(SaveSlotColumn.EmergencyContact, Setup.EmergencyContact);
                perk.text = contact != null ? contact.Description : "";
            });
        }

        // ---- Medical history ----------------------------------------------------------------------------------------

        // [CHANGED] 2026-12-02 (Mistress): every entry is its own slot (a light card), stacked from the top; for now
        // just Health. Later the starting stats and the perk picks.
        private void BuildMedical(Transform column)
        {
            var field = Field(column, CoreUITexts.SlotMedicalHistory.Value, out _);
            Flexible(field, width: false, height: true);
            AddReadOnly(field, CoreUITexts.SlotHealth.Format(Setup.StartingHealth), EntryHeight, WindowColor,
                        UISpriteLibrary.IconHealth);
        }
    }
}
