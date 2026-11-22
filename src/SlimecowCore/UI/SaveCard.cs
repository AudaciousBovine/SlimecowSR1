using System;
using System.Collections.Generic;
using SlimecowCore.Settings;
using SlimecowCore.UI.Kit;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SlimecowCore.UI
{
    // [CHANGED] One save in the Save Manager (Mistress's layout): a big slot with the save icon on the left, then two
    // tall rows (big icons), so everything about a save is visible at a glance:
    //   [name]              [day]    [ranch]   [zones]        [last played · created]
    //   [mode icon + name]  [money]  [slimes]  [discoveries]  [version]
    // (Modifiers will go under the name later, Mistress.) The three middle columns are icon + value, left-aligned so they line up from card to card. Values the game's save
    // summary doesn't have (ranch upgrades, slimes, zones, created) show "–" until Slimecow's own save data exists.
    // Click selects (no double-click action: Mistress, accidental double-clicks frustrate).
    // [SOURCE] GameData.Summary / GameSummaryPanel / NewGameUI decompiles (fields, "m.gamemode_*" names,
    //          LookupDirector.GetIcon for the save icon). Vanilla selected colour #F6FFA1 from the UI dump.
    // [PERFORMANCE] Built once per card when the window opens. No per-frame work.

    /// <summary>A save summary card. Create with <see cref="Create"/>.</summary>
    internal sealed class SaveCard : MonoBehaviour
    {
        private const float RowHeight = 58f;    // [CHANGED] two tall rows (Mistress: bigger icons)
        private const float StatIconSize = RowHeight - 4f; // [CHANGED] nearly the full row (Mistress: bigger, less padding)
        private const float CardHeight = 2f * RowHeight + 2f * Padding;
        private const float IconSlotSize = CardHeight - 2f * Padding;
        private const float IconInset = 4f;
        private const float NameColumnMin = 260f; // room for a 24-character save name
        private const float StatColumnWidth = 130f;
        private const float RightColumnWidth = 250f; // "3 days ago · Created 22 Nov 2026"
        private const float ColumnGap = 12f;
        private const float NameSize = 28f;
        private const float ValueSize = UiStyle.BodySize;
        private const int Padding = 8;
        private const string Missing = "–"; // not in the game's summary yet
        private const string ModeKeyPrefix = "m.gamemode_";
        private const string ClassicName = "Classic"; // [CHANGED] the game's Adventure mode (Mistress)
        private const string CreatedLabel = " · Created ";
        private static readonly Color Selected = new Color32(0xF6, 0xFF, 0xA1, 0xFF); // vanilla selected card

        // The game's modes → Mistress's mode icons (the old Rush mode shares Rush's).
        private static readonly Dictionary<PlayerState.GameMode, string> ModeIcons = new Dictionary<PlayerState.GameMode, string>
        {
            { PlayerState.GameMode.CLASSIC, UiSprites.ModeAdventure },
            { PlayerState.GameMode.CASUAL, UiSprites.ModeCasual },
            { PlayerState.GameMode.TIME_LIMIT, UiSprites.ModeRush },
            { PlayerState.GameMode.TIME_LIMIT_V2, UiSprites.ModeRush },
        };

        private Image _back;

        /// <summary>The save this card shows.</summary>
        public GameData.Summary Summary { get; private set; }

        /// <summary>Builds a card for <paramref name="summary"/>; <paramref name="onClick"/> runs when it's clicked.</summary>
        public static SaveCard Create(Transform parent, GameData.Summary summary, Action<SaveCard> onClick)
        {
            var back = Kit.Kit.Slot(parent);
            back.name = "Save " + summary.displayName;
            Kit.Kit.Layout(back, preferredHeight: CardHeight, minHeight: CardHeight);
            Kit.Kit.Row(back, ColumnGap, new RectOffset(Padding, Padding, Padding, Padding));

            var card = back.gameObject.AddComponent<SaveCard>();
            card._back = back;
            card.Summary = summary;
            var button = back.gameObject.AddComponent<Button>();
            button.targetGraphic = back;
            UiStyle.ApplyVanillaTransition(button);
            button.onClick.AddListener(() => onClick(card));

            IconSlot(back.transform, summary);
            card.Info(back.transform, summary);
            return card;
        }

        /// <summary>Shows the card as selected (yellow) or not.</summary>
        public void SetSelected(bool on) => _back.color = on ? Selected : UiStyle.SlotTint;

        // The big slot on the left with the save's icon.
        private static void IconSlot(Transform card, GameData.Summary summary)
        {
            var slot = Kit.Kit.Panel(card);
            slot.name = "IconSlot";
            slot.raycastTarget = false;
            var size = Kit.Kit.Layout(slot, IconSlotSize, IconSlotSize);
            size.minWidth = IconSlotSize; // [CHANGED] was squeezed to a sliver by the flexible info column
            var icon = Kit.Kit.NewRect(slot.transform, "Icon").gameObject.AddComponent<Image>();
            icon.sprite = SaveIcon(summary);
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            Kit.Kit.Fill(icon.rectTransform, IconInset, IconInset, IconInset, IconInset);
        }

        private void Info(Transform card, GameData.Summary summary)
        {
            var info = Kit.Kit.NewRect(card, "Info");
            Kit.Kit.Layout(info, flexibleWidth: 1f);
            var column = Kit.Kit.Column(info, 0f);
            column.childAlignment = TextAnchor.MiddleLeft;

            var r1 = Line(info);
            Text(r1, summary.displayName, NameSize, FontStyles.Bold, NameColumnMin, 1f);
            Stat(r1, UiSprites.SaveDays, summary.day.ToString());
            Stat(r1, UiSprites.SaveRanch, Missing);
            Stat(r1, UiSprites.SaveZones, Missing);
            Text(r1, LastPlayed(summary.saveTimestamp) + CreatedLabel + Missing, UiStyle.SmallSize, FontStyles.Normal,
                 RightColumnWidth, 0f, true);

            var r2 = Line(info);
            Mode(r2, summary.gameMode);
            Stat(r2, UiSprites.SaveMoney, summary.currency.ToString("N0"));
            Stat(r2, UiSprites.SaveSlimes, Missing);
            Stat(r2, UiSprites.SaveDiscoveries, summary.pediaCount.ToString());
            Text(r2, summary.version, UiStyle.SmallSize, FontStyles.Normal, RightColumnWidth, 0f, true);
        }

        // ---- Cells ------------------------------------------------------------------------------------------------

        private static Transform Line(Transform info)
        {
            var line = Kit.Kit.NewRect(info, "Line");
            Kit.Kit.Layout(line, preferredHeight: RowHeight, minHeight: RowHeight);
            Kit.Kit.Row(line, ColumnGap);
            return line;
        }

        private static void Text(Transform line, string text, float size, FontStyles style, float width, float flexible,
                                 bool alignRight = false)
        {
            var label = Kit.Kit.Label(line, text, size, UiStyle.TextDark,
                alignRight ? TextAlignmentOptions.MidlineRight : TextAlignmentOptions.MidlineLeft);
            label.fontStyle = style;
            label.overflowMode = TextOverflowModes.Ellipsis;
            var e = Kit.Kit.Layout(label, width, RowHeight, flexible);
            e.minWidth = width;
        }

        // Icon + value, fixed width, left-aligned (so the columns line up between cards).
        private static void Stat(Transform line, string icon, string value)
        {
            var cell = Kit.Kit.NewRect(line, "Stat");
            Kit.Kit.Layout(cell, StatColumnWidth, RowHeight).minWidth = StatColumnWidth;
            Kit.Kit.Row(cell, 6f);
            Icon(cell, icon);
            var label = Kit.Kit.Label(cell, value, ValueSize, UiStyle.TextDark);
            label.overflowMode = TextOverflowModes.Ellipsis;
            Kit.Kit.Layout(label, flexibleWidth: 1f);
        }

        private static void Mode(Transform line, PlayerState.GameMode mode)
        {
            var cell = Kit.Kit.NewRect(line, "Mode");
            var e = Kit.Kit.Layout(cell, NameColumnMin, RowHeight, 1f);
            e.minWidth = NameColumnMin;
            Kit.Kit.Row(cell, 6f);
            Icon(cell, ModeIcon(mode));
            var label = Kit.Kit.Label(cell, ModeName(mode), ValueSize, UiStyle.TextDark);
            Kit.Kit.Layout(label, flexibleWidth: 1f);
        }

        /// <summary>[CHANGED] A mode's icon (Mistress's art); unknown modes get Classic's.</summary>
        internal static string ModeIcon(PlayerState.GameMode mode) =>
            ModeIcons.TryGetValue(mode, out var sprite) ? sprite : UiSprites.ModeAdventure;

        /// <summary>
        /// [CHANGED] A mode's name as Slimecow shows it: the game's text, except Adventure, which is "Classic" here
        /// (Mistress; "Adventure" names the category). Both Rush versions read as Rush.
        /// </summary>
        internal static string ModeName(PlayerState.GameMode mode)
        {
            if (mode == PlayerState.GameMode.CLASSIC) return ClassicName;
            if (mode == PlayerState.GameMode.TIME_LIMIT) mode = PlayerState.GameMode.TIME_LIMIT_V2;
            return GameText.Get(ModeKeyPrefix + mode.ToString().ToLowerInvariant(), mode.ToString());
        }

        private static void Icon(Transform cell, string sprite)
        {
            var icon = Kit.Kit.Picture(cell, "Icon", sprite, Color.white);
            icon.raycastTarget = false;
            Kit.Kit.Layout(icon, StatIconSize, StatIconSize);
        }

        // ---- Values -----------------------------------------------------------------------------------------------

        private static Sprite SaveIcon(GameData.Summary summary)
        {
            try { return SRSingleton<GameContext>.Instance.LookupDirector.GetIcon(summary.iconId); }
            catch (Exception e) { Main.Log.Warn($"SaveCard: icon for '{summary.displayName}' not found: {e.Message}"); return null; }
        }

        /// <summary>"Today", "Yesterday", "N days ago", or the date for older saves (local time).</summary>
        internal static string LastPlayed(DateTimeOffset when)
        {
            if (when == DateTimeOffset.MinValue) return Missing;
            var local = when.ToLocalTime().Date;
            int days = (int)(DateTime.Now.Date - local).TotalDays;
            if (days <= 0) return "Today";
            if (days == 1) return "Yesterday";
            if (days < 30) return days + " days ago";
            return local.ToString("d MMM yyyy");
        }
    }
}
