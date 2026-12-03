using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json.Linq;
using Slimecow.Core.Foundation;
using Slimecow.Core.Lang;

namespace Slimecow.Core.SaveData
{
    // [CHANGED] 2026-12-02: new (Mistress). What a save slot is set up with: the picks from SaveSlotOptions (game mode,
    // difficulty, gameplay, emergency contact), the slot name and icon. Raises Changed on every change.
    // Names follow the game's rules (NewGameUI.PlayNewGame): 1–24 characters, not the name of another save; the taken
    // names are read once (ReadTakenNames), not per check (the game's DisplayNameAvailable reads every save's summary). Plain data with the
    // picking rules, shared by every New Game page (and later Edit Save and the per-profile "last options" file).
    // Rules: one game mode and one difficulty; gameplay any number, Vanilla = none of the others; Rush locks the
    // difficulty to Adventure (until game mode and difficulty are decoupled).
    // [SOURCE] Old SaveSetupWindow (vanilla mode values, Rush saves of both kinds count as Rush).
    // [PERFORMANCE] Tiny; picks are a few compares.

    /// <summary>A save slot's setup. Defaults: Story, Adventure, Vanilla, 7Zee, no name, no icon.</summary>
    public sealed class SaveSlotSetup
    {
        /// <summary>
        /// [CHANGED] 2026-12-02: the newbucks a new game starts with. [TEMPORARY] fixed at the game's 250 until the
        /// player can change it (Mistress).
        /// </summary>
        public int StartingFunds => 250;

        /// <summary>
        /// [CHANGED] 2026-12-02: the max health a new game starts with. [TEMPORARY] fixed at 100 (Mistress); later the
        /// override a new game sets the player's max health to.
        /// </summary>
        public int StartingHealth => 100;

        /// <summary>The game's longest save name (NewGameUI.GAME_NAME_MAX_LENGTH).</summary>
        public const int NameMaxLength = 24;
        private const int DefaultNameTries = 999;

        private readonly HashSet<string> _takenNames = new HashSet<string>(StringComparer.Ordinal); // as the game compares

        /// <summary>Raised after any change (picks, name, icon). Handlers' exceptions are logged.</summary>
        public event Action Changed;

        /// <summary>The emergency contact id.</summary>
        public string EmergencyContact { get; private set; } = SaveSlotOptions.SevenZee;

        private string _slotName = "";
        /// <summary>The save slot's name (as typed; checked by <see cref="NameProblem"/>). Never null.</summary>
        public string SlotName
        {
            get => _slotName;
            set
            {
                value = value ?? "";
                if (value == _slotName) return;
                _slotName = value;
                RaiseChanged();
            }
        }

        private string _icon;
        /// <summary>The save slot icon's id (e.g. "game:PINK_SLIME", UIIconPicker), or null for the game's first.</summary>
        public string Icon
        {
            get => _icon;
            set
            {
                if (value == _icon) return;
                _icon = value;
                RaiseChanged();
            }
        }

        /// <summary>
        /// Reads the names of the saves in the current profile's folder (once, when the window opens). Fails soft: no
        /// names known (the game still refuses a taken name when starting).
        /// </summary>
        public void ReadTakenNames()
        {
            _takenNames.Clear();
            var saves = SRSingleton<GameContext>.Instance != null ? SRSingleton<GameContext>.Instance.AutoSaveDirector : null;
            if (saves == null) return;
            try { foreach (var name in saves.AvailableGamesByDisplayName().Keys) _takenNames.Add(name); }
            catch (Exception e) { Main.Log.Warn("SaveSlotSetup: reading the save names failed: " + e.Message); }
        }

        /// <summary>The first free "Ranch N" (N from 1), or "" if all are taken.</summary>
        public string FreeDefaultName()
        {
            for (int i = 1; i <= DefaultNameTries; i++)
            {
                string name = CoreUITexts.SlotDefaultName.Format(i);
                if (!_takenNames.Contains(name)) return name;
            }
            return "";
        }

