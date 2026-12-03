using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Slimecow.Core.Lang;
using Slimecow.Core.SaveData;
using Slimecow.Core.SettingsData;

namespace Slimecow.Core.UI
{
    // [CHANGED] 2026-12-02: new (Mistress; docs/design.md → "New Game and Load Game" → Contract). The New Game window's
    // first page, shown to players as "Contract" (the save slot options, SaveSlotOptions). Mistress's layout, three
    // columns (25% / 25% / 50%) of two cells each (the rows line up):
    //   Game Mode   | Difficulty            | Description (every current pick: "Name: description")
    //   Gameplay    | Modifiers (Add, grey) | Selections (one line per pick; room for each line's profit modifier
    //                                                     and a total, right-aligned, later)
    // Entries are tab buttons (selected = yellow), text only, centred (Mistress: an icon added later centres together
    // with the text as one group). Hovering one shows its
    // description, or why it can't be picked (Rush locks the difficulty). Every pick refreshes column 3. The options'
    // setting lines (SaveSlotOption.Breakdown) aren't shown until game mode and difficulty are decoupled (Mistress).
    // Was UINewGameContract (Mistress: "Contract" is only the player-facing name).
    // [SOURCE] Old SaveSetupWindow (mode columns, Rush's description); our UITabButton / UISlotCard / UITooltip.
    // [PERFORMANCE] Built on the page's first visit. A pick recolours the entries and rebuilds two texts (a
    //               StringBuilder, reused). Nothing per frame.

    /// <summary>The New Game window's Contract page (save slot options).</summary>
    internal sealed class UINewGameSaveOptions : UINewGamePage
    {
        private const float HeaderHeight = 36f;
        private const float Gap = UIWindow.Padding;
        // [CHANGED] 2026-12-02 (Mistress: 25% / 25% / 50%, was three equal columns): the columns' width shares.
        private const float OptionsShare = 1f, SummaryShare = 2f;

        private readonly StringBuilder _text = new StringBuilder();

        public override string Title => CoreUITexts.NewGameContract.Value;

        protected override void Build(RectTransform area)
        {
            var columns = Row(area, Gap);

            var first = Column(NewChild(columns, "Column 1"), Gap, OptionsShare);
            AddOptionTabs(Cell(first, CoreUITexts.SlotColumnGameMode.Value), SaveSlotColumn.GameMode);
            AddOptionTabs(Cell(first, CoreUITexts.SlotColumnGameplay.Value), SaveSlotColumn.Gameplay);

            var second = Column(NewChild(columns, "Column 2"), Gap, OptionsShare);
            AddOptionTabs(Cell(second, CoreUITexts.SlotColumnDifficulty.Value), SaveSlotColumn.Difficulty);
            AddModifierButton(Cell(second, CoreUITexts.SlotColumnModifiers.Value));

            var third = Column(NewChild(columns, "Column 3"), Gap, SummaryShare);
            var description = AddCard(Cell(third, CoreUITexts.SlotDescription.Value), WindowColor);
            var selections = AddCard(Cell(third, CoreUITexts.SlotSelections.Value), WindowColor);
            OnChange(() =>
            {
                description.text = Describe();
                selections.text = ListSelections();
            });
        }

        // ---- Cells ---------------------------------------------------------------------------------------------------

        // A cell: a bold header, then its content (stacked, top). Every cell takes an equal share of its column.
        private static Transform Cell(Transform column, string title)
        {
            var cell = Column(NewChild(column, title), UIScrollList.RowSpacing, 0f);
            // Equal halves whatever the content: preferred 0, so only the flexible share counts (Unity's layout gives
            // bigger cells more otherwise, and the rows wouldn't line up across the columns).
            var share = cell.gameObject.AddComponent<LayoutElement>();
            share.minHeight = share.preferredHeight = 0f;
            share.flexibleHeight = 1f;
            var header = UILabel.Add(cell, title, UIStyle.BodySize, UILabel.TextOnLight, TextAlignmentOptions.Center);
            header.fontStyle = FontStyles.Bold;
            var size = header.gameObject.AddComponent<LayoutElement>();
            size.minHeight = size.preferredHeight = HeaderHeight;
            UIBounce.AddIntroOnly(header.gameObject);
            return cell;
        }

        // A card filling the rest of its cell, holding one text (normal size, top left) that scrolls when it overflows
        // ([CHANGED] 2026-12-02, Mistress: was small and shrinking to fit). The scroll list clips inside the card's
        // padding; its bar only shows while the text overflows.
        private static TextMeshProUGUI AddCard(Transform cell, Color windowColor)
        {
            var card = UISlotCard.Add(cell, windowColor);
            card.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;
            UIBounce.AddIntroOnly(card.gameObject);
            var list = UIScrollList.Add(card.transform, windowColor, background: false, autoHideBar: true,
                                        padding: new RectOffset(0, 0, 0, 0));
            list.Root.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;
            var label = UILabel.Add(list.Content, "", UIStyle.BodySize, UILabel.TextOnLight, TextAlignmentOptions.TopLeft);
            label.enableWordWrapping = true;
            return label;
        }

        // ---- Column 3 (follows every pick) --------------------------------------------------------------------------

        // One paragraph per pick: "Name: description".
        private string Describe()
        {
            _text.Length = 0;
            foreach (var option in SaveSlotOptions.All)
            {
                if (!OnThisPage(option) || !Setup.IsPicked(option)) continue;
                if (_text.Length > 0) _text.Append('\n');
                _text.Append("<b>").Append(option.Name).Append("</b>: ").Append(option.Description);
            }
            return _text.ToString();
        }

        // One line per pick: "Column: Name". Each line's profit modifier (right-aligned) and the total come later.
        private string ListSelections()
        {
            _text.Length = 0;
            foreach (var option in SaveSlotOptions.All)
            {
                if (!OnThisPage(option) || !Setup.IsPicked(option)) continue;
                if (_text.Length > 0) _text.Append('\n');
                _text.Append("<b>").Append(ColumnName(option.Column)).Append("</b>: ").Append(option.Name);
            }
            return _text.ToString();
        }

        // [CHANGED] 2026-12-02: the emergency contact is a pick too, on the Rancher Information page.
        private static bool OnThisPage(SaveSlotOption option) => option.Column != SaveSlotColumn.EmergencyContact;


        // ---- Layout helpers (NewChild / Row: UINewGamePage) -----------------------------------------------------------------------------------------

        // widthShare > 0: a column of the page taking that share of the width; 0: none (a cell).
        private static Transform Column(RectTransform rect, float spacing, float widthShare)
        {
            var layout = rect.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = spacing;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            if (widthShare <= 0f) return rect;
            // Shares whatever the content: preferred 0, so only the flexible share counts (the long description asked
            // for more width otherwise).
            var share = rect.gameObject.AddComponent<LayoutElement>();
            share.minWidth = share.preferredWidth = 0f;
            share.flexibleWidth = widthShare;
            return rect;
        }
    }
}
