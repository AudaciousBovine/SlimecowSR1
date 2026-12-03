using TMPro;
using UnityEngine;
using Slimecow.Core.Lang;
using Slimecow.Core.SaveData;

namespace Slimecow.Core.UI
{
    // [CHANGED] 2026-12-02: new (Mistress; was the "Supplies" page). The New Game window's Bag Check-In page, Mistress's
    // layout (columns 60% / 40%):
    //   [ Starting Funds: 250 (fixed until it can be changed)     ] | [ Description: later the perks / penalties of  ]
    //   [ Equipment: one light slot per item (Vacpack, Slimepedia, ] | [ your picks; for now "Standard Issue         ]
    //   [ Standard Issue Boots); later an icon grid                ] | [ Equipment and Starting Funds for Ranchers." ]
    // [SOURCE] Our UINewGamePage field helpers (shared with Rancher Information).
    // [PERFORMANCE] Built on the page's first visit; nothing per frame.

    /// <summary>The New Game window's Bag Check-In page.</summary>
    internal sealed class UINewGameBagCheckIn : UINewGamePage
    {
        private const float SectionGap = UIStyle.Spacing;
        private const float LeftShare = 3f, RightShare = 2f; // 60% / 40% (Mistress)

        public override string Title => CoreUITexts.NewGameBagCheckIn.Value;

        public override void Build(RectTransform area, Color windowColor, SaveSlotSetup setup)
        {
            var columns = Row(area, SectionGap);
            var left = Stack(NewChild(columns, "Left"), SectionGap);
            Flexible(left, width: true, weight: LeftShare);
            var right = Stack(NewChild(columns, "Right"), SectionGap);
            Flexible(right, width: true, weight: RightShare);

            AddReadOnly(Field(left, CoreUITexts.SlotStartingFunds.Value, out _), setup.StartingFunds.ToString(),
                        UITextBox.Height, windowColor);

            var equipment = Field(left, CoreUITexts.SlotEquipment.Value, out _);
            Flexible(equipment, width: false, height: true);
            foreach (var item in SaveSlotOptions.StartingEquipment())
                AddReadOnly(equipment, item, UITextBox.Height, windowColor);

            var description = Field(right, CoreUITexts.SlotDescription.Value, out _);
            Flexible(description, width: false, height: true);
            var text = AddReadOnly(description, CoreUITexts.SlotBagDescription.Value, -1f, windowColor);
            Flexible(text.transform.parent, width: false, height: true); // its card fills the field
            text.alignment = TextAlignmentOptions.TopLeft;
            text.enableWordWrapping = true;
        }
    }
}
