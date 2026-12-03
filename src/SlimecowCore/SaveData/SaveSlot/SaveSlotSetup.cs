using System.Collections.Generic;
using Slimecow.Core.Lang;

namespace Slimecow.Core.SaveData
{
    // [CHANGED] 2026-12-02: new (Mistress). What a save slot is set up with: the picks from SaveSlotOptions (game mode,
    // difficulty, gameplay); slot name, icon and emergency contact join with the Boarding page. Plain data with the
    // picking rules, shared by every New Game page (and later Edit Save and the per-profile "last options" file).
    // Rules: one game mode and one difficulty; gameplay any number, Vanilla = none of the others; Rush locks the
    // difficulty to Adventure (until game mode and difficulty are decoupled).
    // [SOURCE] Old SaveSetupWindow (vanilla mode values, Rush saves of both kinds count as Rush).
    // [PERFORMANCE] Tiny; picks are a few compares.

    /// <summary>A save slot's setup. Defaults: Story, Adventure, Vanilla.</summary>
    public sealed class SaveSlotSetup
    {
        /// <summary>The game mode id.</summary>
        public string GameMode { get; private set; } = SaveSlotOptions.Story;
        /// <summary>The difficulty id.</summary>
        public string Difficulty { get; private set; } = SaveSlotOptions.Adventure;

        private readonly List<string> _gameplay = new List<string> { SaveSlotOptions.Vanilla };
        /// <summary>The gameplay ids (never empty: Vanilla when nothing else).</summary>
        public IReadOnlyList<string> Gameplay => _gameplay;

        /// <summary>Whether <paramref name="option"/> is picked.</summary>
        public bool IsPicked(SaveSlotOption option)
        {
            if (option == null) return false;
            switch (option.Column)
            {
                case SaveSlotColumn.GameMode: return option.Id == GameMode;
                case SaveSlotColumn.Difficulty: return option.Id == Difficulty;
                default: return _gameplay.Contains(option.Id);
            }
        }

        /// <summary>Why <paramref name="option"/> can't be picked now (for its tooltip), or null when it can.</summary>
        public string BlockedReason(SaveSlotOption option)
        {
            if (option == null) return null;
            if (option.Column == SaveSlotColumn.Difficulty && GameMode == SaveSlotOptions.Rush && option.Id != SaveSlotOptions.Adventure)
                return CoreUITexts.SlotRushLocked.Value;
            return null;
        }

        /// <summary>
        /// Picks <paramref name="option"/> by its column's rules (a gameplay option toggles). Blocked options are
        /// ignored. Returns true when something changed.
        /// </summary>
        public bool Pick(SaveSlotOption option)
        {
            if (option == null || BlockedReason(option) != null) return false;
            switch (option.Column)
            {
                case SaveSlotColumn.GameMode:
                    if (GameMode == option.Id) return false;
                    GameMode = option.Id;
                    if (GameMode == SaveSlotOptions.Rush) Difficulty = SaveSlotOptions.Adventure; // Rush is Adventure
                    return true;
                case SaveSlotColumn.Difficulty:
                    if (Difficulty == option.Id) return false;
                    Difficulty = option.Id;
                    return true;
                default:
                    return ToggleGameplay(option.Id);
            }
        }

        private bool ToggleGameplay(string id)
        {
            if (id == SaveSlotOptions.Vanilla)
            {
                if (_gameplay.Count == 1 && _gameplay[0] == id) return false; // already none
                _gameplay.Clear();
                _gameplay.Add(id);
                return true;
            }
            if (!_gameplay.Remove(id))
            {
                _gameplay.Remove(SaveSlotOptions.Vanilla);
                _gameplay.Add(id);
            }
            else if (_gameplay.Count == 0) _gameplay.Add(SaveSlotOptions.Vanilla);
            return true;
        }

        /// <summary>
        /// The game's own mode for these picks: Rush → TIME_LIMIT_V2, Story + Casual → CASUAL, otherwise CLASSIC.
        /// </summary>
        public PlayerState.GameMode ToGameMode()
        {
            if (GameMode == SaveSlotOptions.Rush) return PlayerState.GameMode.TIME_LIMIT_V2;
            return Difficulty == SaveSlotOptions.Casual ? PlayerState.GameMode.CASUAL : PlayerState.GameMode.CLASSIC;
        }
    }
}
