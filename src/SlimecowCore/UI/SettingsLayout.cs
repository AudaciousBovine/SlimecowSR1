using System;
using System.Collections.Generic;
using SlimecowCore.Settings;
using SlimecowCore.UI.Kit;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SlimecowCore.UI
{
    // [CHANGED] Settings window layout built from the Slimecow UI kit: module tabs on the left, the selected module's
    // settings in a scroll list on the right (category headers + rows), description line below.
    // [SOURCE] Layout like SRML's Mods window / the game's Load Game window (list left, details right).
    // [PERFORMANCE] A module's page is built the first time it's selected, then kept until the window closes
    //          (switching back just shows it). No per-frame work.

    /// <summary>Builds and drives the settings window's content inside the window frame.</summary>
    internal sealed class SettingsLayout
    {
        private const string ModIdPrefix = "slimecow_";
        private const float ListWidth = 240f;
        private const float Gap = 16f;
        private const float SidePadding = 28f;
        private const float TopOffset = 90f;     // below the title
        private const float BottomOffset = 80f;  // room for the description line
        private const float TabHeight = 50f;

        private readonly Dictionary<SettingsGroup, GameObject> _pages = new Dictionary<SettingsGroup, GameObject>();
        private readonly SettingRows _rows;
        private KitScroll _scroll;
        private TMP_Text _description;

        private SettingsLayout(List<Action> cleanup)
        {
            _rows = new SettingRows(cleanup, ShowDescription);
        }

        /// <summary>Builds the layout inside <paramref name="window"/> and selects the first module.</summary>
        public static SettingsLayout Build(Transform window, List<Action> cleanup)
        {
            var layout = new SettingsLayout(cleanup);
            var body = Kit.Kit.NewRect(window, "Body");
            Kit.Kit.Fill(body, SidePadding, BottomOffset, SidePadding, TopOffset);

            var list = BuildModuleList(body);
            layout.BuildScrollArea(body);
            layout.BuildDescription(window);
            layout.BuildTabs(list);
            return layout;
        }

        // ---- Parts -----------------------------------------------------------------------------------------------

        private static Transform BuildModuleList(Transform body)
        {
            var list = Kit.Kit.NewRect(body, "Modules");
            list.anchorMin = new Vector2(0f, 0f);
            list.anchorMax = new Vector2(0f, 1f);
            list.pivot = new Vector2(0f, 1f);
            list.offsetMin = Vector2.zero;
            list.offsetMax = new Vector2(ListWidth, 0f);
            var column = Kit.Kit.Column(list, 10f);
            column.childAlignment = TextAnchor.UpperCenter;
            list.gameObject.AddComponent<ToggleGroup>();
            return list;
        }

        private void BuildScrollArea(Transform body)
        {
            _scroll = KitScroll.Create(body);
            Kit.Kit.Fill(_scroll.Root, ListWidth + Gap, 0f, 0f, 0f);
        }

        private void BuildDescription(Transform window)
        {
            _description = Kit.Kit.Label(window, "", UiStyle.BodySize, UiStyle.TextDark);
            _description.enableWordWrapping = true;
            var rect = _description.rectTransform;
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.offsetMin = new Vector2(SidePadding, 20f);
            rect.offsetMax = new Vector2(-SidePadding, 70f);
        }

        private void BuildTabs(Transform list)
        {
            var group = list.GetComponent<ToggleGroup>();
            Toggle first = null;

            foreach (var settings in CoreSettings.Groups)
            {
                if (settings.All.Count == 0) continue;
                var tab = Kit.Kit.Tab(list, DisplayName(settings.ModId), group);
                Kit.Kit.Layout(tab, preferredHeight: TabHeight, minHeight: TabHeight);
                var captured = settings;
                tab.onValueChanged.AddListener(on => { if (on) Select(captured); });
                if (first == null) first = tab;
            }

            if (first != null) first.isOn = true; // selects the first module
            else Main.Log.Warn("SettingsLayout: no modules with settings.");
        }

        // ---- Pages -----------------------------------------------------------------------------------------------

        private void Select(SettingsGroup settings)
        {
            if (_scroll == null) return;
            foreach (var page in _pages.Values) page.SetActive(false);

            if (!_pages.TryGetValue(settings, out var current))
            {
                current = BuildPage(settings);
                _pages[settings] = current;
            }
            current.SetActive(true);
            ShowDescription("");
            LayoutRebuilder.ForceRebuildLayoutImmediate(_scroll.Content);
            _scroll.Scroll.verticalNormalizedPosition = 1f; // top
        }

        private GameObject BuildPage(SettingsGroup settings)
        {
            var page = Kit.Kit.NewRect(_scroll.Content, "Page " + settings.ModId);
            Kit.Kit.Column(page, 6f);

            string category = null;
            foreach (var setting in settings.All) // declaration order; a header whenever the category changes
            {
                if (setting.Category != category)
                {
                    category = setting.Category;
                    if (!string.IsNullOrEmpty(category)) _rows.Header(page, category);
                }
                _rows.Row(page, setting);
            }
            return page.gameObject;
        }

        private void ShowDescription(string text)
        {
            if (_description != null) _description.text = text ?? "";
        }

        /// <summary>"slimecow_survival" → "Survival".</summary>
        private static string DisplayName(string modId)
        {
            string name = modId.StartsWith(ModIdPrefix) ? modId.Substring(ModIdPrefix.Length) : modId;
            return name.Length == 0 ? modId : char.ToUpperInvariant(name[0]) + name.Substring(1);
        }
    }
}
