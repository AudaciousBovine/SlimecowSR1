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
        // [CHANGED] Column widths are measured, not guessed (Mistress: no spare room): icon + gap + the exact width of the
        // widest value each column must hold, at its own font size. Measured once (first card), cached.
        // [PERFORMANCE] Three TMP GetPreferredValues calls per session.
        private const string StatSample = "999";                      // ranch / zones / slimes / discoveries
        private const string WideStatSample = "9,999,999";            // day / money (money up to 7 digits)
        private const string DateSample = "22 Nov 2026 · 1.4.4";      // longest date + version (Mistress)
        private const float CellGap = 6f;                             // icon ↔ value inside a cell
        // [CHANGED] Icon tooltips (Mistress): what each value means. English until Slimecow's own translations exist.
        private const string TipDay = "Day";
        private const string TipRanch = "Ranch expansions";
        private const string TipZones = "Zones visited";
        private const string TipMoney = "Newbucks";
        private const string TipSlimes = "Slimes in corrals";
        private const string TipDiscoveries = "Slimepedia discoveries";
        private const string TipPlayed = "Play time · last played";
        private const string TipCreated = "Created · game version";
        private const float NameMinSize = 18f;       // [CHANGED] long names shrink down to this before "…" (Mistress)
        private const float SmallIconSize = 36f;     // [CHANGED] right-column icons (small text)
        private const float ColumnGap = 12f;         // save icon ↔ info
        private const float LineGap = 4f;            // [CHANGED] between the columns of a line (Mistress)
        private const float NameSize = 28f;
        private const float ValueSize = UiStyle.BodySize;
        private const int Padding = 8;
        private const string Missing = "–"; // unknown (older saves have no Slimecow info until saved once)
        private const string DateFormat = "d MMM yyyy";
        private const string ModeKeyPrefix = "m.gamemode_";
        private const string ClassicName = "Classic"; // [CHANGED] the game's Adventure mode (Mistress)
        private const string Separator = " · ";
        private const int FirstDay = 1; // [CHANGED] the game counts days from 0; shown from Day 1 (Mistress)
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

            var extra = Saves.SaveInfo.Load(summary.name); // [CHANGED] Slimecow's per-game info (null = none yet)
            var r1 = Line(info);
            Text(r1, summary.displayName, NameSize, FontStyles.Bold, NameColumnMin, 1f);
            Stat(r1, UiSprites.SaveDays, (summary.day + FirstDay).ToString(), WideStatSample, TipDay);
            Stat(r1, UiSprites.SaveRanch, Count(extra?.RanchExpansions), StatSample, TipRanch);
            Stat(r1, UiSprites.SaveZones, Count(extra?.Zones), StatSample, TipZones);
            // [CHANGED] Right column (Mistress): [played icon] play time · last played / [created icon] date · version.
            IconText(r1, UiSprites.SavePlayed, PlayTime(extra?.PlaySeconds) + Separator + LastPlayed(summary.saveTimestamp), TipPlayed);

            var r2 = Line(info);
            Mode(r2, summary.gameMode);
            Stat(r2, UiSprites.SaveMoney, summary.currency.ToString("N0"), WideStatSample, TipMoney); // [CHANGED] up to 7 digits
            Stat(r2, UiSprites.SaveSlimes, Count(extra?.CorralSlimes), StatSample, TipSlimes);
            Stat(r2, UiSprites.SaveDiscoveries, Count(extra?.Discoveries ?? StarterAdjusted(summary.pediaCount)), StatSample, TipDiscoveries);
            IconText(r2, UiSprites.SaveCreated, Date(extra?.Created) + Separator + summary.version, TipCreated);
        }

        // ---- Cells ------------------------------------------------------------------------------------------------

        private static Transform Line(Transform info)
        {
            var line = Kit.Kit.NewRect(info, "Line");
            Kit.Kit.Layout(line, preferredHeight: RowHeight, minHeight: RowHeight);
            Kit.Kit.Row(line, LineGap); // [CHANGED] tighter (Mistress)
            return line;
        }

        private static void Text(Transform line, string text, float size, FontStyles style, float width, float flexible,
                                 bool alignRight = false)
        {
            var label = Kit.Kit.Label(line, text, size, UiStyle.TextDark,
                alignRight ? TextAlignmentOptions.MidlineRight : TextAlignmentOptions.MidlineLeft);
            label.fontStyle = style;
            label.overflowMode = TextOverflowModes.Ellipsis;
            // [CHANGED] Shrinks to fit (Mistress: long save names); "…" only below NameMinSize. One line only.
            // [PERFORMANCE] TMP's auto-size runs a few layout passes when the text is set (once per card build).
            label.enableWordWrapping = false;
            label.enableAutoSizing = true;
            label.fontSizeMin = Mathf.Min(NameMinSize, size);
            label.fontSizeMax = size;
            var e = Kit.Kit.Layout(label, width, RowHeight, flexible);
            e.minWidth = width;
        }

        // [CHANGED] Small icon + right-aligned small text (the right column), so the version no longer gets cut off.
        private static void IconText(Transform line, string icon, string text, string tooltip)
        {
            var cell = Kit.Kit.NewRect(line, "Info");
            Kit.Kit.Row(cell, CellGap).childAlignment = TextAnchor.MiddleRight;
            Icon(cell, icon, tooltip, SmallIconSize);
            var label = Kit.Kit.Label(cell, text, UiStyle.SmallSize, UiStyle.TextDark, TextAlignmentOptions.MidlineRight);
            label.overflowMode = TextOverflowModes.Ellipsis;
            Kit.Kit.Layout(label, flexibleWidth: 0f).minWidth = 0f;
            float width = SmallIconSize + CellGap + Measure(label, DateSample);
            Kit.Kit.Layout(cell, width, RowHeight).minWidth = width;
        }

        // Icon + value, fixed width, left-aligned (so the columns line up between cards). [CHANGED] The width fits
        // <paramref name="widest"/> exactly.
        private static void Stat(Transform line, string icon, string value, string widest, string tooltip)
        {
            var cell = Kit.Kit.NewRect(line, "Stat");
            Kit.Kit.Row(cell, CellGap);
            Icon(cell, icon, tooltip);
            var label = Kit.Kit.Label(cell, value, ValueSize, UiStyle.TextDark);
            label.overflowMode = TextOverflowModes.Ellipsis;
            Kit.Kit.Layout(label, flexibleWidth: 1f);
            float width = StatIconSize + CellGap + Measure(label, widest);
            Kit.Kit.Layout(cell, width, RowHeight).minWidth = width;
        }

        private static readonly Dictionary<string, float> Measured = new Dictionary<string, float>();

        // A sample's width in a label's font and size (+1 for rounding), measured once per sample.
        private static float Measure(TMP_Text label, string sample)
        {
            if (Measured.TryGetValue(sample, out var width)) return width;
            width = Mathf.Ceil(label.GetPreferredValues(sample).x) + 1f;
            Measured[sample] = width;
            return width;
        }

        private static void Mode(Transform line, PlayerState.GameMode mode)
        {
            // [CHANGED] Icon only, its name as the icon's tooltip; the rest of the cell is free for modifier icons later
            // (Mistress), left-aligned after the mode icon.
            var cell = Kit.Kit.NewRect(line, "Mode");
            var e = Kit.Kit.Layout(cell, NameColumnMin, RowHeight, 1f);
            e.minWidth = NameColumnMin;
            Kit.Kit.Row(cell, CellGap);
            Icon(cell, ModeIcon(mode), ModeName(mode));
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

        // [CHANGED] tooltip: what the icon stands for, shown on mouse hover (Mistress; icons aren't selectable). The
        // icon then catches the mouse; clicks still reach the card's button (it has no click handler of its own).
        private static void Icon(Transform cell, string sprite, string tooltip, float size = StatIconSize)
        {
            var icon = Kit.Kit.Picture(cell, "Icon", sprite, Color.white);
            icon.raycastTarget = tooltip != null;
            Kit.Kit.Layout(icon, size, size);
            if (tooltip != null) Kit.Kit.AddTooltip(icon.gameObject, tooltip, onHover: true, onSelect: false);
        }

        // ---- Values -----------------------------------------------------------------------------------------------

        private static Sprite SaveIcon(GameData.Summary summary)
        {
            try { return SRSingleton<GameContext>.Instance.LookupDirector.GetIcon(summary.iconId); }
            catch (Exception e) { Main.Log.Warn($"SaveCard: icon for '{summary.displayName}' not found: {e.Message}"); return null; }
        }

        // [CHANGED] A value from Slimecow's info, or "–" when unknown (older saves until saved once).
        private static string Count(int? value) => value.HasValue ? value.Value.ToString() : Missing;

        // [CHANGED] Saves without Slimecow info: the game's count minus the entries every new game starts with (Mistress
        // counted 26). Saves with info store the exact value (from the game's own starting list).
        private const int StarterPediaEntries = 26;
        private static int StarterAdjusted(int pediaCount) => Math.Max(0, pediaCount - StarterPediaEntries);

        // "45m", "3h 05m"; "–" when unknown. Under a minute reads as "<1m".
        private static string PlayTime(double? seconds)
        {
            if (!seconds.HasValue) return Missing;
            var t = TimeSpan.FromSeconds(seconds.Value);
            if (t.TotalMinutes < 1d) return "<1m";
            int hours = (int)t.TotalHours;
            return hours > 0 ? $"{hours}h {t.Minutes:00}m" : $"{t.Minutes}m";
        }

        private static string Date(DateTimeOffset? when) =>
            when.HasValue ? when.Value.ToLocalTime().ToString(DateFormat) : Missing;

        /// <summary>"Today", "Yesterday", "N days ago", or the date for older saves (local time).</summary>
        internal static string LastPlayed(DateTimeOffset when)
        {
            if (when == DateTimeOffset.MinValue) return Missing;
            var local = when.ToLocalTime().Date;
            int days = (int)(DateTime.Now.Date - local).TotalDays;
            if (days <= 0) return "Today";
            if (days == 1) return "Yesterday";
            if (days < 30) return days + " days ago";
            return local.ToString(DateFormat);
        }
    }
}
