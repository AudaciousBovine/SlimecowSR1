using System;
using System.Collections.Generic;
using SlimecowCore.Settings;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SlimecowCore.UI
{
    // [CHANGED] Settings window layout: module list on the left (the game's tab buttons, stacked), the selected
    // module's settings on the right in the game's scroll list (category headers + rows), description line below.
    // [SOURCE] Layout like SRML's Mods window / the game's Load Game window (list left, details right). Templates
    //          via UiTemplates: TabsPanel/VideoTab, InputPanel/KeysPanel (ScrollView + BindingsPanel + Vert Scrollbar).
    // [PERFORMANCE] A module's page is built the first time it's selected, then kept until the window closes
    //          (switching back just shows it). No per-frame work.

    /// <summary>Builds and drives the settings window's content inside the cloned main panel.</summary>
    internal sealed class SettingsLayout
    {
        private const string ModIdPrefix = "slimecow_";
        private const float ListWidth = 240f;
        private const float Gap = 16f;
        private const float SidePadding = 24f;
        private const float TopOffset = 90f;     // below the title
        private const float BottomOffset = 80f;  // room for the description line
        private const float ScrollbarWidth = 50f;
        private const float TabHeight = 50f;

        private readonly Dictionary<SettingsGroup, GameObject> _pages = new Dictionary<SettingsGroup, GameObject>();
        private readonly SettingRows _rows;
        private Transform _content;
        private ScrollRect _scroll;
        private TMP_Text _description;

        private SettingsLayout(List<Action> cleanup)
        {
            _rows = new SettingRows(cleanup, ShowDescription);
        }

        /// <summary>Builds the layout inside <paramref name="panel"/> and selects the first module.</summary>
        public static SettingsLayout Build(Transform panel, List<Action> cleanup)
        {
            var layout = new SettingsLayout(cleanup);
            var body = NewRect("Body", panel);
            Stretch(body, SidePadding, BottomOffset, -SidePadding, -TopOffset);

            var list = layout.BuildModuleList(body);
            layout.BuildScrollArea(body);
            layout.BuildDescription(panel);
            layout.BuildTabs(list);
            return layout;
        }

        // ---- Parts -----------------------------------------------------------------------------------------------

        private Transform BuildModuleList(Transform body)
        {
            var list = NewRect("Modules", body);
            list.anchorMin = new Vector2(0f, 0f);
            list.anchorMax = new Vector2(0f, 1f);
            list.pivot = new Vector2(0f, 1f);
            list.offsetMin = Vector2.zero;
            list.offsetMax = new Vector2(ListWidth, 0f);

            var layout = list.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            layout.spacing = 10f;
            list.gameObject.AddComponent<ToggleGroup>();
            return list;
        }

        private void BuildScrollArea(Transform body)
        {
            var template = UiTemplates.Options(UiTemplates.ScrollList);
            if (template == null) return;

            var area = UnityEngine.Object.Instantiate(template.gameObject, body, false);
            area.SetActive(true);
            Stretch((RectTransform)area.transform, ListWidth + Gap, 0f, 0f, 0f);

            var view = area.transform.Find(UiTemplates.ScrollView) as RectTransform;
            var bar = area.transform.Find(UiTemplates.Scrollbar) as RectTransform;
            _content = area.transform.Find(UiTemplates.ScrollContent);
            if (view == null || bar == null || _content == null) { Main.Log.Warn("SettingsLayout: scroll list parts missing."); return; }

            Stretch(view, 0f, 0f, -(ScrollbarWidth + 10f), 0f);
            bar.anchorMin = new Vector2(1f, 0f);
            bar.anchorMax = new Vector2(1f, 1f);
            bar.pivot = new Vector2(1f, 0.5f);
            bar.offsetMin = new Vector2(-ScrollbarWidth, 0f);
            bar.offsetMax = Vector2.zero;

            for (int i = _content.childCount - 1; i >= 0; i--) UnityEngine.Object.DestroyImmediate(_content.GetChild(i).gameObject);
            var contentRect = (RectTransform)_content;
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.offsetMin = new Vector2(0f, contentRect.offsetMin.y);
            contentRect.offsetMax = new Vector2(0f, 0f);

            var layout = _content.GetComponent<VerticalLayoutGroup>() ?? _content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(16, 16, 12, 12);
            layout.spacing = 6f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            _scroll = view.GetComponent<ScrollRect>();
        }

        private void BuildDescription(Transform panel)
        {
            var template = UiTemplates.Options(UiTemplates.Label);
            if (template == null) return;
            var go = UnityEngine.Object.Instantiate(template.gameObject, panel, false);
            foreach (var xlate in go.GetComponentsInChildren<XlateText>(true)) UnityEngine.Object.DestroyImmediate(xlate);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.offsetMin = new Vector2(SidePadding, 20f);
            rect.offsetMax = new Vector2(-SidePadding, 70f);
            _description = go.GetComponent<TMP_Text>();
            if (_description != null)
            {
                _description.text = "";
                _description.alignment = TextAlignmentOptions.MidlineLeft;
                _description.enableWordWrapping = true;
            }
        }

        private void BuildTabs(Transform list)
        {
            var template = UiTemplates.Options(UiTemplates.Tab);
            var group = list.GetComponent<ToggleGroup>();
            Toggle first = null;

            foreach (var settings in CoreSettings.Groups)
            {
                if (settings.All.Count == 0) continue;
                var tab = template != null ? UnityEngine.Object.Instantiate(template.gameObject, list, false) : null;
                var toggle = tab != null ? tab.GetComponent<Toggle>() : null;
                if (toggle == null) continue;

                tab.SetActive(true);
                foreach (var xlate in tab.GetComponentsInChildren<XlateText>(true)) UnityEngine.Object.DestroyImmediate(xlate);
                var text = tab.GetComponentInChildren<TMP_Text>(true);
                if (text != null) text.text = DisplayName(settings.ModId);
                var element = tab.GetComponent<LayoutElement>() ?? tab.AddComponent<LayoutElement>();
                element.preferredWidth = -1f;
                element.minHeight = element.preferredHeight = TabHeight;

                var captured = settings;
                toggle.onValueChanged = new Toggle.ToggleEvent();
                toggle.isOn = false;
                toggle.group = group;
                toggle.onValueChanged.AddListener(on => { if (on) Select(captured); });
                if (first == null) first = toggle;
            }

            if (first != null) first.isOn = true; // selects the first module
            else Main.Log.Warn("SettingsLayout: no modules with settings.");
        }

        // ---- Pages -----------------------------------------------------------------------------------------------

        private void Select(SettingsGroup settings)
        {
            if (_content == null) return;
            foreach (var page in _pages.Values) page.SetActive(false);

            if (!_pages.TryGetValue(settings, out var current))
            {
                current = BuildPage(settings);
                _pages[settings] = current;
            }
            current.SetActive(true);
            ShowDescription("");
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)_content);
            if (_scroll != null) _scroll.verticalNormalizedPosition = 1f; // top
        }

        private GameObject BuildPage(SettingsGroup settings)
        {
            var page = NewRect("Page " + settings.ModId, _content).gameObject;
            var layout = page.AddComponent<VerticalLayoutGroup>();
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            layout.spacing = 6f;

            string category = null;
            foreach (var setting in settings.All) // declaration order; a header whenever the category changes
            {
                if (setting.Category != category)
                {
                    category = setting.Category;
                    if (!string.IsNullOrEmpty(category)) _rows.Header(page.transform, category);
                }
                _rows.Row(page.transform, setting);
            }
            return page;
        }

        private void ShowDescription(string text)
        {
            if (_description != null) _description.text = text ?? "";
        }

        // ---- Helpers ---------------------------------------------------------------------------------------------

        /// <summary>"slimecow_survival" → "Survival".</summary>
        private static string DisplayName(string modId)
        {
            string name = modId.StartsWith(ModIdPrefix) ? modId.Substring(ModIdPrefix.Length) : modId;
            return name.Length == 0 ? modId : char.ToUpperInvariant(name[0]) + name.Substring(1);
        }

        private static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        /// <summary>Stretches to the parent with the given edge offsets (left, bottom, right, top).</summary>
        private static void Stretch(RectTransform rect, float left, float bottom, float right, float top)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(right, top);
        }
    }
}
