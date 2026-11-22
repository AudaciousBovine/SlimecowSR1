using System;
using System.Collections.Generic;
using SlimecowCore.Saves;
using SlimecowCore.Settings;
using SlimecowCore.UI.Kit;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SlimecowCore.UI
{
    // [CHANGED] One window for "New Game" and "Edit Save" (Mistress): save name, save icon, game mode (modifiers later).
    // New Game starts the game like the game's own window (AutoSaveDirector.LoadNewGame); Edit Save writes the changes
    // into the save (SaveEditor) and reports back to the Save Manager. In Edit, modes the save can't switch to are
    // greyed out with a tooltip saying why (Mistress). Names: 1–24 characters, not used by another save (vanilla rules).
    // [SOURCE] NewGameUI decompile (default "m.default_game_name", availIconIds + LookupDirector.GetIcon, mode
    //          descriptions "m.desc.gamemode_*" incl. Rush's high score, name checks and their error keys,
    //          LoadNewGame with an error callback that shows the window again).
    // [PERFORMANCE] Built on open (one cell per icon). No per-frame work besides the close-key check.

    /// <summary>The New Game / Edit Save window. Open with <see cref="CreateNew"/> or <see cref="CreateEdit"/>.</summary>
    internal sealed class SaveSetupWindow : BaseUI
    {
        private const string WindowName = "Slimecow Save Setup";
        private const string NewTitle = "New Game", EditTitle = "Edit Save"; // (Mistress)
        private static readonly Vector2 WindowSize = new Vector2(WindowWidth, 850f); // same as Settings for now (Mistress)
        private const float SidePadding = 28f, TopOffset = 90f, BottomOffset = 30f;
        private const float Spacing = 12f;
        private const float HeadingHeight = 34f;
        // [CHANGED] Two equal columns (Mistress): left = save name, save icon; right = mode description, mode.
        private const float ColumnWidth = (WindowWidth - 2f * SidePadding - Spacing) / 2f;
        private const float WindowWidth = 1200f;
        private const float DescriptionHeight = 130f;
        private const int IconColumns = 4; // (Mistress) four full columns, equal space on both sides
        private const float IconCellGap = 10f;
        private const float IconInset = 8f;
        private const float GridPadding = 12f;
        private const float ModeIconSize = 40f;
        private const float ModeTabHeight = 54f;
        private const float ButtonWidth = 260f;
        private const string NewConfirmText = "To The Ranch!"; // (Mistress)
        private const string EditConfirmText = "Save";
        private const int MaxNameLength = 24; // NewGameUI.GAME_NAME_MAX_LENGTH
        private static readonly Color SelectedCell = new Color32(0xF6, 0xFF, 0xA1, 0xFF); // vanilla selected

        // [CHANGED] The modes offered, in categories side by side (Mistress). Slimecow's own modes join later
        // (e.g. Survival under its own category).
        private const string AdventureCategory = "Adventure", SpecialCategory = "Special";
        private static readonly PlayerState.GameMode[] AdventureModes = { PlayerState.GameMode.CLASSIC, PlayerState.GameMode.CASUAL };
        private static readonly PlayerState.GameMode[] SpecialModes = { PlayerState.GameMode.TIME_LIMIT_V2 };
        private const float SubheadingHeight = 28f;
        private const float ModeTabGap = 8f;

        private GameData.Summary _editing; // null = New Game
        private Action _onSaved;
        private InputField _name;
        private TextMeshProUGUI _error;
        private TextMeshProUGUI _description;
        private readonly List<Image> _iconCells = new List<Image>();
        private Identifiable.Id[] _icons;
        private int _icon;
        private PlayerState.GameMode _mode;
        private MenuKey _back;

        private bool IsEdit => _editing != null;

        /// <summary>Opens New Game.</summary>
        public static SaveSetupWindow CreateNew() => Create(null, null);

        /// <summary>Opens Edit Save for <paramref name="save"/>; <paramref name="onSaved"/> runs after a successful edit.</summary>
        public static SaveSetupWindow CreateEdit(GameData.Summary save, Action onSaved) => Create(save, onSaved);

        private static SaveSetupWindow Create(GameData.Summary editing, Action onSaved)
        {
            var root = new GameObject(WindowName);
            root.SetActive(false);
            SettingsWindow.SetupCanvas(root);
            var w = root.AddComponent<SaveSetupWindow>();
            w._editing = editing;
            w._onSaved = onSaved;
            w._back = new MenuKey(MenuKeys.Back);
            w._icons = IconList(editing);
            w._mode = editing != null ? editing.gameMode : PlayerState.GameMode.CLASSIC;

            var frame = Kit.Kit.Window(root.transform, editing != null ? EditTitle : NewTitle, WindowSize);
            KeyCap.CloseKey(frame, w.Close);
            var body = Kit.Kit.NewRect(frame, "Body");
            Kit.Kit.Fill(body, SidePadding, BottomOffset, SidePadding, TopOffset);
            Kit.Kit.Column(body, Spacing);

            Columns(body, out var left, out var right);
            w.BuildName(left);
            w.BuildIcons(left);
            w.BuildDescription(right);
            w.BuildModes(right);
            w.BuildButtons(body);

            root.SetActive(true);
            w.SelectIcon(editing != null ? Math.Max(0, Array.IndexOf(w._icons, editing.iconId)) : 0);
            w.ShowMode();
            return w;
        }

        // ---- Parts ------------------------------------------------------------------------------------------------

        // Two equal columns filling the space above the buttons; each stacks its own parts top-down.
        private static void Columns(Transform body, out Transform left, out Transform right)
        {
            var row = Kit.Kit.NewRect(body, "Columns");
            Kit.Kit.Layout(row).flexibleHeight = 1f;
            var h = Kit.Kit.Row(row, Spacing);
            h.childAlignment = TextAnchor.UpperLeft;
            h.childForceExpandHeight = true;
            left = Column(row, "Left");
            right = Column(row, "Right");
        }

        private static Transform Column(Transform row, string name)
        {
            var c = Kit.Kit.NewRect(row, name);
            var e = Kit.Kit.Layout(c, ColumnWidth, flexibleWidth: 0f);
            e.minWidth = ColumnWidth; // fixed: both halves exactly equal (Mistress)
            Kit.Kit.Column(c, Spacing);
            return c;
        }

        private void BuildName(Transform column)
        {
            Heading(column, null, "Save Name"); // (Mistress) own wording
            _name = KitInputs.TextField(column, "m.game_name");
            _name.characterLimit = MaxNameLength;
            _name.text = IsEdit ? _editing.displayName : DefaultName();
            _name.onValueChanged.AddListener(_ => ShowError(null));
            _error = Kit.Kit.Label(column, "", UiStyle.SmallSize, UiStyle.Pink);
            Kit.Kit.Layout(_error, preferredHeight: HeadingHeight, minHeight: HeadingHeight);
            _error.gameObject.SetActive(false); // takes room only while there's an error
        }

        // The selected mode's description (Mistress: top of the right column, with its own header).
        private void BuildDescription(Transform column)
        {
            Heading(column, null, "Gamemode Description"); // (Mistress)
            var panel = Kit.Kit.Slot(column);
            Kit.Kit.Layout(panel, preferredHeight: DescriptionHeight, minHeight: DescriptionHeight);
            _description = Kit.Kit.Label(panel.transform, "", UiStyle.BodySize, UiStyle.TextDark, TextAlignmentOptions.TopLeft);
            _description.enableWordWrapping = true;
            Kit.Kit.Fill(_description.rectTransform, 16f, 12f, 16f, 12f);
        }

        private void BuildIcons(Transform column)
        {
            Heading(column, null, "Save Icon"); // (Mistress) own wording
            var panel = Kit.Kit.Panel(column);
            Kit.Kit.Layout(panel).flexibleHeight = 1f;
            var scroll = KitScroll.Create(panel.transform, background: false,
                padding: new RectOffset((int)GridPadding, (int)GridPadding, (int)GridPadding, (int)GridPadding));
            Kit.Kit.Fill(scroll.Root, 0f, 0f, 0f, 0f);

            // [CHANGED] Four columns sized to the viewport, centred, so the space either side is equal (Mistress).
            var grid = Kit.Kit.NewRect(scroll.Content, "Icons").gameObject.AddComponent<GridLayoutGroup>();
            float viewport = ColumnWidth - UiStyle.ScrollbarWidth - KitScroll.BarGap - 2f * GridPadding;
            float cellSize = Mathf.Floor((viewport - (IconColumns - 1) * IconCellGap) / IconColumns);
            grid.cellSize = new Vector2(cellSize, cellSize);
            grid.spacing = new Vector2(IconCellGap, IconCellGap);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = IconColumns;
            grid.childAlignment = TextAnchor.UpperCenter;

            var lookup = SRSingleton<GameContext>.Instance.LookupDirector;
            for (int i = 0; i < _icons.Length; i++)
            {
                var cell = Kit.Kit.Slot(grid.transform);
                cell.name = "Icon " + _icons[i];
                var button = cell.gameObject.AddComponent<Button>();
                button.targetGraphic = cell;
                UiStyle.ApplyVanillaTransition(button);
                int index = i;
                button.onClick.AddListener(() => SelectIcon(index));

                var icon = Kit.Kit.NewRect(cell.transform, "Icon").gameObject.AddComponent<Image>();
                icon.sprite = SafeIcon(lookup, _icons[i]);
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                Kit.Kit.Fill(icon.rectTransform, IconInset, IconInset, IconInset, IconInset);
                _iconCells.Add(cell);
            }
        }

        private void BuildModes(Transform column)
        {
            Heading(column, null, "Gamemode"); // (Mistress) own wording
            var row = Kit.Kit.NewRect(column, "Categories");
            var h = Kit.Kit.Row(row, Spacing);
            h.childAlignment = TextAnchor.UpperLeft;
            var group = row.gameObject.AddComponent<ToggleGroup>(); // one choice across all categories
            ModeCategory(row, group, AdventureCategory, AdventureModes);
            ModeCategory(row, group, SpecialCategory, SpecialModes);
        }

        // [CHANGED] One category: a subheader over its mode tabs; categories share the width equally.
        private void ModeCategory(Transform row, ToggleGroup group, string title, PlayerState.GameMode[] modes)
        {
            var column = Kit.Kit.NewRect(row, title);
            var e = Kit.Kit.Layout(column, 0f, flexibleWidth: 1f);
            e.minWidth = 0f;
            Kit.Kit.Column(column, ModeTabGap);
            var label = Kit.Kit.Label(column, title, UiStyle.SmallSize, UiStyle.TextDark);
            label.fontStyle = FontStyles.Bold;
            Kit.Kit.Layout(label, preferredHeight: SubheadingHeight, minHeight: SubheadingHeight);
            foreach (var mode in modes) ModeTab(column, group, mode);
        }

        private void ModeTab(Transform list, ToggleGroup group, PlayerState.GameMode mode)
        {
            var tab = Kit.Kit.Tab(list, ModeName(mode), group);
            Kit.Kit.Layout(tab, preferredHeight: ModeTabHeight, minHeight: ModeTabHeight);
            var icon = Kit.Kit.Picture(tab.transform, "Icon", SaveCard.ModeIcon(mode), Color.white);
            icon.raycastTarget = false;
            var ir = icon.rectTransform;
            ir.anchorMin = ir.anchorMax = ir.pivot = new Vector2(0f, 0.5f);
            ir.sizeDelta = new Vector2(ModeIconSize, ModeIconSize);
            ir.anchoredPosition = new Vector2(12f, 0f);

            bool current = SameMode(mode, _mode);
            tab.isOn = current;
            if (IsEdit && !SaveEditor.CanChangeMode(_editing.gameMode, mode) && !current)
            {
                tab.interactable = false;
                Kit.Kit.AddTooltip(tab.gameObject, $"{ModeName(_editing.gameMode)} saves can't become {ModeName(mode)}.");
            }
            tab.onValueChanged.AddListener(on => { if (on) PickMode(mode); });
        }

        private void BuildButtons(Transform body)
        {
            var row = Kit.Kit.NewRect(body, "Buttons");
            Kit.Kit.Layout(row, preferredHeight: UiStyle.RowHeight, minHeight: UiStyle.RowHeight);
            Kit.Kit.Row(row, Spacing);
            // [CHANGED] Back on the left, confirm on the right (Mistress).
            Kit.Kit.Layout(Kit.Kit.CapsuleButton(row, GameText.Get("b.back", "Back"), UiStyle.Pink, UiStyle.TextLight, Close), ButtonWidth, UiStyle.RowHeight);
            Kit.Kit.Layout(Kit.Kit.NewRect(row, "Gap"), flexibleWidth: 1f);
            Kit.Kit.Layout(Kit.Kit.CapsuleButton(row, IsEdit ? EditConfirmText : NewConfirmText, UiStyle.Pink, UiStyle.TextLight, Confirm), ButtonWidth, UiStyle.RowHeight);
        }

        private static void Heading(Transform body, string key, string fallback)
        {
            var label = Kit.Kit.Label(body, GameText.Get(key, fallback), UiStyle.BodySize, UiStyle.TextDark);
            label.fontStyle = FontStyles.Bold;
            Kit.Kit.Layout(label, preferredHeight: HeadingHeight, minHeight: HeadingHeight);
        }

        // ---- Choices ----------------------------------------------------------------------------------------------

        private void SelectIcon(int index)
        {
            if (index < 0 || index >= _iconCells.Count) return;
            _icon = index;
            for (int i = 0; i < _iconCells.Count; i++) _iconCells[i].color = i == index ? SelectedCell : UiStyle.SlotTint;
        }

        private void PickMode(PlayerState.GameMode mode)
        {
            // Old Rush saves (TIME_LIMIT) keep their own mode value when the Rush tab is picked.
            _mode = IsEdit && SameMode(mode, _editing.gameMode) ? _editing.gameMode : mode;
            ShowMode();
        }

        private void ShowMode() => _description.text = ModeDescription(_mode);

        // ---- Confirm ----------------------------------------------------------------------------------------------

        private void Confirm()
        {
            string name = _name.text ?? "";
            string problem = NameProblem(name);
            if (problem != null) { ShowError(problem); return; }
            if (_icons.Length == 0) { ShowError("No save icons available."); return; }
            var icon = _icons[_icon];

            if (IsEdit)
            {
                if (!SaveEditor.Apply(_editing, name, icon, _mode, out string error)) { ShowError(error); return; }
                var saved = _onSaved;
                Close();
                saved?.Invoke();
                return;
            }

            gameObject.SetActive(false); // as NewGameUI: hidden while the game loads, back on error
            try
            {
                SRSingleton<GameContext>.Instance.AutoSaveDirector.LoadNewGame(name, icon, _mode,
                    () => { if (this != null) gameObject.SetActive(true); });
            }
            catch (Exception e)
            {
                Main.Log.Error("SaveSetupWindow: starting the new game failed: " + e);
                gameObject.SetActive(true);
            }
        }

        // Vanilla's checks; editing may keep its own name.
        private string NameProblem(string name)
        {
            if (name.Length < 1 || name.Length > MaxNameLength)
                return GameText.Format("e.max_length", "Names can be at most {0} characters.", MaxNameLength);
            if (IsEdit && name == _editing.displayName) return null;
            if (!SRSingleton<GameContext>.Instance.AutoSaveDirector.DisplayNameAvailable(name))
                return GameText.Get("e.game_name_exists", "A game with that name already exists.");
            return null;
        }

        private void ShowError(string text)
        {
            if (_error == null) return;
            _error.text = text ?? "";
            _error.gameObject.SetActive(!string.IsNullOrEmpty(text));
        }

        // ---- Helpers ----------------------------------------------------------------------------------------------

        // The game's icon list; an edited save's own icon is kept even if the list doesn't have it.
        private static Identifiable.Id[] IconList(GameData.Summary editing)
        {
            var list = UiTemplates.NewGameIconIds;
            if (editing == null || Array.IndexOf(list, editing.iconId) >= 0) return list;
            var withOwn = new Identifiable.Id[list.Length + 1];
            withOwn[0] = editing.iconId;
            Array.Copy(list, 0, withOwn, 1, list.Length);
            return withOwn;
        }

        private static Sprite SafeIcon(LookupDirector lookup, Identifiable.Id id)
        {
            try { return lookup.GetIcon(id); }
            catch (Exception e) { Main.Log.Warn($"SaveSetupWindow: no icon for {id}: {e.Message}"); return null; }
        }

        // "Game1", "Game2", … — the first not used by a save (NewGameUI.Start).
        private static string DefaultName()
        {
            var saves = SRSingleton<GameContext>.Instance.AutoSaveDirector;
            for (int i = 1; i < 1000; i++)
            {
                string name = GameText.Format("m.default_game_name", "Game{0}", i);
                if (saves.DisplayNameAvailable(name)) return name;
            }
            return "";
        }

        private static bool SameMode(PlayerState.GameMode a, PlayerState.GameMode b) => a == b || (IsRush(a) && IsRush(b));

        private static bool IsRush(PlayerState.GameMode m) =>
            m == PlayerState.GameMode.TIME_LIMIT || m == PlayerState.GameMode.TIME_LIMIT_V2;

        private static string ModeName(PlayerState.GameMode mode) => SaveCard.ModeName(mode); // shared (Classic, Rush)

        // NewGameUI.SetGameMode: Rush shows the best score when there is one.
        private static string ModeDescription(PlayerState.GameMode mode)
        {
            string name = (IsRush(mode) ? PlayerState.GameMode.TIME_LIMIT_V2 : mode).ToString().ToLowerInvariant();
            if (IsRush(mode))
            {
                try
                {
                    int? best = SRSingleton<SceneContext>.Instance.AchievementsDirector.GetStat(AchievementsDirector.IntStat.TIME_LIMIT_V2_CURRENCY);
                    if (best != null) return GameText.Format("m.desc.gamemode_" + name + "_high_score", "{0}", best);
                }
                catch (Exception) { } // no scene context: the plain description
            }
            return GameText.Get("m.desc.gamemode_" + name, "");
        }

        // ---- Window -----------------------------------------------------------------------------------------------

        /// <summary>Esc or Menu Back closes (not while typing). [PERFORMANCE] Two key reads per frame.</summary>
        public override void Update()
        {
            bool back = _back != null && _back.WasPressed();
            bool cancel = SRInput.PauseActions.cancel.WasPressed;
            if ((back || cancel) && !MenuKeys.TypingInTextField()) Close();
        }

        public override bool Closeable() => true;
    }
}
