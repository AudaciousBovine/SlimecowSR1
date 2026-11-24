using System;
using System.Collections.Generic;
using SlimecowCore.Settings;
using SlimecowCore.UI.Kit;
using UnityEngine;
using UnityEngine.UI;

namespace SlimecowCore.UI
{
    // [CHANGED] Settings window layout from the Slimecow UI kit, two levels (Mistress's design):
    // - main tabs on the left = modules, in a scroll list whose scrollbar only appears when they overflow;
    // - inside the right panel: subtabs along the top = the module's categories (wrapping onto more rows; hidden when
    //   the module has only one category), and below them that category's settings in a scroll list, with a
    //   header wherever a setting's section changes (Setting.Section, via InSection()).
    // [SOURCE] Layout like SRML's Mods window / the game's Options (tabs on top). Unity GridLayoutGroup for wrapping.
    // [PERFORMANCE] Pages: the first one when built, the rest prebuilt one per frame (SettingsContent); kept for the session.
    //          Subtab buttons are rebuilt only when switching modules. No per-frame work.

    /// <summary>Builds and drives the settings window's content inside the window frame.</summary>
    internal sealed class SettingsLayout
    {
        private const string ModIdPrefix = "slimecow_";
        private const float ListWidth = 240f;
        private const float Gap = 16f;
        private const float SidePadding = 28f;
        private const float TopOffset = 90f;     // below the title
        private const float BottomOffset = 30f + FooterHeight + FooterGap; // [CHANGED] room for the footer
        private const float FooterHeight = UiStyle.RowHeight;
        private const float FooterGap = 16f;
        private const float ResetButtonWidth = 300f;
        private const string ResetOptionsText = "Reset Options"; // [CHANGED] options only (Mistress)
        private const float TabHeight = 50f;
        private const float TabGap = 24f; // [CHANGED] between the game tabs and the mod tabs
        private static readonly Vector2 SubtabSize = new Vector2(180f, 44f);
        private const float SubtabSpacing = 10f;
        private const int PanelPadding = 16;
        private const int ListBottomGap = 6; // [CHANGED] the list's clip edge stays clear of the panel's rounded bottom

        private readonly Dictionary<string, GameObject> _pages = new Dictionary<string, GameObject>();
        private readonly SettingRows _rows;
        private RectTransform _subtabs;
        private ToggleGroup _subtabGroup;
        private KitScroll _scroll;

        private SettingsLayout(List<Action> cleanup, KitColorPicker picker, MonoBehaviour host)
        {
            _rows = new SettingRows(cleanup, picker);
            // [CHANGED] Pages build on their first visit, headers and rows popping in one per frame (Mistress; replaces
            // the prebuild of every page). Intro only: rows aren't buttons, so no hover bounce.
            _cascade = new KitCascade(host) { HoverBounce = false };
        }

        private readonly KitCascade _cascade;

        /// <summary>Builds whatever a page cascade still has queued, at once (e.g. the window closes mid-cascade).</summary>
        internal void FinishBuilding() => _cascade.Finish();

        /// <summary>Builds the layout inside <paramref name="window"/> and selects the first module.</summary>
        /// <param name="picker">Colour picker opened by colour rows' swatches; may be null (swatches then do nothing).</param>
        /// <param name="host">Runs the page cascades (an always-active object).</param>
        public static SettingsLayout Build(Transform window, List<Action> cleanup, KitColorPicker picker, MonoBehaviour host)
        {
            var layout = new SettingsLayout(cleanup, picker, host);
            // [CHANGED] The game's current values are read on every open by SettingsContent (this is built once).
            var body = Kit.Kit.NewRect(window, "Body");
            Kit.Kit.Fill(body, SidePadding, BottomOffset, SidePadding, TopOffset);

            var modules = BuildModuleList(body);
            layout.BuildRightPanel(body);
            layout.BuildModuleTabs(modules);
            BuildFooter(window);
            return layout;
        }

        private static string PageKey(SettingsGroup settings, string category) => settings.ModId + "/" + category;

        // [CHANGED] Footer, bottom right (Mistress): the options half of the game's "Reset Options & Achievements" as a
        // hold button (no key). Resetting achievements gets its own place later (Mistress; CoreSettings.ResetAchievements).
        // [SOURCE] OptionsUI.ResetProfile / AutoSaveDirector.ResetProfile decompiles (vanilla asks with a dialog).
        private static void BuildFooter(Transform window)
        {
            FooterButton(window, ResetOptionsText, ResetGameOptions, 0);
        }

        // Footer buttons from the right: slot 0 is rightmost.
        private static KitHoldButton FooterButton(Transform window, string label, Action onConfirm, int slot)
        {
            var button = KitHoldButton.Create(window, label, null, onConfirm, ResetButtonWidth);
            var rect = (RectTransform)button.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 0f);
            rect.sizeDelta = new Vector2(ResetButtonWidth, FooterHeight);
            float right = SidePadding + slot * (ResetButtonWidth + FooterGap);
            rect.anchoredPosition = new Vector2(-right, BottomOffset - FooterHeight - FooterGap);
            return button;
        }

