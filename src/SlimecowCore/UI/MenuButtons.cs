using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SlimecowCore.UI
{
    // [CHANGED] Adds a "Slimecow" button to the main menu that opens the settings window. (Pause menu: later step.)
    // [SOURCE] Clones the game's own OptionsButton, as SRML does for its Mods button (UI dump: ModsButton is an
    //          Options clone). Opening mirrors MainMenuUI.InstantiateAndWaitForDestroy (hide menu, show again on close).
    // [PERFORMANCE] Runs once per main-menu load (one frame later, so SRML's Mods button exists). Nothing per frame.

    /// <summary>Injects Slimecow entry buttons into the game's menus. Call <see cref="Init"/> once from PreLoad.</summary>
    public static class MenuButtons
    {
        private const string MainMenuScene = "MainMenu";
        private const string ButtonName = "SlimecowButton";
        private const string ButtonLabel = "Slimecow";
        private const string OptionsButtonName = "OptionsButton";
        private const string ModsButtonName = "ModsButton";

        private static bool _initialized;
        private static Runner _runner;

        public static void Init()
        {
            if (_initialized) return;
            _initialized = true;

            var go = new GameObject("Slimecow UI Runner");
            Object.DontDestroyOnLoad(go);
            _runner = go.AddComponent<Runner>();

            SceneManager.sceneLoaded += OnSceneLoaded; // lives for the whole session, so no unregister needed
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == MainMenuScene) _runner.StartCoroutine(InjectMainMenuNextFrame());
        }

        private static IEnumerator InjectMainMenuNextFrame()
        {
            yield return null; // let SRML add its Mods button first, so ours goes after it
            try { InjectMainMenu(); }
            catch (System.Exception e) { Main.Log.Error("MenuButtons: main menu injection failed: " + e); }
        }

        private static void InjectMainMenu()
        {
            var menu = Object.FindObjectOfType<MainMenuUI>();
            UiTemplates.CacheFrom(menu); // [CHANGED] remember Options + New Game prefabs for later (also in-game)
            if (menu == null) { Main.Log.Warn("MenuButtons: MainMenuUI not found."); return; }

            var container = menu.standardModePanel != null ? menu.standardModePanel.transform : null;
            var template = container != null ? container.Find(OptionsButtonName) : null;
            if (template == null) { Main.Log.Warn("MenuButtons: main menu OptionsButton not found."); return; }
            if (container.Find(ButtonName) != null) return; // already added

            var anchor = container.Find(ModsButtonName) ?? template;
            var button = CloneButton(template, container, anchor.GetSiblingIndex() + 1);
            button.onClick.AddListener(() => OpenFromMainMenu(menu));
            Main.Log.Debug("Slimecow button added to the main menu.");
        }

        private static Button CloneButton(Transform template, Transform parent, int siblingIndex)
        {
            var clone = Object.Instantiate(template.gameObject, parent, false);
            clone.name = ButtonName;
            clone.transform.SetSiblingIndex(siblingIndex);

            foreach (var xlate in clone.GetComponentsInChildren<XlateText>(true)) Object.DestroyImmediate(xlate);
            var text = clone.GetComponentInChildren<TMP_Text>(true);
            if (text != null) text.text = ButtonLabel;

            var button = clone.GetComponent<Button>();
            button.onClick = new Button.ButtonClickedEvent(); // drop the Options button's persistent listeners
            return button;
        }

        // Same as MainMenuUI.InstantiateAndWaitForDestroy: hide the menu while the window is open.
        private static void OpenFromMainMenu(MainMenuUI menu)
        {
            var window = SettingsWindow.Create();
            if (window == null) return;
            menu.gameObject.SetActive(false);
            window.onDestroy += () => { if (menu != null) menu.gameObject.SetActive(true); };
        }

        /// <summary>Hosts coroutines for static code.</summary>
        private sealed class Runner : MonoBehaviour { }
    }
}
