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
    // Our slime look for now; the Ship theme comes later. Slice 1: the shell (pages empty, Start greyed).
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
            new UINewGameSaveOptions(), new UINewGameRancherInfo(), new UINewGameSupplies(), new UINewGameSummary(),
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

        /// <summary>Opens the window on top (or brings it to the front). <paramref name="scaleFrom"/>: a game canvas.</summary>
        public static void Open(Canvas scaleFrom)
        {
            var menu = new UINewGameMenu();
            menu.PrepareSetup();
            UILayerStack.OpenLayer(LayerId, menu.Build, scaleFrom);
        }

        // [CHANGED] 2026-12-02: once per open (not per rebuild): the saves' names (read once), the first free "Ranch N",
        // the game's first icon. Remembered options per profile come with slice 4.
        private void PrepareSetup()
        {
            _setup.ReadTakenNames();
            _setup.SlotName = _setup.FreeDefaultName();
            var icons = UIIconPicker.GameIcons();
            if (icons.Count > 0) _setup.Icon = icons[0].Id;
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
                try { _pages[i].Teardown(); }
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
            try { page.Build(area, _windowColor, _setup); }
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
            var pink = ColorPresetLibrary.Get(ColorPresetLibrary.PinkSlime);
            _next = UICapsuleButton.Add(footer, CoreUITexts.NewGameNext.Value, pink, new Vector2(NextWidth, 0f), OnNext);
            _nextLabel = _next.GetComponentInChildren<TextMeshProUGUI>(); // the label (added before the keycap)
            _nextKey = UICapsuleButton.AddKey(_next, pink, MenuKeyLibrary.Proceed, listen: true);
            var rect = (RectTransform)_next.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
        }

        private void OnNext()
        {
            if (_page < _pages.Length - 1) ShowPage(_page + 1, play: true);
            // The Summary's start comes with slice 4 (the button is greyed there until then).
        }

        // Next on every page but the Summary, which starts the game.
        private void UpdateNext()
        {
            if (_next == null) return;
            bool last = _page == _pages.Length - 1;
            _nextLabel.text = last ? CoreUITexts.NewGameStart.Value : CoreUITexts.NewGameNext.Value;
            if (_nextKey != null) UICapsuleButton.CentreKeyAndLabel((RectTransform)_next.transform, _nextKey, _nextLabel);
            // [CHANGED] 2026-12-02 (Mistress): greyed while the page has a problem (e.g. the slot name); the tooltip says why
            string problem = last ? null : _pages[_page].Problem(_setup);
            UICapsuleButton.SetInteractable(_next, !last && problem == null); // [TEMPORARY] Summary greyed until slice 4
            UITooltip.SetText(_next.gameObject, problem ?? "");
        }

        private static RectTransform NewRect(Transform parent, string name)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            return rect;
        }
    }

    // [CHANGED] 2026-12-02: one page of the New Game window (Mistress: build the page slots now, fill them later).
    // Small enough to live beside the window.

    /// <summary>A New Game page: its tab title and its content.</summary>
    internal abstract class UINewGamePage
    {
        /// <summary>The page's tab text (read on every build, so it follows the language).</summary>
        public abstract string Title { get; }

        /// <summary>
        /// Builds the page into <paramref name="area"/> (fills the panel, padded) on its first visit per open.
        /// <paramref name="windowColor"/>: for UIColorShades. <paramref name="setup"/>: the picks every page shares
        /// (read and change it). Exceptions are logged by the window.
        /// </summary>
        public abstract void Build(RectTransform area, Color windowColor, SaveSlotSetup setup);

        /// <summary>
        /// [CHANGED] 2026-12-02: why the player can't go on from this page yet (Next greyed, the tooltip shows it), or
        /// null. Asked whenever the setup changes.
        /// </summary>
        public virtual string Problem(SaveSlotSetup setup) => null;

        /// <summary>
        /// [CHANGED] 2026-12-02: the window closes or rebuilds: undo what Build subscribed to (the setup outlives the
        /// page's objects). Only called for built pages.
        /// </summary>
        public virtual void Teardown() { }
    }
}
