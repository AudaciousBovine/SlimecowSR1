using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SlimecowCore
{
    // The Settings window (Mistress, 2026-11-27; opened by the main menu's Options button): a 1200×720 layer with the
    // main tabs on the left (one per settings group: the game's own pages first, a small gap, then the mod tabs, "as
    // built" order) and, on the right, a panel with that tab's subtabs along the top (its categories, wrapping; hidden
    // when there's only one) and the subtab's rows below, under a header wherever the section changes. Settings save
    // when the window closes.
    // [CHANGED] 2026-11-27: new (slice 1: window, tabs, pages with label rows); replaces Legacy/UI/SettingsWindow.cs +
    // SettingsLayout.cs (old Kit). Which settings a tab shows (its own + ShowIn placements, grouped by section) is
    // ported from SettingsLayout as it was.
    // [SOURCE] Our old SettingsLayout (Mistress's two-level design); the Mods menu for the window, cards and entrance.
    // [PERFORMANCE] Built fresh per open; a page is built on its first visit in that open and kept until the window
    //               closes (switching back only replays its pop-in). Nothing per frame. Labels English for now.

    /// <summary>The Settings window. Open with <see cref="Open"/>.</summary>
    internal sealed class UISettingsMenu
    {
        /// <summary>The menu's layer id (one at a time).</summary>
        public const string LayerId = "Settings";
        private static readonly Vector2 WindowSize = new Vector2(1200f, 720f); // Mistress
        private const float TabListWidth = 280f;
        private const float ColumnGap = 8f;
        private const float TabGap = 24f;          // between the game's tabs and the mod tabs
        private static readonly Vector2 SubtabSize = new Vector2(180f, UICapsuleButton.Height); // [CHANGED] tab buttons
        private const float SubtabSpacing = 6f;
        private const int PanelPadding = 8;
        private const string ModIdPrefix = "slimecow_";

        // Text (English for now; Features/Localization later).
        private const string Title = "Options"; // matches the button that opens it
        private const string GeneralCategory = "General"; // subtab name for settings without a category
        private const string ResetText = "Reset {0}"; // [CHANGED] 2026-11-29 (Mistress): names the tab, e.g. "Reset Core Settings"
        private const string ResetTooltip = "Hold to reset every option on {0} to its default.";
        private const string SettingsSuffix = " Settings";
        private const float ResetWidth = 300f;

        private readonly List<SettingsGroup> _groups = new List<SettingsGroup>();
        private readonly List<UITabButton> _tabs = new List<UITabButton>();
        private readonly List<UITabButton> _subtabButtons = new List<UITabButton>();
        private readonly List<string> _categories = new List<string>();
        private readonly Dictionary<string, GameObject> _pages = new Dictionary<string, GameObject>();
        private UISettingRows _rows;
        private UIHoldButton _reset;
        private Color _windowColor;
        private RectTransform _subtabs;
        private UIScrollList _list;
        private int _tab = -1, _subtab = -1;

        private static Canvas _scaleFrom; // the canvas it last opened over (to reopen after a game window)

        /// <summary>Opens the Settings window on top (or brings it to the front). <paramref name="scaleFrom"/>: a game canvas.</summary>
        public static void Open(Canvas scaleFrom)
        {
            _scaleFrom = scaleFrom;
            UILayerStack.OpenLayer(LayerId, layer => new UISettingsMenu().Build(layer), scaleFrom);
        }

        private bool Build(UIMenuLayer layer)
        {
            SettingsRegistry.RaiseOpening(); // [CHANGED] 2026-11-29: pages refresh what they show (e.g. resolutions)
            PullGameValues(); // [CHANGED] 2026-11-29: the game's pages show its current options
            var window = UIWindow.Add(layer.Content, Title, WindowSize, layer.Close, footer: true);
            _windowColor = window.Color;
            _rows = new UISettingRows(_windowColor);
            layer.Closed += OnClosed;

            BuildTabs(window.Content);
            BuildPanel(window.Content);
            _reset = BuildFooter(window.Footer, ResetCurrentTab);
            if (_groups.Count > 0) SelectTab(0, playPage: false); // the window's entrance pops the first page in
            else Main.Log.Warn("UISettingsMenu: no settings to show.");
            UIBounce.AddIntroOnly(window.Root.gameObject);
            UIStagger.AddTo(window.Root.gameObject).Play();
            Main.Log.Debug($"UISettingsMenu: opened with {_groups.Count} tabs.");
            return true;
        }

        // The one teardown: the rows' subscriptions undone, then everything saved.
        private void OnClosed(UIMenuLayer layer)
        {
            layer.Closed -= OnClosed;
            _rows.Teardown();
            UIColorPicker.Close(); // [CHANGED] 2026-11-29: a picker left open would keep editing a closed row
            UIConfirmDialog.Close(); // [CHANGED] 2026-11-29: an open question is cancelled (e.g. reverts the display)
            SettingsRegistry.SaveAll();
            VanillaOptions.SaveIfChanged(); // [CHANGED] 2026-11-29: the game's own options, like its Options window on close
        }

        // [CHANGED] 2026-11-29: re-reads every game-backed page (the game may have changed them meanwhile, e.g. in game).
        // [PERFORMANCE] One field / property read per bound setting, once per open.
        private static void PullGameValues()
        {
            foreach (var group in SettingsRegistry.Groups)
                if (group.IsGameBacked) group.PullFromGame(false);
        }

        // [CHANGED] 2026-11-29: the footer, bottom right: Reset to Defaults as a hold button (slice 3c; one tab since
        // 2026-11-29, Mistress). Its tooltip names the tab it resets.
        private static UIHoldButton BuildFooter(RectTransform footer, Action onReset)
        {
            var reset = UIHoldButton.Add(footer, string.Format(ResetText, ""), ResetWidth, onReset); // named per tab
            var rect = (RectTransform)reset.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(1f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f); // shakes and pops around its centre (Mistress: it pivoted on its right end)
            rect.anchoredPosition = new Vector2(-ResetWidth / 2f, 0f);
            return reset;
        }

        // [CHANGED] 2026-11-29 (Mistress): resets only the current tab: every setting shown on it (its own and those other
        // tabs show here) back to its default (Slimecow's when on), like clicking each reset arrow. Game options go to
        // the game as a player's change would (the profile is saved on close). The language isn't touched any more.
        // [PERFORMANCE] One Reset per setting on the tab; rows update through their change events.
        private void ResetCurrentTab()
        {
            if (_tab < 0 || _tab >= _groups.Count) return;
            var group = _groups[_tab];
            int count = 0;
            foreach (var e in Entries(group, includeHidden: true))
            {
                if (e.Setting is ActionSetting) continue;
                try { e.Setting.Reset(); count++; }
                catch (Exception ex) { Main.Log.Error($"UISettingsMenu: resetting '{e.Setting.Key}' failed: {ex}"); }
            }
            Main.Log.Debug($"UISettingsMenu: reset {count} settings on '{group.ModId}'.");
        }

        // ---- The game's own windows ([CHANGED] 2026-11-29, slice 3d-1) -----------------------------------------------
        // Main Settings' buttons open the game's windows the way the main menu's buttons do. Ours closes first (our
        // layers sit above the game's windows and would cover them) and reopens when the game's window closes.
        // [SOURCE] MainMenuUI.InstantiateAndWaitForDestroy decompile; our old SettingsWindow.OpenGameWindow.

        /// <summary>Opens the game's Manage DLC window (main menu only); Settings reopens when it closes.</summary>
        internal static void OpenManageDlc() => OpenGameWindow(m => m.manageDLCUI, "Manage DLC");

        /// <summary>[CHANGED] 2026-11-29: opens our About page on top of Options (Mistress; was the game's window).</summary>
        internal static void OpenAbout()
        {
            var settings = UILayerStack.Find(LayerId);
            UIAboutMenu.Open(settings != null ? settings.Canvas : _scaleFrom);
        }

        private static void OpenGameWindow(Func<MainMenuUI, GameObject> prefab, string what)
        {
            var menu = VanillaMainMenu.Menu();
            if (menu == null) { Main.Log.Warn($"UISettingsMenu: {what} only opens from the main menu."); return; }
            UILayerStack.Close(UILayerStack.Find(LayerId));
            var opened = menu.InstantiateAndWaitForDestroy(prefab(menu));
            var ui = opened != null ? opened.GetComponent<BaseUI>() : null;
            if (ui == null) { Main.Log.Warn($"UISettingsMenu: the game's {what} window didn't open."); Open(_scaleFrom); return; }
            ui.onDestroy += () => Open(_scaleFrom);
        }

        // ---- Left: main tabs ----------------------------------------------------------------------------------------

        // Game-backed groups first, a gap, then the mod groups; groups with nothing to show are left out.
        private void BuildTabs(RectTransform content)
        {
            var list = UIScrollList.Add(content, _windowColor, autoHideBar: true);
            var rect = list.Root;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = new Vector2(TabListWidth, 0f);

            bool anyGame = false, gapAdded = false;
            for (int pass = 0; pass < 2; pass++)
            {
                bool gamePass = pass == 0;
                foreach (var group in SettingsRegistry.Groups)
                {
                    if (group.IsGameBacked != gamePass || Entries(group).Count == 0) continue;
                    if (gamePass) anyGame = true;
                    else if (anyGame && !gapAdded) { AddGap(list.Content, TabGap); gapAdded = true; }

                    int index = _groups.Count;
                    _groups.Add(group);
                    // [CHANGED] Mistress, 2026-11-27: tabs are tab buttons (Phosphor capsules), not cards.
                    _tabs.Add(UITabButton.Add(list.Content, group.DisplayName ?? DisplayName(group.ModId),
                                              () => SelectTab(index, playPage: true)));
                }
            }
        }

        private void SelectTab(int index, bool playPage)
        {
            if (index == _tab) return;
            Highlight(_tabs, _tab, index);
            _tab = index;
            string tabName = _groups[index].DisplayName ?? DisplayName(_groups[index].ModId);
            if (_reset != null) _reset.Text = string.Format(ResetText, SettingsName(tabName));
            UITooltip.SetText(_reset != null ? _reset.gameObject : null, string.Format(ResetTooltip, tabName));

            _categories.Clear();
            foreach (var e in Entries(_groups[index]))
                if (!_categories.Contains(e.Category)) _categories.Add(e.Category);
            BuildSubtabs();
            if (playPage && _categories.Count > 1) UIStagger.AddTo(_subtabs.gameObject).Play(); // new subtabs pop in
            _subtab = -1;
            SelectSubtab(0, playPage);
        }

        // ---- Right: subtabs + rows ----------------------------------------------------------------------------------

        // A panel holding the subtab grid (top) and the rows' scroll list (the rest). The list's clip edge sits on the
        // panel's left edge, its 8 px inside the list's own padding, so popping rows aren't cut (old lesson).
        private void BuildPanel(RectTransform content)
        {
            var panel = UISpriteImage.Add(content, "Panel", UISpriteLibrary.Panel, UIColorShades.Panel(_windowColor));
            UIStretch.Fill(panel.rectTransform, TabListWidth + ColumnGap, 0f, 0f, 0f);
            var column = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            column.padding = new RectOffset(0, PanelPadding, PanelPadding, PanelPadding);
            column.spacing = PanelPadding;
            column.childControlWidth = true;
            column.childControlHeight = true;
            column.childForceExpandWidth = true;
            column.childForceExpandHeight = false;

            _subtabs = NewRect(panel.transform, "Subtabs");
            var grid = _subtabs.gameObject.AddComponent<GridLayoutGroup>();
            grid.padding = new RectOffset(PanelPadding, 0, 0, 0);
            grid.cellSize = SubtabSize;
            grid.spacing = new Vector2(SubtabSpacing, SubtabSpacing);
            grid.startAxis = GridLayoutGroup.Axis.Horizontal;
            grid.constraint = GridLayoutGroup.Constraint.Flexible; // wraps onto more rows when they don't fit

            _list = UIScrollList.Add(panel.transform, _windowColor, background: false, autoHideBar: true,
                                     padding: new RectOffset(PanelPadding, 0, 0, 0));
            _list.Root.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;
        }

        // The subtab buttons for the current tab (rebuilt per tab); hidden when there's only one category.
        private void BuildSubtabs()
        {
            for (int i = _subtabs.childCount - 1; i >= 0; i--)
            {
                var old = _subtabs.GetChild(i).gameObject; // a tab button's root
                old.SetActive(false); // out of the grid and the stagger now; destroyed at the frame's end
                UnityEngine.Object.Destroy(old);
            }
            _subtabButtons.Clear();
            _subtabs.gameObject.SetActive(_categories.Count > 1);
            for (int i = 0; i < _categories.Count; i++)
            {
                int index = i;
                string name = string.IsNullOrEmpty(_categories[i]) ? GeneralCategory : _categories[i];
                _subtabButtons.Add(UITabButton.Add(_subtabs, name, () => SelectSubtab(index, playPage: true)));
            }
        }

        private void SelectSubtab(int index, bool playPage)
        {
            if (index == _subtab || index < 0 || index >= _categories.Count) return;
            Highlight(_subtabButtons, _subtab, index);
            _subtab = index;

            foreach (var page in _pages.Values) page.SetActive(false);
            var group = _groups[_tab];
            string key = group.ModId + "/" + _categories[index];
            if (!_pages.TryGetValue(key, out var current))
            {
                current = BuildPage(group, _categories[index]);
                _pages[key] = current;
            }
            current.SetActive(true);
            LayoutRebuilder.ForceRebuildLayoutImmediate(_list.Content);
            _list.Scroll.verticalNormalizedPosition = 1f; // top
            if (playPage) UIStagger.AddTo(current).Play(); // every showing replays the rows' pop-in
        }

        // One page: grouped by section (in order of each section's first appearance, settings in declaration order),
        // a header for each named section; options before keys, so a module's option shown here sits with the tab's
        // own options. A row that fails to build is logged and left out; the rest still builds.
        private GameObject BuildPage(SettingsGroup group, string category)
        {
            var page = NewRect(_list.Content, "Page " + group.ModId + " " + category);
            var column = page.gameObject.AddComponent<VerticalLayoutGroup>();
            column.spacing = UIScrollList.RowSpacing;
            column.childControlWidth = true;
            column.childControlHeight = true;
            column.childForceExpandWidth = true;
            column.childForceExpandHeight = false;

            var entries = Entries(group);
            var sections = new List<string>();
            foreach (var e in entries)
                if (e.Category == category && !sections.Contains(e.Section)) sections.Add(e.Section);

            int rows = 0;
            foreach (var section in sections)
            {
                if (!string.IsNullOrEmpty(section)) UIBounce.AddIntroOnly(_rows.Header(page, section));
                for (int pass = 0; pass < 2; pass++)
                    foreach (var e in entries)
                        if (e.Category == category && e.Section == section && (e.Setting is KeyBindSetting) == (pass == 1))
                            if (TryRow(page, e.Setting)) rows++;
            }
            Main.Log.Debug($"UISettingsMenu: built page '{group.ModId}/{category}' ({rows} rows).");
            return page.gameObject;
        }

        private bool TryRow(Transform page, Setting setting)
        {
            int before = page.childCount;
            try
            {
                UIBounce.AddIntroOnly(_rows.Row(page, setting));
                return true;
            }
            catch (Exception e)
            {
                Main.Log.Error($"UISettingsMenu: row '{setting.Key}' failed to build: {e}");
                for (int i = page.childCount - 1; i >= before; i--) UnityEngine.Object.Destroy(page.GetChild(i).gameObject);
                return false;
            }
        }

        // ---- Which settings a tab shows -----------------------------------------------------------------------------
        // Its own settings where they're declared, then other groups' settings placed into it with ShowIn.
        // [PERFORMANCE] Built per tab / page while the window builds them; never per frame.

        private struct Entry
        {
            public Setting Setting;
            public string Category;
            public string Section;
        }

        // [CHANGED] 2026-11-29: hidden settings (HideFromMenu) are left out unless includeHidden (the tab's reset).
        private static List<Entry> Entries(SettingsGroup tab, bool includeHidden = false)
        {
            var list = new List<Entry>();
            foreach (var s in tab.All)
                if (includeHidden || !s.Hidden)
                    list.Add(new Entry { Setting = s, Category = s.Category, Section = s.Section });

            foreach (var group in SettingsRegistry.Groups)
            {
                if (group == tab) continue;
                foreach (var s in group.All)
                    foreach (var p in s.AlsoShownIn)
                        if (p.TabId == tab.ModId && (includeHidden || !s.Hidden))
                            list.Add(new Entry { Setting = s, Category = p.Category, Section = p.Section });
            }
            return list;
        }

        // ---- Helpers ------------------------------------------------------------------------------------------------

        // Moves the selection from one tab button to another (-1 = none).
        private static void Highlight(List<UITabButton> tabs, int from, int to)
        {
            if (from >= 0 && from < tabs.Count) tabs[from].SetSelected(false);
            if (to >= 0 && to < tabs.Count) tabs[to].SetSelected(true);
        }

        /// <summary>
        /// [CHANGED] 2026-11-29: a tab's name as "… Settings" for the reset button: "Main Settings" stays, "Core" → "Core
        /// Settings", "Controls" → "Control Settings" (a trailing plural "s" dropped first).
        /// </summary>
        private static string SettingsName(string tabName)
        {
            if (tabName.EndsWith(SettingsSuffix, StringComparison.Ordinal)) return tabName;
            string single = tabName.Length > 3 && tabName.EndsWith("s", StringComparison.Ordinal) && !tabName.EndsWith("ss", StringComparison.Ordinal)
                ? tabName.Substring(0, tabName.Length - 1) : tabName;
            return single + SettingsSuffix;
        }

        /// <summary>"slimecow_core" → "Core".</summary>
        private static string DisplayName(string modId)
        {
            string name = modId.StartsWith(ModIdPrefix) ? modId.Substring(ModIdPrefix.Length) : modId;
            return name.Length == 0 ? modId : char.ToUpperInvariant(name[0]) + name.Substring(1);
        }

        private static void AddGap(Transform parent, float height)
        {
            var gap = NewRect(parent, "Gap").gameObject.AddComponent<LayoutElement>();
            gap.minHeight = gap.preferredHeight = height;
        }

        private static RectTransform NewRect(Transform parent, string name)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            return rect;
        }
    }
}
