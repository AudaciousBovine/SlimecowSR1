using UnityEngine;

namespace SlimecowCore.UI
{
    // [CHANGED] Source of the game's own UI pieces (window panel, tabs, checkboxes, sliders, …) for cloning, so mod
    // UI looks and behaves exactly like the game's (sprites, colours, styler components, sounds, gamepad highlight).
    // [SOURCE] The Options window prefab, referenced by MainMenuUI.optionsUI and PauseMenu.optionsUI (decompiles);
    //          structure from the Slimecow UI dump: OptionsUI/MainPanel/{Title, TabsPanel, ContentPanel, CloseButton}.
    // [PERFORMANCE] Prefab looked up once and cached (the reference also keeps it loaded across scenes).

    /// <summary>Finds and caches the game's Options window prefab and named parts of it.</summary>
    public static class UiTemplates
    {
        public const string MainPanelPath = "MainPanel";
        public const string TitleName = "Title";
        public const string CloseButtonName = "CloseButton";
        public const string TabsPanelName = "TabsPanel";
        public const string ContentPanelName = "ContentPanel";

        private static GameObject _optionsPrefab;

        /// <summary>The game's Options window prefab, or null if no menu that references it is loaded yet.</summary>
        public static GameObject OptionsPrefab
        {
            get
            {
                if (_optionsPrefab != null) return _optionsPrefab;

                var mainMenu = Object.FindObjectOfType<MainMenuUI>();
                if (mainMenu != null) _optionsPrefab = mainMenu.optionsUI;
                else if (SRSingleton<PauseMenu>.Instance != null) _optionsPrefab = SRSingleton<PauseMenu>.Instance.optionsUI;

                if (_optionsPrefab == null) Main.Log.Warn("UiTemplates: Options window prefab not found.");
                return _optionsPrefab;
            }
        }

        /// <summary>Finds a part of the Options prefab by path (e.g. "MainPanel"). Null if missing (logged).</summary>
        public static Transform Find(string path)
        {
            var prefab = OptionsPrefab;
            if (prefab == null) return null;
            var part = prefab.transform.Find(path);
            if (part == null) Main.Log.Warn($"UiTemplates: '{path}' not found in the Options prefab.");
            return part;
        }
    }
}
