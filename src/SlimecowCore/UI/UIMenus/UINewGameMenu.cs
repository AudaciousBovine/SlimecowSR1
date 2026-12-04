using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Slimecow.Core.Foundation;
using Slimecow.Core.Lang;
using Slimecow.Core.SaveData;
using Slimecow.Core.SettingsData;

namespace Slimecow.Core.UI
{
    // [CHANGED] 2026-12-02: new (Mistress; docs/design.md → "New Game and Load Game" → Layout). The New Game window: one
    // window going through pages like a travel document: Contract → Boarding → Supplies → Summary (Mistress: Contract
    // first). Page tabs along the top jump to any page; the footer has Back (Q: the previous page, closes on the first)
    // and Next (E: the next page; "Travel To The Range" on the Summary, the only place to start). Esc always closes.
    // Our slime look for now; the Ship theme comes later. [CHANGED] 2026-12-02 (slice 4c): Travel To The Range saves the
    // options as the profile's last ones and starts the game the game's way (GameSession.StartNewGame); the window
    // closes first (layers outlive scenes) and opens again, on the same page, if the game refuses.
    // [SOURCE] Our UISettingsMenu (tabs as UITabButtons, pages built on first visit, the rows' pop-in per showing).
    // [PERFORMANCE] Built once per open, each page on its first visit (kept, hidden, while the window is open). Per
    //               frame: only Next's E key read (UICapsuleButton key trigger) while the window is open.

    /// <summary>The New Game window. Open with <see cref="Open"/>.</summary>
    internal sealed class UINewGameMenu
    {
        /// <summary>The window's layer id (one at a time).</summary>
        public const string LayerId = "NewGame";
        private static readonly Vector2 WindowSize = new Vector2(1200f, 720f); // like Settings
        // [CHANGED] 2026-12-02 (Mistress: all wider, "Rancher Information" fits): 240 (was 180, the Settings subtabs')
        private static readonly Vector2 TabSize = new Vector2(240f, UICapsuleButton.Height);
        private const float Gap = UIWindow.Padding;
        private const float NextWidth = 260f; // fits "Travel To The Range" with its keycap

        // Mistress's order. Modules add to the pages later.
        private readonly UINewGamePage[] _pages =
        {
            new UINewGameSaveOptions(), new UINewGameRancherInfo(), new UINewGameBagCheckIn(), new UINewGameSummary(),
        };
        private readonly List<UITabButton> _tabs = new List<UITabButton>();
        private GameObject[] _built;
        private int _page; // kept across a language rebuild (same object)
        private readonly SaveSlotSetup _setup = new SaveSlotSetup(); // [CHANGED] 2026-12-02: the picks, shared by the pages
        private UIMenuLayer _layer;
        private RectTransform _pageArea;
        private Color _windowColor;
        private Button _next;
        private TextMeshProUGUI _nextLabel;
        private RectTransform _nextKey;
        private UICapsuleButton.HoldConfirm _travelHold; // [CHANGED] 2026-12-03: Travel To The Range is held, not clicked
        private const float TravelHoldSeconds = 0.5f;    // Mistress

        // Explicit static constructor: the setting below needs Main.Log / the Core group (CLAUDE.md: beforefieldinit).
        static UINewGameMenu() { }

        /// <summary>
        /// [CHANGED] 2026-12-02 (Mistress): the window opens on the Trip Summary instead of the first page. Core → General
        /// and Game Settings → Gameplay, like Skip New Game Intro.
        /// </summary>
        internal static readonly BoolSetting StartOnSummary = CoreSettings.Group.Bool("startNewGameOnSummary", false,
            "Start New Game On Summary", "Opens the New Game window on the Trip Summary instead of the first page.",
            CoreSettings.GeneralTab)
            .ShowIn(SettingsRegistry.GameTab, GameplaySettings.Gameplay);

        /// <summary>Declares the setting (touching the class does it). Call from Main.PreLoad in tab order.</summary>
        internal static void DeclareSettings() { }

        /// <summary>Opens the window on top (or brings it to the front). <paramref name="scaleFrom"/>: a game canvas.</summary>
        public static void Open(Canvas scaleFrom)
        {
            var menu = new UINewGameMenu { _scaleFrom = scaleFrom };
            if (StartOnSummary.Value) menu._page = menu._pages.Length - 1;
            menu.PrepareSetup();
            UILayerStack.OpenLayer(LayerId, menu.Build, scaleFrom);
        }

