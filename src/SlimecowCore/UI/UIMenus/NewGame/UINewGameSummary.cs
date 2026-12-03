using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Slimecow.Core.Lang;
using Slimecow.Core.SaveData;

namespace Slimecow.Core.UI
{
    // [CHANGED] 2026-12-02: new (Mistress; docs/design.md → "New Game and Load Game" → Layout). The New Game window's
    // Summary page: everything on one screen, editable here too; the window's Travel To The Range starts from here.
    // Mistress's layout ([CHANGED] 2026-12-03: two halves 60% / 40%; the contact under the trip name, the summary from
    // the top of the panel; was a top row over three columns 25 / 25 / 50):
    //   [ Trip Sticker ] [ Trip Name         ]     | Summary (scrolls, top to bottom):
    //                    [ Emergency Contact ]     |   Game Mode / Difficulty / Gameplay / (Modifiers: hidden if none)
    //   Game Mode (dropdown)  | Difficulty (dropdown)   |   (gap) Starting Health / Starting Funds / Starting Equipment
    //   Gameplay (tab buttons)| Modifiers (Add, greyed) |
    // Every summary entry is its own light slot: hover shows its description, a click does
    // nothing yet (Mistress: each will edit its value on the spot, built later). The pieces it shares with Contract and
    // Rancher Information are UINewGamePage's; edits show on every page.
    // [SOURCE] Our UINewGamePage pieces, UIScrollList, UISlotCard.AddButton.
    // [PERFORMANCE] Built on the page's first visit. The selection slots are reused (texts set on every change, extra
    //               ones hidden), never rebuilt; typing the trip name only sets their texts again. Nothing per frame.

    /// <summary>The New Game window's Summary page.</summary>
    internal sealed class UINewGameSummary : UINewGamePage
    {
        private const float SectionGap = UIStyle.Spacing;
        private const float LeftShare = 3f, SummaryShare = 2f; // 60% / 40% (Mistress, 2026-12-03)
        // The top block: trip name over the emergency contact (a dropdown, taller than Rancher Information's text box).
        private const float TopHeight = HeaderSpace + TripNameHeight + FieldGap + HeaderSpace + DropdownHeight;
        private const string EntryFormat = "<b>{0}</b>: {1}";
        private static readonly SaveSlotColumn[] SummaryColumns =
            { SaveSlotColumn.GameMode, SaveSlotColumn.Difficulty, SaveSlotColumn.Gameplay };

        private readonly List<Entry> _selections = new List<Entry>(); // reused slots, in order
        private Transform _selectionList;

        private struct Entry
        {
            public GameObject Slot;
            public TextMeshProUGUI Text;
        }

        public override string Title => CoreUITexts.NewGameSummary.Value;

        // Starting needs every page's answers; for now that's the trip name.
        public override string Problem(SaveSlotSetup setup) => setup.NameProblem();

        protected override void Build(RectTransform area)
        {
            _selections.Clear();
            var halves = Row(area, SectionGap);
            var left = Stack(NewChild(halves, "Left"), SectionGap);
            Flexible(left, width: true, weight: LeftShare);
            var right = Stack(NewChild(halves, "Right"), SectionGap);
            Flexible(right, width: true, weight: SummaryShare);

            BuildTop(left);
            var columns = Row(NewChild(left, "Columns"), SectionGap);
            Flexible(columns, width: false, height: true);
            var first = Stack(NewChild(columns, "Column 1"), SectionGap);
            Flexible(first, width: true);
            AddOptionDropdown(Field(first, CoreUITexts.SlotColumnGameMode.Value, out _), SaveSlotColumn.GameMode);
            AddOptionTabs(Field(first, CoreUITexts.SlotColumnGameplay.Value, out _), SaveSlotColumn.Gameplay);

            var second = Stack(NewChild(columns, "Column 2"), SectionGap);
            Flexible(second, width: true);
            AddOptionDropdown(Field(second, CoreUITexts.SlotColumnDifficulty.Value, out _), SaveSlotColumn.Difficulty);
            AddModifierButton(Field(second, CoreUITexts.SlotColumnModifiers.Value, out _));

            BuildSummary(right);
        }

        // ---- Sticker | trip name over emergency contact (the sticker centred on the two) ----------------------------

