using UnityEngine;

namespace SlimecowCore.UI
{
    // [CHANGED] Source of the game's own UI pieces for cloning, so mod UI looks and behaves exactly like the game's
    // (sprites, colours, styler components, sounds, gamepad highlight).
    // [SOURCE] Options prefab (MainMenuUI.optionsUI / PauseMenu.optionsUI) and New Game prefab (MainMenuUI.newGameUI);
    //          exact paths from the Slimecow UI dump (2026-11-21). The game is frozen, so fixed paths are safe.
    // [PERFORMANCE] Prefabs cached on first sight; each part resolved once by direct path (no searching) and cached.

    /// <summary>Exact-path access to parts of the game's Options and New Game window prefabs.</summary>
    public static class UiTemplates
    {
        // ---- Options prefab paths --------------------------------------------------------------------------------
        public const string MainPanel = "MainPanel";
        public const string Title = "Title";                       // relative to MainPanel
        public const string CloseButton = "CloseButton";           // relative to MainPanel
        public const string TabsPanelName = "TabsPanel";           // relative to MainPanel
        public const string ContentPanelName = "ContentPanel";     // relative to MainPanel

        private const string Quality = "MainPanel/ContentPanel/VideoPanel/QualityPanel/QualitySubpanel";
        public const string Tab = "MainPanel/TabsPanel/VideoTab";
        public const string Toggle = Quality + "/DetailsGrid/AmbientOcclusionRow/AmbientOcclusionToggle";
        public const string Slider = Quality + "/FOVRow/FOVSlider";
        public const string Label = Quality + "/FOVRow/FOVLabel";
        public const string Dropdown = Quality + "/DetailsGrid/AntialiasingRow/AntialiasingDropdown";
        public const string ScrollList = "MainPanel/ContentPanel/InputPanel/KeysPanel";
        public const string PinkButton = "MainPanel/ContentPanel/InputPanel/ResetDefaults";

        // Children of ScrollList
        public const string ScrollView = "ScrollView";
        public const string ScrollContent = "ScrollView/BindingsPanel";
        public const string Scrollbar = "Vert Scrollbar";

        // ---- New Game prefab paths --------------------------------------------------------------------------------
        public const string InputField = "Panel/InfoPanel/GameName";
        public const string InputFieldText = "Text"; // relative to InputField (legacy Text)

        private static GameObject _optionsPrefab;
        private static GameObject _newGamePrefab;

        /// <summary>Remembers the prefabs referenced by the main menu (call when it loads). Safe to call repeatedly.</summary>
        public static void CacheFrom(MainMenuUI menu)
        {
            if (menu == null) return;
            if (_optionsPrefab == null) _optionsPrefab = menu.optionsUI;
            if (_newGamePrefab == null) _newGamePrefab = menu.newGameUI;
        }

        /// <summary>The game's Options window prefab, or null if no menu that references it was seen yet.</summary>
        public static GameObject OptionsPrefab
        {
            get
            {
                if (_optionsPrefab != null) return _optionsPrefab;
                CacheFrom(Object.FindObjectOfType<MainMenuUI>());
                if (_optionsPrefab == null && SRSingleton<PauseMenu>.Instance != null)
                    _optionsPrefab = SRSingleton<PauseMenu>.Instance.optionsUI;
                if (_optionsPrefab == null) Main.Log.Warn("UiTemplates: Options window prefab not found.");
                return _optionsPrefab;
            }
        }

        /// <summary>A part of the Options prefab by exact path. Null if missing (logged).</summary>
        public static Transform Options(string path) => Part(OptionsPrefab, path, "Options");

        /// <summary>
        /// [CHANGED] The save icons the game offers for a new game (its New Game prefab's list), or an empty array if
        /// no main menu was seen yet (logged).
        /// </summary>
        public static Identifiable.Id[] NewGameIconIds
        {
            get
            {
                var ui = _newGamePrefab != null ? _newGamePrefab.GetComponent<NewGameUI>() : null;
                if (ui != null && ui.availIconIds != null) return ui.availIconIds;
                Main.Log.Warn("UiTemplates: the New Game icon list is not available.");
                return new Identifiable.Id[0];
            }
        }

        /// <summary>A part of the New Game prefab by exact path. Null if missing (logged).</summary>
        public static Transform NewGame(string path) => Part(_newGamePrefab, path, "New Game");

        private static readonly System.Collections.Generic.Dictionary<string, Transform> _parts =
            new System.Collections.Generic.Dictionary<string, Transform>();

        private static Transform Part(GameObject prefab, string path, string prefabName)
        {
            string key = prefabName + ":" + path;
            if (_parts.TryGetValue(key, out var cached) && cached != null) return cached;

            if (prefab == null) { Main.Log.Warn($"UiTemplates: {prefabName} prefab not available for '{path}'."); return null; }
            var part = prefab.transform.Find(path);
            if (part == null) { Main.Log.Warn($"UiTemplates: '{path}' not found in the {prefabName} prefab."); return null; }
            _parts[key] = part;
            return part;
        }
    }
}
