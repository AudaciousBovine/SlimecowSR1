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
        private const int Rows = 3;             // [CHANGED] three rows (Mistress: room for modifiers)
        private const float RowHeight = 48f;    // [CHANGED] was 58 with two rows; keeps ~4 cards in view
        private const float StatIconSize = RowHeight - 4f; // [CHANGED] nearly the full row (Mistress: bigger, less padding)
        private const float CardHeight = Rows * RowHeight + 2f * Padding;
        private const float IconSlotSize = (Rows - 1) * RowHeight; // [CHANGED] rows 2–3 only: the name starts at the left (Mistress)
        private const float IconInset = 4f;
        private const float NameColumnMin = 260f; // room for a 24-character save name
        // [CHANGED] Column widths are measured, not guessed (Mistress: no spare room): icon + gap + the exact width of the
        // widest value each column must hold, at its own font size. Measured once (first card), cached.
        // [PERFORMANCE] Three TMP GetPreferredValues calls per session.
        private const string NarrowSample = "9999";                   // day / ranch / zones (days pass 999 on long saves)
        private const string WideSample = "9,999,999";               // money / slimes / discoveries (money: 7 digits)
        private const string DateSample = "22 Nov 2026 · 1.4.4";      // longest date + version (Mistress)
        private const float CellGap = 6f;                             // icon ↔ value inside a cell
        // [CHANGED] Icon tooltips (Mistress): what each value means. English until Slimecow's own translations exist.
        private const string TipDay = "Day";
        private const string TipRanch = "Ranch expansions";
        private const string TipZones = "Zones visited";
        private const string TipMoney = "Newbucks";
        private const string TipSlimes = "Slimes in corrals";
        private const string TipDiscoveries = "Slimepedia discoveries";
        private const string TipPlayed = "Play time";
        private const string TipCreated = "Created · game version";
        private const float SmallMinSize = 14f;      // [CHANGED] right-column texts shrink down to this before "…"
        private const float NameMinSize = 18f;       // [CHANGED] long names shrink down to this before "…" (Mistress)
        private const float SmallIconSize = StatIconSize; // [CHANGED] right-column icons: same size as the stats (Mistress)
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
            Kit.Kit.Column(back, 0f, new RectOffset(Padding, Padding, Padding, Padding)); // [CHANGED] row 1, then icon + rows 2–3

            var card = back.gameObject.AddComponent<SaveCard>();
            card._back = back;
            card.Summary = summary;
            var button = back.gameObject.AddComponent<Button>();
            button.targetGraphic = back;
            UiStyle.ApplyVanillaTransition(button);
            if (onClick != null) button.onClick.AddListener(() => onClick(card));

            card.Info(back.transform, summary); // [CHANGED] builds the icon slot too (under row 1)
            return card;
        }

        /// <summary>
        /// [CHANGED] A display-only card (e.g. the Continue button's tooltip, Mistress): no button, no icon tooltips and
        /// no raycast targets, so it never takes the mouse from what's under it. Fixed <paramref name="width"/>, the
        /// card's own height. Returns its rect (owned by the caller).
        /// </summary>
        public static RectTransform CreatePreview(Transform parent, GameData.Summary summary, float width)
        {
            var card = Create(parent, summary, null);
            var button = card.GetComponent<Button>();
            if (button != null) DestroyImmediate(button);
            foreach (var tip in card.GetComponentsInChildren<KitTooltipTrigger>(true)) DestroyImmediate(tip);
            foreach (var graphic in card.GetComponentsInChildren<Graphic>(true)) graphic.raycastTarget = false;
            var rect = (RectTransform)card.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(width, CardHeight);
            return rect;
        }

        /// <summary>Shows the card as selected (yellow) or not.</summary>
        public void SetSelected(bool on) => _back.color = on ? Selected : UiStyle.SurfaceRow;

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
            // [CHANGED] Three rows (Mistress's layout); the save icon covers rows 2–3 so the name starts at the left:
            //   [Save name ......................]  [Day]   [Money]        [Played]  play time
            //   [Icon] [Mode]                       [Ranch] [Slimes]       [ ]       last played
            //   [    ] [Modifiers]                  [Zones] [Discoveries]  [Created] date · version
            // Each column has one width for all rows (measured from its widest value) and the left cells are flexible,
            // so the stat and right columns line up at the right edge in every row.
            var extra = Saves.SaveInfo.Load(summary.name); // [CHANGED] Slimecow's per-game info (null = none yet)
            var r1 = Line(card);

            var body = Kit.Kit.NewRect(card, "Body");
            Kit.Kit.Layout(body, preferredHeight: IconSlotSize, minHeight: IconSlotSize);
            Kit.Kit.Row(body, ColumnGap);
            IconSlot(body, summary);
            var info = Kit.Kit.NewRect(body, "Info");
            Kit.Kit.Layout(info, flexibleWidth: 1f);
            Kit.Kit.Column(info, 0f).childAlignment = TextAnchor.MiddleLeft;

            Text(r1, summary.displayName, NameSize, FontStyles.Bold, NameColumnMin, 1f);
            Stat(r1, UiSprites.SaveDays, (summary.day + FirstDay).ToString(), NarrowSample, TipDay);
            Stat(r1, UiSprites.SaveMoney, summary.currency.ToString("N0"), WideSample, TipMoney);
            IconText(r1, UiSprites.SavePlayed, PlayTime(extra?.PlaySeconds), TipPlayed);

            var r2 = Line(info);
            Modifiers(r2); // [CHANGED] middle row (Mistress)
            Stat(r2, UiSprites.SaveRanch, Count(extra?.RanchExpansions), NarrowSample, TipRanch);
            Stat(r2, UiSprites.SaveSlimes, Count(extra?.CorralSlimes), WideSample, TipSlimes);
            IconText(r2, null, LastPlayed(summary.saveTimestamp), null); // text only, right-aligned (Mistress)

            var r3 = Line(info);
            Mode(r3, summary.gameMode); // [CHANGED] bottom row (Mistress)
            Stat(r3, UiSprites.SaveZones, Count(extra?.Zones), NarrowSample, TipZones);
            Stat(r3, UiSprites.SaveDiscoveries, Count(extra?.Discoveries ?? StarterAdjusted(summary.pediaCount)), WideSample, TipDiscoveries);
            IconText(r3, UiSprites.SaveCreated, Date(extra?.Created) + Separator + summary.version, TipCreated);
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

        // [CHANGED] Right column: icon + small text, right-aligned as a group (Mistress), the text shrinking
        // to fit (down to SmallMinSize, then "…"). icon null = text only.
        private static void IconText(Transform line, string icon, string text, string tooltip)
        {
            var cell = Kit.Kit.NewRect(line, "Info");
            Kit.Kit.Row(cell, CellGap).childAlignment = TextAnchor.MiddleRight; // [CHANGED] right-aligned (Mistress)
            if (icon != null) Icon(cell, icon, tooltip, SmallIconSize);
            var label = SmallText(cell, text, TextAlignmentOptions.MidlineRight);
            label.enableAutoSizing = true;
            label.fontSizeMin = SmallMinSize;
            label.fontSizeMax = UiStyle.SmallSize;
            Kit.Kit.Layout(label, flexibleWidth: 0f).minWidth = 0f; // own width; squeezed (and shrunk) only if too long
            float width = SmallIconSize + CellGap + Measure(label, DateSample);
            Kit.Kit.Layout(cell, width, RowHeight, 0f).minWidth = width; // [CHANGED] never stretches (columns line up)
        }

        // [CHANGED] Middle row, above the mode: room for modifier icons (only changed ones, "+N" overflow; Mistress). Empty
        // until modules register modifiers.
        private static void Modifiers(Transform line)
        {
            var cell = Kit.Kit.NewRect(line, "Modifiers");
            var e = Kit.Kit.Layout(cell, NameColumnMin, RowHeight, 1f);
            e.minWidth = NameColumnMin;
            Kit.Kit.Row(cell, CellGap);
        }

        private static TMP_Text SmallText(Transform cell, string text, TextAlignmentOptions align)
        {
            var label = Kit.Kit.Label(cell, text, UiStyle.SmallSize, UiStyle.TextDark, align);
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.enableWordWrapping = false;
            return label;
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
            Kit.Kit.Layout(cell, width, RowHeight, 0f).minWidth = width; // [CHANGED] never stretches (columns line up)
        }

        private static readonly Dictionary<string, float> Measured = new Dictionary<string, float>();
        private const float MinMeasured = 4f; // below this, a measurement failed

        // A sample's width in a label's font and size (+1 for rounding), measured once per sample.
        private static float Measure(TMP_Text label, string sample)
        {
            if (Measured.TryGetValue(sample, out var width)) return width;
            width = Mathf.Ceil(label.GetPreferredValues(sample).x) + 1f;
            // [CHANGED] Only real measurements are kept: TMP returns ~0 on inactive objects, which collapsed the columns
            // of every later card too (Mistress's test).
            if (width > MinMeasured) Measured[sample] = width;
            else Main.Log.Warn($"SaveCard: measuring '{sample}' failed (label inactive?); column may be too narrow.");
            return width;
        }

        private static void Mode(Transform line, PlayerState.GameMode mode)
        {
            // [CHANGED] Icon + name again (modifiers have their own row now); the icon keeps its tooltip.
            var cell = Kit.Kit.NewRect(line, "Mode");
            var e = Kit.Kit.Layout(cell, NameColumnMin, RowHeight, 1f);
            e.minWidth = NameColumnMin;
            Kit.Kit.Row(cell, CellGap);
            Icon(cell, ModeIcon(mode), ModeName(mode));
            var label = Kit.Kit.Label(cell, ModeName(mode), ValueSize, UiStyle.TextDark);
            label.overflowMode = TextOverflowModes.Ellipsis;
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
