using System;
using System.Collections.Generic;
using Slimecow.Core.Foundation;
using Slimecow.Core.Lang;
using Slimecow.Core.UI;

namespace Slimecow.Core.SaveData
{
    // [CHANGED] 2026-12-02: new (Mistress; docs/design.md → "New Game and Load Game" → Contract). The catalogue of what a
    // save slot can be set up with, in three columns: game mode, difficulty, gameplay. Players see this as the "Contract"
    // with 7Zee; internally it's save slot options (Mistress). New Game and later Edit Save read it; modules will add
    // their own options here. Unbuilt options (Sandbox, Expedition, Nightmare, Hardcore, Survival) are added when built.
    // Texts: the game's own where it has them (Story uses the game's Adventure text, Mistress: from the game's
    // descriptions); Adventure's description, Vanilla and every breakdown line are placeholders until game mode and
    // difficulty are decoupled.
    // [SOURCE] NewGameUI decompile (mode names / descriptions "m.gamemode_*" / "m.desc.gamemode_*", Rush's high score).
    // [PERFORMANCE] Built once on first use; texts are looked up when shown (they follow the language).

    /// <summary>The save slot options (the player-facing "Contract"). Read <see cref="All"/> or <see cref="In"/>.</summary>
    public static class SaveSlotOptions
    {
        // Ids are stored in files: never change them.
        /// <summary>Game mode: Story (the game's Classic / Casual).</summary>
        public const string Story = "story";
        /// <summary>Game mode: Rush (the game's TIME_LIMIT_V2).</summary>
        public const string Rush = "rush";
        /// <summary>Difficulty: Casual (no tarr).</summary>
        public const string Casual = "casual";
        /// <summary>Difficulty: Adventure (the game's standard).</summary>
        public const string Adventure = "adventure";
        /// <summary>Gameplay: Vanilla, the "none" entry (on when nothing else is).</summary>
        public const string Vanilla = "vanilla";
        /// <summary>[CHANGED] 2026-12-02: emergency contact: 7Zee Emergency Contact Services (the default; no perk).</summary>
        public const string SevenZee = "7zee";

        private static List<SaveSlotOption> _all;

        /// <summary>Every option, in column order and then display order. Never null.</summary>
        public static IReadOnlyList<SaveSlotOption> All => _all ?? (_all = Build());

        /// <summary>The options shown in <paramref name="column"/> (hidden ones left out), into <paramref name="into"/> (cleared).</summary>
        public static void In(SaveSlotColumn column, List<SaveSlotOption> into)
        {
            into.Clear();
            foreach (var option in All)
                if (option.Column == column && !option.Hidden) into.Add(option);
        }

        /// <summary>The option with <paramref name="id"/> in <paramref name="column"/>, or null (e.g. an id from an old file).</summary>
        public static SaveSlotOption Find(SaveSlotColumn column, string id)
        {
            foreach (var option in All)
                if (option.Column == column && option.Id == id) return option;
            return null;
        }

        private static List<SaveSlotOption> Build() => new List<SaveSlotOption>
        {
            new SaveSlotOption(Story, SaveSlotColumn.GameMode, UISpriteLibrary.IconGameModeStory,
                () => CoreUITexts.SlotStory.Value,
                () => VanillaText.Get("m.desc.gamemode_classic", CoreUITexts.SlotStoryDescription.Value),
                Line(CoreUITexts.SlotLineTimeLimit, CoreUITexts.SlotValueNone)),
            new SaveSlotOption(Rush, SaveSlotColumn.GameMode, UISpriteLibrary.IconGameModeRush,
                () => VanillaText.Get("m.gamemode_time_limit_v2", CoreUITexts.SlotRush.Value),
                RushDescription,
                Line(CoreUITexts.SlotLineTimeLimit, CoreUITexts.SlotValueOn)),
            new SaveSlotOption(Casual, SaveSlotColumn.Difficulty, UISpriteLibrary.IconDifficultyCasual,
                () => VanillaText.Get("m.gamemode_casual", CoreUITexts.SlotCasual.Value),
                () => VanillaText.Get("m.desc.gamemode_casual", CoreUITexts.SlotCasualDescription.Value),
                Line(CoreUITexts.SlotLineTarr, CoreUITexts.SlotValueOff)),
            new SaveSlotOption(Adventure, SaveSlotColumn.Difficulty, UISpriteLibrary.IconDifficultyAdventure,
                () => VanillaText.Get("m.gamemode_classic", CoreUITexts.SlotAdventure.Value),
                () => CoreUITexts.SlotAdventureDescription.Value,
                Line(CoreUITexts.SlotLineTarr, CoreUITexts.SlotValueOn)),
            new SaveSlotOption(Vanilla, SaveSlotColumn.Gameplay, UISpriteLibrary.IconGameplayVanilla,
                () => CoreUITexts.SlotVanilla.Value,
                () => CoreUITexts.SlotVanillaDescription.Value,
                Line(CoreUITexts.SlotLineExtraRules, CoreUITexts.SlotValueNone)),
            // [CHANGED] 2026-12-02 (design: the default when you have nobody; perks come later with the debt). Its
            // description is its perk.
            new SaveSlotOption(SevenZee, SaveSlotColumn.EmergencyContact, UISpriteLibrary.IconContactSevenZee,
                () => CoreUITexts.SlotSevenZee.Value,
                () => CoreUITexts.SlotPerkNone.Value),
        };