        private Canvas _scaleFrom; // to open again after a refused start

        // [CHANGED] 2026-12-02: once per open (not per rebuild): the saves' names (read once), the first free "Ranch N",
        // the sticker = the profile's career icon (Mistress) when it's one of the game's (save slots only take those),
        // else the game's first; then the profile's remembered options (slice 4c).
        private void PrepareSetup()
        {
            var profile = CareerLibrary.Current;
            _setup.ReadTakenNames();
            _setup.SlotName = _setup.FreeDefaultName();
            if (profile != null && UIIconPicker.GameId(profile.Icon) != null) _setup.Icon = profile.Icon;
            else
            {
                var icons = UIIconPicker.GameIcons();
                if (icons.Count > 0) _setup.Icon = icons[0].Id;
            }
            _setup.Recall(profile);
        }

        private bool Build(UIMenuLayer layer)
        {
            _layer = layer;
            _tabs.Clear();
            _built = new GameObject[_pages.Length];
            layer.BackOverride = StepBack; // Q steps back a page first
            layer.Closed += OnClosed;
            _setup.Changed += UpdateNext; // [CHANGED] 2026-12-02: a page's problem greys Next

            var window = UIWindow.Add(layer.Content, CoreUITexts.NewGameTitle.Value, WindowSize, layer.Close, footer: true,
                                      onBack: StepBackOrClose);
            _windowColor = window.Color;
            BuildTabs(window.Content);
            BuildPageArea(window.Content);
            BuildNext(window.Footer);
            ShowPage(_page, play: false);

            UIBounce.AddIntroOnly(window.Root.gameObject);
            UIStagger.AddTo(window.Root.gameObject).Play();
            Main.Log.Debug($"UINewGameMenu: opened on page {_page}.");
            return true;
        }

        // Closing or rebuilding: every page and the window let go of the setup (it outlives a rebuild).
        private void OnClosed(UIMenuLayer layer)
        {
            _setup.Changed -= UpdateNext;
            for (int i = 0; i < _pages.Length; i++)
            {
                if (_built == null || _built[i] == null) continue;
                try { _pages[i].Close(); }
                catch (Exception e) { Main.Log.Error($"UINewGameMenu: page '{_pages[i].GetType().Name}' teardown failed: {e}"); }
            }
        }

        // ---- Tabs and page area -------------------------------------------------------------------------------------

        private void BuildTabs(RectTransform content)
        {
            var row = NewRect(content, "Tabs");
            row.anchorMin = new Vector2(0f, 1f);
            row.anchorMax = Vector2.one;
            row.pivot = new Vector2(0.5f, 1f);
            row.sizeDelta = new Vector2(0f, TabSize.y);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = Gap;
            layout.childAlignment = TextAnchor.MiddleCenter; // [CHANGED] 2026-12-02 (Mistress): centred
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;

            for (int i = 0; i < _pages.Length; i++)
            {
                int index = i;
                var tab = UITabButton.Add(row, _pages[i].Title, () => ShowPage(index, play: true));
                var size = tab.Root.GetComponent<LayoutElement>();
                size.minWidth = size.preferredWidth = TabSize.x;
                _tabs.Add(tab);
            }
        }

        // The panel below the tabs; each page fills it (padded).
        private void BuildPageArea(RectTransform content)
        {
            var panel = UISpriteImage.Add(content, "Panel", UISpriteLibrary.Panel, UIColorShades.Panel(_windowColor));
            UIStretch.Fill(panel.rectTransform, 0f, 0f, 0f, TabSize.y + Gap);
            _pageArea = NewRect(panel.rectTransform, "Pages");
            UIStretch.Fill(_pageArea, Gap, Gap, Gap, Gap);
        }

        // ---- Pages --------------------------------------------------------------------------------------------------

