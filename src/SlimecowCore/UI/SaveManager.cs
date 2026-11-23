using System;
using System.Collections.Generic;
using SlimecowCore.Settings;
using SlimecowCore.UI.Kit;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SlimecowCore.UI
{
    // [CHANGED] The Save Manager (Mistress; replaces the game's Load Game window, opened from the main menu's Load
    // button). Like the Settings window: buttons along the top (Play, Edit, gap, hold-to-Delete), save cards
    // in the panel below, most recently played first. Edit opens Edit Save (name, icon, game mode, modifiers: SaveSetupWindow); Copy comes later.
    // [SOURCE] LoadGameUI decompile (AvailableGamesByDisplayName()[..][0], BeginLoad with an error callback that shows
    //          the window again, DeleteGame, play disabled for invalid / game-over saves, "m.no_saved_games").
    // [PERFORMANCE] Built on open (one card per save); the game reads the summaries. No per-frame work besides
    //          BaseUI's key check.

    /// <summary>The Save Manager window. Open with <see cref="Create"/>.</summary>
    internal sealed class SaveManager : BaseUI
    {
        private const string WindowName = "Slimecow Save Manager";
        private const string TitleText = "Save Manager";
        private static readonly Vector2 WindowSize = new Vector2(1200f, 850f); // same as Settings (Mistress)
        private const float SidePadding = 28f;
        private const float TopOffset = 90f;
        private const float BottomOffset = 30f;
        private const float ButtonWidth = 220f;
        private const float ButtonGap = 10f;
        private const float Gap = 16f;
        private const string PlayText = "Play", EditText = "Edit", DeleteText = "Delete";
        private const string NoSavesKey = "m.no_saved_games", NoSavesFallback = "No Saved Games Available";

        private readonly List<SaveCard> _cards = new List<SaveCard>();
        private AutoSaveDirector _saves;
        private Transform _list;
        private TextMeshProUGUI _empty;
        private Button _play;
        private Button _edit;
        private KitHoldButton _delete;
        private SaveCard _selected;
        private MenuKey _back;

        /// <summary>Builds and shows the window. The caller hooks it into the current menu (see MenuButtons).</summary>
        public static SaveManager Create()
        {
            var root = new GameObject(WindowName);
            root.SetActive(false); // components first, then Awake
            SettingsWindow.SetupCanvas(root);
            var window = root.AddComponent<SaveManager>();
            window._saves = SRSingleton<GameContext>.Instance.AutoSaveDirector;
            window._back = new MenuKey(MenuKeys.Back);

            var frame = Kit.Kit.Window(root.transform, TitleText, WindowSize);
            KeyCap.CloseKey(frame, window.Close);
            var body = Kit.Kit.NewRect(frame, "Body");
            Kit.Kit.Fill(body, SidePadding, BottomOffset, SidePadding, TopOffset);
            window.BuildButtons(body);
            window.BuildList(body);
            root.SetActive(true);
            window.Refresh();
            return window;
        }

        // ---- Layout -----------------------------------------------------------------------------------------------

        // [CHANGED] Along the top (Mistress), so the cards get the whole width: Play, Edit, …, Delete at the right end.
        private void BuildButtons(Transform body)
        {
            var row = Kit.Kit.NewRect(body, "Buttons");
            row.anchorMin = new Vector2(0f, 1f);
            row.anchorMax = Vector2.one;
            row.pivot = new Vector2(0.5f, 1f);
            row.offsetMin = new Vector2(0f, -UiStyle.RowHeight);
            row.offsetMax = Vector2.zero;
            Kit.Kit.Row(row, ButtonGap);

            _play = TopButton(row, PlayText, PlaySelected);
            _edit = TopButton(row, EditText, EditSelected); // [CHANGED] Edit Save window
            Kit.Kit.Layout(Kit.Kit.NewRect(row, "Gap"), flexibleWidth: 1f); // pushes Delete to the right
            _delete = KitHoldButton.Create(row, DeleteText, UiStyle.Pink, UiStyle.TextLight, null, DeleteSelected,
                                           ButtonWidth);
        }

        private static Button TopButton(Transform row, string text, Action onClick)
        {
            var button = Kit.Kit.CapsuleButton(row, text, UiStyle.TabIdle, UiStyle.TextDark, onClick);
            Kit.Kit.Layout(button, ButtonWidth, UiStyle.RowHeight);
            return button;
        }

        private void BuildList(Transform body)
        {
            var panel = Kit.Kit.Panel(body);
            Kit.Kit.Fill(panel.rectTransform, 0f, 0f, 0f, UiStyle.RowHeight + Gap);
            var scroll = KitScroll.Create(panel.transform, background: false, autoHideBar: true, padding: new RectOffset(12, 12, 12, 12)); // [CHANGED] bar only when needed
            Kit.Kit.Fill(scroll.Root, 0f, 0f, 0f, 0f);
            _list = scroll.Content;

            _empty = Kit.Kit.Label(panel.transform, GameText.Get(NoSavesKey, NoSavesFallback), UiStyle.HeaderSize,
                                   UiStyle.TextDark, TextAlignmentOptions.Center);
            Kit.Kit.Fill(_empty.rectTransform, 0f, 0f, 0f, 0f);
        }

        // ---- Saves ------------------------------------------------------------------------------------------------

        // (Re)builds the cards, most recently played first, and selects the first.
        // [CHANGED] Cards pop in one per frame with the bounce (Mistress; KitCascade); the first is selected once built.
        private void Refresh()
        {
            if (_cascade == null) _cascade = new KitCascade(this);
            _cascade.Clear();
            foreach (var card in _cards) if (card != null) Destroy(card.gameObject);
            _cards.Clear();
            Select(null);

            var summaries = LatestSummaries();
            _empty.gameObject.SetActive(summaries.Count == 0);
            for (int i = 0; i < summaries.Count; i++)
            {
                var summary = summaries[i];
                bool first = i == 0;
                _cascade.Add(() =>
                {
                    var card = SaveCard.Create(_list, summary, Select);
                    KitBounce.AddTo(card.gameObject).Lift = true; // [CHANGED] bounces out over the list's edge
                    _cards.Add(card);
                    if (first) Select(card);
                    return card.gameObject;
                });
            }
        }

        private KitCascade _cascade;

        // One summary per game (its newest save), newest first. [SOURCE] LoadGameUI: [0] of each display name's list.
        private List<GameData.Summary> LatestSummaries()
        {
            var list = new List<GameData.Summary>();
            try
            {
                foreach (var entry in _saves.AvailableGamesByDisplayName())
                    if (entry.Value.Count > 0) list.Add(entry.Value[0]);
            }
            catch (Exception e) { Main.Log.Error("SaveManager: reading the saves failed: " + e); }
            list.Sort((a, b) => b.saveTimestamp.CompareTo(a.saveTimestamp)); // always most recent first (Mistress)
            return list;
        }

        private void Select(SaveCard card)
        {
            if (_selected != null) _selected.SetSelected(false);
            _selected = card;
            if (card != null) card.SetSelected(true);

            var s = card != null ? card.Summary : null;
            _play.interactable = s != null && !s.isInvalid && !s.gameOver && !_saves.IsLoadingGame();
            _delete.Interactable = s != null;
            _edit.interactable = s != null && !s.isInvalid; // [CHANGED] an unreadable save can't be edited
        }

        // Same as LoadGameUI.LoadGame: hide while loading; the error callback shows the window again.
        private void PlaySelected()
        {
            if (_selected == null || !_play.interactable) return;
            var s = _selected.Summary;
            gameObject.SetActive(false);
            try { _saves.BeginLoad(s.name, s.saveName, () => { if (this != null) gameObject.SetActive(true); }); }
            catch (Exception e)
            {
                Main.Log.Error($"SaveManager: loading '{s.displayName}' failed: {e}");
                gameObject.SetActive(true);
            }
        }

        // [CHANGED] Edit Save over this window (hidden meanwhile); the cards refresh after a successful edit.
        private void EditSelected()
        {
            if (_selected == null) return;
            var editor = SaveSetupWindow.CreateEdit(_selected.Summary, () => { if (this != null) Refresh(); });
            if (editor == null) return;
            gameObject.SetActive(false);
            editor.onDestroy += () => { if (this != null) gameObject.SetActive(true); };
        }

        private void DeleteSelected()
        {
            if (_selected == null) return;
            var s = _selected.Summary;
            try
            {
                _saves.DeleteGame(s.name);
                Saves.SaveInfo.Delete(s.name); // [CHANGED] its Slimecow info too
                Main.Log.Info($"Save '{s.displayName}' deleted.");
            }
            catch (Exception e) { Main.Log.Error($"SaveManager: deleting '{s.displayName}' failed: {e}"); }
            Refresh();
        }

        // ---- Window -----------------------------------------------------------------------------------------------

        /// <summary>Esc (the game's cancel) or Menu Back closes. [PERFORMANCE] Two key reads per frame while open.</summary>
        public override void Update()
        {
            bool back = _back != null && _back.WasPressed(); // read every frame: MenuKey tracks the previous frame
            bool cancel = SRInput.PauseActions.cancel.WasPressed;
            if ((back || cancel) && !MenuKeys.TypingInTextField()) Close();
        }

        /// <summary>Always closeable (BaseUI's default check needs SceneContext, which the main menu doesn't have).</summary>
        public override bool Closeable() => true;
    }
}