        private static void ResetGameOptions()
        {
            CoreSettings.ResetGameOptions();
            DisplayResolution.Refresh(); // the reset may have changed the screen mode
        }

        // ---- Parts -----------------------------------------------------------------------------------------------

        // Main tabs: transparent scroll list; scrollbar appears only when the tabs overflow.
        private static Transform BuildModuleList(Transform body)
        {
            var list = KitScroll.Create(body, background: false, autoHideBar: true, padding: new RectOffset(2, 2, 2, 2));
            var root = list.Root;
            root.anchorMin = new Vector2(0f, 0f);
            root.anchorMax = new Vector2(0f, 1f);
            root.pivot = new Vector2(0f, 1f);
            root.offsetMin = Vector2.zero;
            root.offsetMax = new Vector2(ListWidth, 0f);
            list.Content.gameObject.AddComponent<ToggleGroup>();
            return list.Content;
        }

        // Right: light panel holding the subtab rows (top) and the settings scroll list (fills the rest).
        private void BuildRightPanel(Transform body)
        {
            var panel = Kit.Kit.Panel(body);
            Kit.Kit.Fill(panel.rectTransform, ListWidth + Gap, 0f, 0f, 0f);
            // [CHANGED] No left padding on the column (Mistress: bouncing / popping text was clipped 16 px inside the
            // panel): the list's clip edge sits on the panel's left edge and the 16 px moved into the list's own padding,
            // so the text stays put but can grow without being cut. The subtabs keep their 16 px via their grid padding.
            var column = Kit.Kit.Column(panel, SubtabSpacing, new RectOffset(0, PanelPadding, PanelPadding, ListBottomGap));
            column.childForceExpandHeight = false;

            _subtabs = Kit.Kit.NewRect(panel.transform, "Subtabs");
            var grid = _subtabs.gameObject.AddComponent<GridLayoutGroup>();
            grid.padding = new RectOffset(PanelPadding, 0, 0, 0);
            grid.cellSize = SubtabSize;
            grid.spacing = new Vector2(SubtabSpacing, SubtabSpacing);
            grid.startAxis = GridLayoutGroup.Axis.Horizontal;
            grid.constraint = GridLayoutGroup.Constraint.Flexible; // wraps onto more rows when they don't fit
            _subtabGroup = _subtabs.gameObject.AddComponent<ToggleGroup>();

            _scroll = KitScroll.Create(panel.transform, background: false, padding: new RectOffset(PanelPadding, 8, 4, 8));
            Kit.Kit.Layout(_scroll.Root).flexibleHeight = 1f;
        }

        // [CHANGED] Game tabs first (the game's own options), a small gap, then the mod tabs (Mistress's layout).
        private void BuildModuleTabs(Transform list)
        {
            var group = list.GetComponent<ToggleGroup>();
            Toggle first = null;
            bool anyGame = false, gapAdded = false;

            for (int pass = 0; pass < 2; pass++)
            {
                bool gamePass = pass == 0;
                foreach (var settings in CoreSettings.Groups)
                {
                    if (settings.IsGameBacked != gamePass || Entries(settings).Count == 0) continue;
                    if (gamePass) anyGame = true;
                    else if (anyGame && !gapAdded)
                    {
                        Kit.Kit.Layout(Kit.Kit.NewRect(list, "Gap"), preferredHeight: TabGap, minHeight: TabGap);
                        gapAdded = true;
                    }

                    var tab = Kit.Kit.Tab(list, settings.DisplayName ?? DisplayName(settings.ModId), group);
                    Kit.Kit.Layout(tab, preferredHeight: TabHeight, minHeight: TabHeight);
                    var captured = settings;
                    tab.onValueChanged.AddListener(on => { if (on) SelectModule(captured); });
                    if (first == null) first = tab;
                }
            }

            if (first != null) first.isOn = true; // selects the first tab
            else Main.Log.Warn("SettingsLayout: no modules with settings.");
        }

        // ---- Selection -------------------------------------------------------------------------------------------

        private void SelectModule(SettingsGroup settings)
        {
            for (int i = _subtabs.childCount - 1; i >= 0; i--) UnityEngine.Object.DestroyImmediate(_subtabs.GetChild(i).gameObject);

            var categories = Categories(settings);
            _subtabs.gameObject.SetActive(categories.Count > 1); // hidden when there's only one category

            Toggle first = null;
            foreach (var category in categories)
            {
                var tab = Kit.Kit.Tab(_subtabs, string.IsNullOrEmpty(category) ? "General" : category, _subtabGroup);
                var captured = category;
                tab.onValueChanged.AddListener(on => { if (on) SelectCategory(settings, captured); });
                if (first == null) first = tab;
            }

            if (first != null) first.isOn = true;
            else SelectCategory(settings, categories.Count > 0 ? categories[0] : "");
        }