        /// <summary>
        /// [CHANGED] 2026-12-02 (Mistress): the equipment a new game starts with, by name (Bag Check-In). The same for
        /// every setup for now; per game mode later (takes the setup then; e.g. a crash landing lists only your clothes).
        /// </summary>
        public static IReadOnlyList<SaveSlotItem> StartingEquipment() => new[]
        {
            new SaveSlotItem(CoreUITexts.SlotItemVacpack.Value, UISpriteLibrary.IconEquipmentVacpack), // [CHANGED] 2026-12-03: Mistress's art
            new SaveSlotItem(CoreUITexts.SlotItemSlimepedia.Value, UISpriteLibrary.IconEquipmentSlimepedia),
            new SaveSlotItem(CoreUITexts.SlotItemBoots.Value, UISpriteLibrary.IconEquipmentBoots),
        };

        private static SaveSlotLine Line(LanguageEntry label, LanguageEntry value) =>
            new SaveSlotLine(() => label.Value, () => value.Value);

        // NewGameUI.SetGameMode: Rush shows the best score once there is one (read where the game reads it).
        private static string RushDescription()
        {
            string plain = VanillaText.Get("m.desc.gamemode_time_limit_v2", CoreUITexts.SlotRushDescription.Value);
            var scene = SRSingleton<SceneContext>.Instance;
            var achievements = scene != null ? scene.AchievementsDirector : null;
            if (achievements == null) return plain;
            int? best;
            try { best = achievements.GetStat(AchievementsDirector.IntStat.TIME_LIMIT_V2_CURRENCY); }
            catch (Exception e) { Main.Log.Debug("SaveSlotOptions: no Rush high score: " + e.Message); return plain; }
            return best != null ? VanillaText.Format("m.desc.gamemode_time_limit_v2_high_score", plain + "\nHigh Score: {0}", best) : plain;
        }
    }

    /// <summary>[CHANGED] 2026-12-02: the three columns of save slot options.</summary>
    public enum SaveSlotColumn
    {
        /// <summary>One pick (Story, Rush, …).</summary>
        GameMode,
        /// <summary>One pick (Casual, Adventure, …).</summary>
        Difficulty,
        /// <summary>Any number of picks; Vanilla = none of the others.</summary>
        Gameplay,
        /// <summary>[CHANGED] 2026-12-02: one pick, on the Rancher Information page (description = its perk).</summary>
        EmergencyContact,
    }

    /// <summary>[CHANGED] 2026-12-02: one save slot option. Texts are read when shown (they follow the language).</summary>
    public sealed class SaveSlotOption
    {
        /// <summary>Stored id (never changes).</summary>
        public readonly string Id;
        /// <summary>Its column.</summary>
        public readonly SaveSlotColumn Column;
        /// <summary>Not offered (yet).</summary>
        public readonly bool Hidden;
        private readonly Func<string> _name, _description;

        /// <summary>The lines it adds to the breakdown (setting, value). Never null.</summary>
        public readonly IReadOnlyList<SaveSlotLine> Breakdown;

        /// <summary>[CHANGED] 2026-12-02: its icon (a UISpriteLibrary name), or null for none.</summary>
        public readonly string Icon;

        /// <summary>Its display name in the current language.</summary>
        public string Name => _name();
        /// <summary>Its description in the current language.</summary>
        public string Description => _description();

        /// <summary>
        /// An option; <paramref name="icon"/>: a UISpriteLibrary name (null: none); <paramref name="breakdown"/>: its
        /// setting lines (may be empty).
        /// </summary>
        public SaveSlotOption(string id, SaveSlotColumn column, string icon, Func<string> name, Func<string> description,
                              params SaveSlotLine[] breakdown)
            : this(id, column, icon, name, description, false, breakdown) { }

        /// <summary>An option that may be <paramref name="hidden"/>.</summary>
        public SaveSlotOption(string id, SaveSlotColumn column, string icon, Func<string> name, Func<string> description,
                              bool hidden, params SaveSlotLine[] breakdown)
        {
            Id = id;
            Column = column;
            Icon = icon;
            Hidden = hidden;
            _name = name ?? (() => id);
            _description = description ?? (() => "");
            Breakdown = breakdown ?? new SaveSlotLine[0];
        }
    }

    /// <summary>[CHANGED] 2026-12-02: one piece of starting equipment: its name (current language) and icon (or null).</summary>
    public struct SaveSlotItem
    {
        /// <summary>Its name.</summary>
        public readonly string Name;
        /// <summary>Its icon (a UISpriteLibrary name), or null.</summary>
        public readonly string Icon;

        /// <summary>An item.</summary>
        public SaveSlotItem(string name, string icon) { Name = name; Icon = icon; }
    }

    /// <summary>[CHANGED] 2026-12-02: one breakdown line: a setting and its value, read when shown.</summary>
    public struct SaveSlotLine
    {
        private readonly Func<string> _label, _value;

        /// <summary>A line from two text providers.</summary>
        public SaveSlotLine(Func<string> label, Func<string> value) { _label = label; _value = value; }

        /// <summary>The setting's name.</summary>
        public string Label => _label != null ? _label() : "";
        /// <summary>Its value.</summary>
        public string Value => _value != null ? _value() : "";
    }
}
