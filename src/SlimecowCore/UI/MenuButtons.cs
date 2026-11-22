using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SlimecowCore.UI
{
    // [CHANGED] Main menu changes (Mistress, ahead of the full main menu remake):
    // - a "Settings" button (our unified settings window) in place of the game's Options button, which is hidden
    //   (vanilla Options stays reachable from Settings → Game settings → General);
    // - the language selector moved out of the button column to the bottom-left corner, its bottom level with Quit's;
    // - About and Manage DLC hidden (opened from Settings → General); optional: hide the SR2 announcement and links.
    // [SOURCE] Clones the game's own OptionsButton, as SRML does for its Mods button (UI dump: ModsButton is an
    //          Options clone). Opening mirrors MainMenuUI.InstantiateAndWaitForDestroy (hide menu, show again on close).
    //          Menu object names from the UI dump.
    // [PERFORMANCE] Runs once per main-menu load (one frame later, so SRML's Mods button exists). Nothing per frame.

    /// <summary>Injects Slimecow entry buttons into the game's menus. Call <see cref="Init"/> once from PreLoad.</summary>
    public static class MenuButtons
    {
        private const string MainMenuScene = "MainMenu";
        private const string ButtonName = "SlimecowSettingsButton";
        private const string ButtonLabel = "Settings";
        private const string OptionsButtonName = "OptionsButton";
        private const string QuitButtonName = "QuitButton";
        private const string LanguageRowName = "LanguageRow";
        private const string AboutButtonName = "AboutButton";        // opened from Settings → General instead
        private const string DlcButtonName = "Manage DLC Button";    // opened from Settings → General instead
        private const string AdvertName = "MessageOfTheDay";         // the SR2 "Available Now!" box
        private const string LinksName = "ContactPanel";             // forum + support links
        private const float LanguageLeftMargin = 40f; // from the screen's left edge (canvas pixels)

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
            // [CHANGED] Live: re-apply when the toggles change (no-op while no main menu exists).
            ModSettings.HideSr2Advert.Changed += _ => ApplyOptionalParts();
            ModSettings.HideMenuLinks.Changed += _ => ApplyOptionalParts();
        }

        private static MainMenuUI _menu; // the current main menu (null / destroyed outside it)

        // [CHANGED] Shows / hides the SR2 announcement and the links per the settings (Mistress).
        private static void ApplyOptionalParts()
        {
            if (_menu == null) return;
            SetChildActive(_menu.transform, AdvertName, !ModSettings.HideSr2Advert.Value);
            SetChildActive(_menu.transform, LinksName, !ModSettings.HideMenuLinks.Value);
        }

        private static void SetChildActive(Transform parent, string name, bool active)
        {
            var child = parent.Find(name);
            if (child != null) child.gameObject.SetActive(active);
            else Main.Log.Warn($"MenuButtons: main menu part '{name}' not found.");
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

            // [CHANGED] Our Settings button takes the Options button's place; Options is hidden.
            var button = CloneButton(template, container, template.GetSiblingIndex());
            button.onClick.AddListener(() => OpenFromMainMenu(menu));
            template.gameObject.SetActive(false);
            Main.Log.Debug("Settings button added to the main menu (vanilla Options hidden).");

            // [CHANGED] About and Manage DLC open from Settings → General now (Mistress). MainMenuUI.Start sets the DLC
            // button's visibility; it has already run (we inject a frame after load).
            SetChildActive(container, AboutButtonName, false);
            SetChildActive(container, DlcButtonName, false);

            MoveLanguageToCorner(menu, container);
            _menu = menu;
            ApplyOptionalParts();
        }

        // [CHANGED] Language selector: out of the button column, bottom-left, bottom edge level with Quit's.
        private static void MoveLanguageToCorner(MainMenuUI menu, Transform column)
        {
            var language = column.Find(LanguageRowName) as RectTransform;
            var quit = column.Find(QuitButtonName) as RectTransform;
            var canvas = menu.transform as RectTransform;
            if (language == null || quit == null || canvas == null)
            {
                Main.Log.Warn("MenuButtons: language row or Quit button not found; language selector left in place.");
                return;
            }

            language.SetParent(canvas, false); // first, so the column re-lays out without it
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)column);
            var corners = new Vector3[4];
            quit.GetWorldCorners(corners); // [0] = bottom-left
            float quitBottom = canvas.InverseTransformPoint(corners[0]).y - canvas.rect.yMin;

            language.anchorMin = language.anchorMax = Vector2.zero;
            language.pivot = Vector2.zero;
            language.anchoredPosition = new Vector2(LanguageLeftMargin, quitBottom);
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
        internal static void OpenFromMainMenu(MainMenuUI menu)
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