        private void SelectCategory(SettingsGroup settings, string category)
        {
            _cascade.Finish(); // [CHANGED] a page left mid-cascade is completed, never kept half-built
            foreach (var page in _pages.Values) page.SetActive(false);

            string key = PageKey(settings, category);
            if (!_pages.TryGetValue(key, out var current))
            {
                current = BuildPage(settings, category);
                _pages[key] = current;
            }
            current.SetActive(true);
            LayoutRebuilder.ForceRebuildLayoutImmediate(_scroll.Content);
            _scroll.Scroll.verticalNormalizedPosition = 1f; // top
        }

        private GameObject BuildPage(SettingsGroup settings, string category)
        {
            var page = Kit.Kit.NewRect(_scroll.Content, "Page " + settings.ModId + " " + category);
            Kit.Kit.Column(page, 6f);
            // [CHANGED] Every later showing (tab switch, window reopened) replays the rows' pop-in (Mistress). Only
            // animation: nothing is rebuilt. On the first visit the cascade builds and animates them instead.
            Kit.KitStagger.AddTo(page.gameObject).StepSeconds = UiStyle.CascadeStep;
            // [CHANGED] Grouped by section (in order of each section's first appearance, settings in declaration order
            // within it), so a section's header appears once even if its settings are declared apart. No header for
            // settings without a section. Includes settings other modules show here (ShowIn), after the tab's own.
            var entries = Entries(settings);
            var sections = new List<string>();
            foreach (var e in entries)
                if (e.Category == category && !sections.Contains(e.Section)) sections.Add(e.Section);

            foreach (var section in sections)
            {
                if (!string.IsNullOrEmpty(section))
                {
                    var title = section; // [CHANGED] headers and rows are queued: they pop in one per frame
                    _cascade.Add(() => { int before = page.childCount; _rows.Header(page, title); return LastBuilt(page, before); });
                }
                // [CHANGED] Options first, then key rows, so a module's option shown here (e.g. Hold to Crouch) sits
                // with the tab's own options instead of after the keys.
                for (int pass = 0; pass < 2; pass++)
                    foreach (var e in entries)
                        if (e.Category == category && e.Section == section && (e.Setting is KeyBindSetting) == (pass == 1))
                        {
                            var setting = e.Setting;
                            _cascade.Add(() => TryRow(page, setting));
                        }
            }
            return page.gameObject;
        }

        // [CHANGED] What a main tab shows: its own settings where they're declared, then other groups' settings
        // placed into it with ShowIn. [PERFORMANCE] Built per page / subtab list, only when the UI builds.
        private struct Entry
        {
            public Setting Setting;
            public string Category;
            public string Section;
        }

        private static List<Entry> Entries(SettingsGroup tab)
        {
            var list = new List<Entry>();
            foreach (var s in tab.All)
                list.Add(new Entry { Setting = s, Category = s.Category ?? "", Section = s.Section ?? "" });

            foreach (var group in CoreSettings.Groups)
            {
                if (group == tab) continue;
                foreach (var s in group.All)
                    foreach (var p in s.AlsoShownIn)
                        if (p.TabId == tab.ModId)
                            list.Add(new Entry { Setting = s, Category = p.Category, Section = p.Section });
            }
            return list;
        }

        // [CHANGED] Fail soft: a row whose control throws is logged and removed; the rest of the page still builds
        // (previously the exception aborted the page, which was then rebuilt and duplicated on every visit).
        private GameObject TryRow(Transform page, Setting setting) // [CHANGED] returns the row (for the cascade)
        {
            int before = page.childCount;
            try { _rows.Row(page, setting); return LastBuilt(page, before); }
            catch (Exception e)
            {
                Main.Log.Error($"Settings UI: row '{setting.Key}' failed to build: {e}");
                for (int i = page.childCount - 1; i >= before; i--) UnityEngine.Object.Destroy(page.GetChild(i).gameObject);
                return null;
            }
        }

        // The first object a builder added to page (a row / header root), or null if it added nothing.
        private static GameObject LastBuilt(Transform page, int before) =>
            page.childCount > before ? page.GetChild(before).gameObject : null;

        // ---- Helpers ---------------------------------------------------------------------------------------------

        /// <summary>The module's categories in order of first appearance.</summary>
        private static List<string> Categories(SettingsGroup settings)
        {
            var list = new List<string>();
            foreach (var e in Entries(settings)) // [CHANGED] includes settings shown here from other modules
                if (!list.Contains(e.Category)) list.Add(e.Category);
            return list;
        }

        /// <summary>"slimecow_survival" → "Survival".</summary>
        private static string DisplayName(string modId)
        {
            string name = modId.StartsWith(ModIdPrefix) ? modId.Substring(ModIdPrefix.Length) : modId;
            return name.Length == 0 ? modId : char.ToUpperInvariant(name[0]) + name.Substring(1);
        }
    }
}