        private void BuildTop(Transform column)
        {
            var row = Row(NewChild(column, "Top"), SectionGap);
            Fixed(row, -1f, TopHeight);
            var layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.childForceExpandHeight = false;
            layout.childAlignment = TextAnchor.MiddleLeft; // the sticker centred on the two fields

            var sticker = Field(row, CoreUITexts.SlotIcon.Value, out _, centred: true);
            Fixed(sticker, StickerSize, -1f);
            AddSticker(sticker);

            var fields = Stack(NewChild(row, "Fields"), FieldGap);
            Flexible(fields, width: true);
            var name = Field(fields, CoreUITexts.SlotName.Value, out var nameHeader);
            AddTripName(name, nameHeader);
            AddOptionDropdown(Field(fields, CoreUITexts.SlotEmergencyContact.Value, out _), SaveSlotColumn.EmergencyContact);
        }

        // ---- Summary ------------------------------------------------------------------------------------------------

        private void BuildSummary(Transform column)
        {
            var field = Field(column, CoreUITexts.NewGameSummary.Value, out _);
            Flexible(field, width: false, height: true);
            var list = UIScrollList.Add(field, WindowColor, background: false, autoHideBar: true, padding: new RectOffset(0, 0, 0, 0));
            Flexible(list.Root, width: false, height: true); // down to the bottom; scrolls when the entries need more
            var content = list.Content; // the list's own column stacks the two blocks, a gap between
            content.GetComponent<VerticalLayoutGroup>().spacing = SectionGap;

            _selectionList = Stack(NewChild(content, "Selections"), UIScrollList.RowSpacing);
            var starting = Stack(NewChild(content, "Starting"), UIScrollList.RowSpacing);
            AddEntry(starting, CoreUITexts.SlotStartingHealth.Value, Setup.StartingHealth.ToString(), null, UISpriteLibrary.IconHealth);
            AddEntry(starting, CoreUITexts.SlotStartingFunds.Value, Setup.StartingFunds.ToString(), null, UISpriteLibrary.IconFunds);
            AddEntry(starting, CoreUITexts.SlotStartingEquipment.Value, CoreUITexts.SlotStandardIssue.Value, EquipmentList(), null);
            OnChange(ShowSelections);
        }

        // One slot per pick in Game Mode, Difficulty, Gameplay (Modifiers join here once they exist; hidden while none).
        private void ShowSelections()
        {
            int used = 0;
            foreach (var column in SummaryColumns)
                foreach (var option in SaveSlotOptions.All)
                {
                    if (option.Column != column || !Setup.IsPicked(option)) continue;
                    var entry = used < _selections.Count ? _selections[used] : NewSelection();
                    entry.Slot.SetActive(true);
                    entry.Text.text = string.Format(EntryFormat, ColumnName(column), option.Name);
                    UITooltip.SetText(entry.Slot, option.Description);
                    SetSlotIcon(entry.Slot.transform, option.Icon); // [CHANGED] 2026-12-02 (Mistress)
                    used++;
                }
            for (int i = used; i < _selections.Count; i++) _selections[i].Slot.SetActive(false);
        }

        private Entry NewSelection()
        {
            var entry = AddEntry(_selectionList, "", "", null, null);
            _selections.Add(entry);
            return entry;
        }

        // A light slot ("Label: value"), a button that does nothing yet (each will edit its value on the spot, Mistress).
        private Entry AddEntry(Transform parent, string label, string value, string description, string icon)
        {
            var slot = UISlotCard.AddButton(parent, WindowColor, NotYet);
            SetSlotIcon(slot, icon);
            Fixed(slot.transform, -1f, EntryHeight); // [CHANGED] 2026-12-02 (Mistress): a button's face high, like the other entries
            var text = UILabel.Add(slot.transform, label.Length > 0 ? string.Format(EntryFormat, label, value) : "",
                                   UIStyle.BodySize, UILabel.TextOnLight, TextAlignmentOptions.Left);
            text.enableWordWrapping = false;
            text.overflowMode = TextOverflowModes.Overflow;
            Flexible(text.transform, width: false, height: true); // centred on the slot
            if (!string.IsNullOrEmpty(description)) UITooltip.SetText(slot.gameObject, description);
            return new Entry { Slot = slot.gameObject, Text = text };
        }

        // The equipment's names, one per line (the Standard Issue slot's tooltip).
        private static string EquipmentList()
        {
            var items = SaveSlotOptions.StartingEquipment();
            var names = new string[items.Count];
            for (int i = 0; i < items.Count; i++) names[i] = items[i].Name;
            return string.Join("\n", names);
        }

        // [TEMPORARY] clicking a summary slot will edit its value on the spot (Mistress, built later).
        private static void NotYet() { }
    }
}