        /// <summary>Why the slot name can't be used (the game's own texts), or null when it can.</summary>
        public string NameProblem()
        {
            if (_slotName.Length < 1 || _slotName.Length > NameMaxLength)
                return VanillaText.Format("e.max_length", CoreUITexts.SlotNameLength.Value, NameMaxLength);
            if (_takenNames.Contains(_slotName)) return VanillaText.Get("e.game_name_exists", CoreUITexts.SlotNameTaken.Value);
            return null;
        }

        // ---- Remembered per profile ([CHANGED] 2026-12-02, Mistress) --------------------------------------------------
        // The last options started with, in "new_game.json" in the profile's data folder (CareerSaveFolder.DataFolderOf,
        // Beatrix's too): picks, sticker, emergency contact; never the name (always the next free "Ranch N"). Unknown or
        // missing ids keep their defaults (files stay readable as options come and go).

        private const string MemoryFile = "new_game.json";
        private const int MemoryVersion = 1;
        private const string KeyVersion = "version", KeyGameMode = "gameMode", KeyDifficulty = "difficulty",
                             KeyGameplay = "gameplay", KeyContact = "emergencyContact", KeyIcon = "icon";

        /// <summary>Applies <paramref name="profile"/>'s remembered options, if it has any. Fails soft (logged).</summary>
        public void Recall(CareerProfile profile)
        {
            if (profile == null) return;
            if (JsonFile.TryRead(MemoryPath(profile), Main.Log, out var json) != JsonReadResult.Ok) return;
            PickId(SaveSlotColumn.GameMode, (string)json[KeyGameMode]);
            PickId(SaveSlotColumn.Difficulty, (string)json[KeyDifficulty]);
            PickId(SaveSlotColumn.EmergencyContact, (string)json[KeyContact]);
            if (json[KeyGameplay] is JArray gameplay)
            {
                var ids = new List<string>();
                foreach (var id in gameplay)
                    if (SaveSlotOptions.Find(SaveSlotColumn.Gameplay, (string)id) != null) ids.Add((string)id);
                if (ids.Count > 0) { _gameplay.Clear(); _gameplay.AddRange(ids); }
            }
            string icon = (string)json[KeyIcon];
            if (!string.IsNullOrEmpty(icon)) Icon = icon;
            RaiseChanged();
        }

        /// <summary>Stores these options as <paramref name="profile"/>'s last ones (when a game starts). Fails soft (logged).</summary>
        public void Remember(CareerProfile profile)
        {
            if (profile == null) return;
            var json = new JObject
            {
                [KeyVersion] = MemoryVersion,
                [KeyGameMode] = GameMode,
                [KeyDifficulty] = Difficulty,
                [KeyGameplay] = new JArray(_gameplay),
                [KeyContact] = EmergencyContact,
                [KeyIcon] = Icon,
            };
            JsonFile.WriteAtomic(MemoryPath(profile), json, Main.Log);
        }

        private void PickId(SaveSlotColumn column, string id)
        {
            var option = SaveSlotOptions.Find(column, id);
            if (option != null) PickQuietly(option);
        }

        private static string MemoryPath(CareerProfile profile) => Path.Combine(CareerSaveFolder.DataFolderOf(profile), MemoryFile);

        private void RaiseChanged()
        {
            var handlers = Changed;
            if (handlers == null) return;
            try { handlers(); }
            catch (Exception e) { Main.Log.Error("SaveSlotSetup: a Changed handler failed: " + e); }
        }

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
                case SaveSlotColumn.EmergencyContact: return option.Id == EmergencyContact;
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
        /// ignored. Returns true when something changed (Changed is raised then).
        /// </summary>
        public bool Pick(SaveSlotOption option)
        {
            if (!PickQuietly(option)) return false;
            RaiseChanged();
            return true;
        }

        private bool PickQuietly(SaveSlotOption option)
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
                case SaveSlotColumn.EmergencyContact:
                    if (EmergencyContact == option.Id) return false;
                    EmergencyContact = option.Id;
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