        // Shows page index (built on its first visit); play: its parts pop in (not on the window's own entrance).
        private void ShowPage(int index, bool play)
        {
            _page = Mathf.Clamp(index, 0, _pages.Length - 1);
            for (int i = 0; i < _tabs.Count; i++) _tabs[i].SetSelected(i == _page);
            for (int i = 0; i < _built.Length; i++) if (_built[i] != null) _built[i].SetActive(i == _page);
            if (_built[_page] == null) _built[_page] = BuildPage(_pages[_page]);
            if (play) UIStagger.AddTo(_built[_page]).Play();
            UpdateNext();
        }

        private GameObject BuildPage(UINewGamePage page)
        {
            var area = NewRect(_pageArea, "Page " + page.GetType().Name);
            UIStretch.Fill(area);
            try { page.Open(area, _windowColor, _setup); }
            catch (Exception e) { Main.Log.Error($"UINewGameMenu: page '{page.GetType().Name}' failed to build: {e}"); }
            return area.gameObject;
        }

        // Q / Back: the previous page; false on the first (the stack then closes the window).
        private bool StepBack()
        {
            if (_page <= 0) return false;
            ShowPage(_page - 1, play: true);
            return true;
        }

        private void StepBackOrClose()
        {
            if (!StepBack()) _layer.Close();
        }

        // ---- Footer: Next / Travel To The Range (right) -------------------------------------------------------------

        private void BuildNext(RectTransform footer)
        {
            var pink = UIColorRoles.Proceed; // [CHANGED] 2026-12-04 (Mistress's roles; was Pink)
            _next = UICapsuleButton.Add(footer, CoreUITexts.NewGameNext.Value, pink, new Vector2(NextWidth, 0f), OnNext);
            _nextLabel = _next.GetComponentInChildren<TextMeshProUGUI>(); // the label (added before the keycap)
            _nextKey = UICapsuleButton.AddKey(_next, pink, MenuKeyLibrary.Proceed, listen: true);
            // [CHANGED] 2026-12-03 (Mistress): on the Summary the button (and E) must be held 0.5 s to start, so clicking
            // Next fast can't start a game by accident. Active only there (UpdateNext).
            _travelHold = UICapsuleButton.HoldToConfirm(_next, MenuKeyLibrary.Proceed, TravelHoldSeconds, StartGame);
            var rect = (RectTransform)_next.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
        }

        private void OnNext()
        {
            if (_page < _pages.Length - 1) ShowPage(_page + 1, play: true);
            else if (_travelHold == null) StartGame(); // the hold starts it (a plain click does nothing); no hold: fail soft
        }

        // [CHANGED] 2026-12-02 (slice 4c): Travel To The Range. Remembers the options, closes the window (layers outlive
        // the scene change) and starts the game; a refused start opens the window again where it was.
        private void StartGame()
        {
            if (FirstProblem() != null) return;
            var icon = UIIconPicker.GameId(_setup.Icon) ?? Identifiable.Id.PINK_SLIME; // the game needs one of its own
            _setup.Remember(CareerLibrary.Current);
            _layer.Close();
            if (!GameSession.StartNewGame(_setup.SlotName, icon, _setup.ToGameMode(), Reopen)) Reopen();
        }

        private void Reopen() => UILayerStack.OpenLayer(LayerId, Build, _scaleFrom);

        // The first page's reason the game can't start yet, or null.
        private string FirstProblem()
        {
            foreach (var page in _pages)
            {
                string problem = page.Problem(_setup);
                if (problem != null) return problem;
            }
            return null;
        }

        // Next on every page but the Summary, which starts the game.
        private void UpdateNext()
        {
            if (_next == null) return;
            bool last = _page == _pages.Length - 1;
            _nextLabel.text = last ? CoreUITexts.NewGameStart.Value : CoreUITexts.NewGameNext.Value;
            if (_travelHold != null) _travelHold.Active = last;
            if (_nextKey != null) UICapsuleButton.CentreKeyAndLabel((RectTransform)_next.transform, _nextKey, _nextLabel);
            // [CHANGED] 2026-12-02 (Mistress): greyed while the page has a problem (e.g. the slot name), Travel while any
            // page has one; the tooltip says why
            string problem = last ? FirstProblem() : _pages[_page].Problem(_setup);
            UICapsuleButton.SetInteractable(_next, problem == null);
            UITooltip.SetText(_next.gameObject, problem ?? "");
        }

        private static RectTransform NewRect(Transform parent, string name)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            return rect;
        }
    }
}
