using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Slimecow.Core.Foundation;
using Slimecow.Core.Lang;
using Slimecow.Core.SettingsData;

namespace Slimecow.Core.UI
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
        private const float SubtabSpacing = 6f;
        private const int PanelPadding = 8;
        private const string AboutKey = "b.about", DlcKey = "b.dlc"; // the game's own labels (UI bundle)
        // [CHANGED] 2026-12-03 (Mistress: four subtabs fill the top row): the width four tabs share, worked out from the
        // window: content (window − its padding both sides) − tab list − gap − the panel's padding both sides − 3 gaps.
        private const int SubtabsPerRow = 4;
        private static readonly float SubtabWidth = Mathf.Floor(
            (WindowSize.x - 2f * UIWindow.Padding - TabListWidth - ColumnGap - 2f * PanelPadding
             - (SubtabsPerRow - 1) * SubtabSpacing) / SubtabsPerRow);
        private static readonly Vector2 SubtabSize = new Vector2(SubtabWidth, UICapsuleButton.Height); // [CHANGED] tab buttons

        // Text (English for now; Features/Localization later).
        private const float ResetWidth = 300f;

        private readonly List<SettingsGroup> _groups = new List<SettingsGroup>();
        private readonly List<UITabButton> _tabs = new List<UITabButton>();
        private readonly List<UITabButton> _subtabButtons = new List<UITabButton>();
        private readonly List<string> _categories = new List<string>();
        private readonly Dictionary<string, GameObject> _pages = new Dictionary<string, GameObject>();
        private UISettingRows _rows;
        private UIHoldButton _reset;
        private RectTransform _footer, _legend; // [CHANGED] 2026-12-01: the tab's input legend, left in the footer
        private const float LegendInset = 8f;
        private Color _windowColor;
        private RectTransform _subtabs;
        private UIScrollList _list;
        private int _tab = -1, _subtab = -1;

        private static Canvas _scaleFrom; // the canvas it last opened over (to reopen after a game window)

        /// <summary>Opens the Settings window on top (or brings it to the front). <paramref name="scaleFrom"/>: a game canvas.</summary>
        public static void Open(Canvas scaleFrom)
        {
            _scaleFrom = scaleFrom;
            var menu = new UISettingsMenu(); // [CHANGED] 2026-12-01: one object per open, rebuilt in place on a language change
            UILayerStack.OpenLayer(LayerId, menu.Build, scaleFrom);
        }

        private bool _built; // [CHANGED] 2026-12-01: built once already (a rebuild keeps the tab, pending values)

        private bool Build(UIMenuLayer layer)
        {
            int keepTab = _tab, keepSubtab = _subtab;
            if (!_built)
            {
                SettingsRegistry.RaiseOpening(); // [CHANGED] 2026-11-29: pages refresh what they show (e.g. resolutions)
                PullGameValues(); // [CHANGED] 2026-11-29: the game's pages show its current options
            }
            ResetParts();
            var window = UIWindow.Add(layer.Content, CoreUITexts.SettingsTitle.Value, WindowSize, layer.Close, footer: true);
            _windowColor = window.Color;
            // [CHANGED] 2026-12-04 (Mistress): About and Manage DLC live in the header (always there; were General rows)
            window.AddHeaderButton(VanillaText.Get(AboutKey, CoreUITexts.SettingsAbout.Value), OpenAbout);
            window.AddHeaderButton(VanillaText.Get(DlcKey, CoreUITexts.SettingsManageDlc.Value), OpenManageDlc);
            _rows = new UISettingRows(_windowColor);
            layer.Closed += OnClosed;

            BuildTabs(window.Content);
            BuildPanel(window.Content);
            _footer = window.Footer;
            _reset = BuildFooter(window.Footer, ResetCurrentTab);
            if (_groups.Count > 0)
            {
                // the window's entrance pops the first page in; a rebuild returns to the tab / subtab it was on
                SelectTab(_built ? Mathf.Clamp(keepTab, 0, _groups.Count - 1) : 0, playPage: false);
                if (_built && keepSubtab > 0) SelectSubtab(keepSubtab, playPage: false);
            }
            else Main.Log.Warn("UISettingsMenu: no settings to show.");
            _built = true;
            UIBounce.AddIntroOnly(window.Root.gameObject);
            UIStagger.AddTo(window.Root.gameObject).Play();
            Main.Log.Debug($"UISettingsMenu: opened with {_groups.Count} tabs.");
            return true;
        }

        // [CHANGED] 2026-12-01: a rebuild starts from empty lists (the old layer's parts are gone).
        private void ResetParts()
        {
            _groups.Clear();
            _tabs.Clear();
            _subtabButtons.Clear();
            _categories.Clear();
            _pages.Clear();
            _tab = _subtab = -1;
            _legend = null;
        }

        // The one teardown: the rows' subscriptions undone, then everything saved.
        // [CHANGED] 2026-12-01: when the layer is only being rebuilt (language change), just the subscriptions.
        private void OnClosed(UIMenuLayer layer)
        {
            layer.Closed -= OnClosed;
            _rows.Teardown();
            if (layer.IsRebuilding) return;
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
            var reset = UIHoldButton.Add(footer, CoreUITexts.SettingsReset.Format(""), ResetWidth, onReset); // named per tab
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

        // [CHANGED] 2026-12-01 (Mistress): the tab's input legend (e.g. Controls: how to rebind) on the footer's left,
        // rebuilt per tab; none when the tab has none.
        // [PERFORMANCE] Only on a tab switch.
        private void ShowLegend(SettingsGroup tab)
        {
            if (_legend != null)
            {
                _legend.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(_legend.gameObject);
                _legend = null;
            }
            if (_footer == null || tab.Legend.Count == 0) return;
            _legend = UILegend.Add(_footer, tab.Legend, _windowColor);
            if (_legend == null) return;
            _legend.anchorMin = _legend.anchorMax = _legend.pivot = new Vector2(0f, 0.5f);
            // [CHANGED] 2026-12-01 (Mistress): 8 from the edge; [CHANGED] 2026-12-02: after the Back button
            _legend.anchoredPosition = new Vector2(UIWindow.FooterLeftStart + LegendInset, 0f);
        }

        // ---- Our own windows for the game's ([CHANGED] 2026-11-29) ----------------------------------------------------
        // Main Settings' buttons open ours on top of Options (Mistress: About, Manage DLC; the game's are replaced).

        /// <summary>
        /// Opens our Manage DLC window on top of Options. [CHANGED] 2026-12-04 (Mistress): its button closes it again
        /// when it's open (like the main menu's buttons).
        /// </summary>
        internal static void OpenManageDlc() => UILayerStack.Toggle(UIDlcMenu.LayerId, () => UIDlcMenu.Open(OptionsCanvas()));

        /// <summary>Opens our About page on top of Options; its button closes it again when it's open.</summary>
        internal static void OpenAbout() => UILayerStack.Toggle(UIAboutMenu.LayerId, () => UIAboutMenu.Open(OptionsCanvas()));

        private static Canvas OptionsCanvas()
        {
            var settings = UILayerStack.Find(LayerId);
            return settings != null ? settings.Canvas : _scaleFrom;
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
                    _tabs.Add(UITabButton.Add(list.Content, group.TabLabel, // [CHANGED] 2026-12-01: current language
                                              () => SelectTab(index, playPage: true)));
                }
            }
        }

        private void SelectTab(int index, bool playPage)
        {
            if (index == _tab) return;
            Highlight(_tabs, _tab, index);
            _tab = index;
            var tab = _groups[index]; // [CHANGED] 2026-12-01: names in the current language (SettingsGroup)
            if (_reset != null) _reset.Text = CoreUITexts.SettingsReset.Format(tab.TabSettingsLabel);
            UITooltip.SetText(_reset != null ? _reset.gameObject : null, CoreUITexts.SettingsResetTooltip.Format(tab.TabLabel));
            ShowLegend(tab);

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
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount; // [CHANGED] 2026-12-03: four per row, then wraps
            grid.constraintCount = SubtabsPerRow;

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
                string name = _groups[_tab].CategoryLabel(_categories[i]); // [CHANGED] 2026-12-01: current language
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
                if (!string.IsNullOrEmpty(section)) UIBounce.AddIntroOnly(_rows.Header(page, group.SectionLabel(section))); // [CHANGED] 2026-12-01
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
        // [CHANGED] 2026-11-30: and those whose ShowWhen condition doesn't hold now (ShownInMenu).
        private static List<Entry> Entries(SettingsGroup tab, bool includeHidden = false)
        {
            var list = new List<Entry>();
            foreach (var s in tab.All)
                if (includeHidden || s.ShownInMenu)
                    list.Add(new Entry { Setting = s, Category = s.Category, Section = s.Section });

            foreach (var group in SettingsRegistry.Groups)
            {
                if (group == tab) continue;
                foreach (var s in group.All)
                    foreach (var p in s.AlsoShownIn)
                        if (p.TabId == tab.ModId && (includeHidden || s.ShownInMenu))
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
