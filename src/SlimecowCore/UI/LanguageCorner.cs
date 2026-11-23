using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SlimecowCore.UI
{
    // [CHANGED] One language selector for every menu (Mistress): the main menu and everything opened from it (Load
    // Game, New Game, Settings), and in game the pause menu and its windows. It sits in the bottom-left corner of its
    // own canvas that survives scene changes, above the menus. Built once from the main menu's own language dropdown
    // (a clone: the game's code-added listeners aren't copied, so only ours runs); the original is hidden.
    // Styled with the other main menu controls (MainMenuStyle, "Main Menu Buttons").
    // [SOURCE] MainMenuUI.SetupLanguages (options "l.lang_<code>", SetCulture + SaveProfile); PauseMenu decompile
    //          (PauseGame / UnPauseGame toggle pauseUI; sub-windows hide the PauseMenu object, not pauseUI).
    // [PERFORMANCE] Built once per session. Shown / hidden on scene loads and when the pause UI turns on / off (a
    //          watcher component on it). Nothing per frame.

    /// <summary>The shared language selector shown in all menus. Call <see cref="Init"/> once.</summary>
    internal static class LanguageCorner
    {
        private const string RootName = "Slimecow Language Corner";
        private const string MainMenuScene = "MainMenu";
        private const string LangKeyPrefix = "l.lang_";
        private const int SortingOrder = 500; // above the game's menus and our settings window; popups go higher

        private static GameObject _root;    // always active (hosts coroutines)
        private static GameObject _content; // the selector; shown / hidden
        private static Host _host;
        private static TMP_Dropdown _dropdown;
        private static MessageDirector.Lang[] _langs;
        private static bool _inMainMenu;
        private static bool _paused;

        /// <summary>The shared dropdown, or null before the first main menu.</summary>
        internal static TMP_Dropdown Dropdown => _dropdown;

        private const float IntroDelay = 0.2f; // [CHANGED] after the button column's intro has mostly run
        private static Kit.KitStagger _stagger;

        /// <summary>[CHANGED] Replays the selector's intro (the main menu's, when the loading cover fades).</summary>
        internal static void PlayIntro(float extraDelay = 0f) // [CHANGED] extraDelay: e.g. wait for the menu cover's fade
        {
            if (_stagger == null || _content == null || !_content.activeInHierarchy) return;
            _stagger.StartDelay = IntroDelay + extraDelay;
            _stagger.Play();
            _stagger.StartDelay = IntroDelay; // back to normal for the pause menu
        }

        private static MenuPlacement _placement; // [CHANGED] Core settings "Language Selector" (Mistress), all menus

        internal static void Init()
        {
            SceneManager.sceneLoaded += OnSceneLoaded; // whole session, no unregister needed
            _placement = new MenuPlacement(ModSettings.LanguagePlacement);
        }

        /// <summary>
        /// Main menu set up: builds the shared selector from the game's <paramref name="row"/> (first time only),
        /// hides the original, and places ours per its placement settings (default: bottom-left corner).
        /// </summary>
        internal static void TakeOver(RectTransform row, Canvas menuCanvas)
        {
            if (row == null) return;
            row.gameObject.SetActive(false);
            if (_root == null && !Build(row, menuCanvas)) return;

            _placement.Attach((RectTransform)_content.transform); // [CHANGED] movable (was fixed bottom-left)
            ShowCurrentLanguage();
            UpdateVisible();
        }

        private static bool Build(RectTransform row, Canvas menuCanvas)
        {
            var dropdown = row.GetComponentInChildren<TMP_Dropdown>(true);
            if (dropdown == null) { Main.Log.Warn("LanguageCorner: the game's language dropdown not found."); return false; }

            _root = new GameObject(RootName);
            UnityEngine.Object.DontDestroyOnLoad(_root);
            _host = _root.AddComponent<Host>();
            var canvas = _root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = SortingOrder;
            CopyScaler(menuCanvas, _root.AddComponent<CanvasScaler>());
            _root.AddComponent<GraphicRaycaster>();

            var clone = UnityEngine.Object.Instantiate(row.gameObject, _root.transform, false);
            clone.name = row.name;
            clone.SetActive(true);
            _content = clone;
            _dropdown = clone.GetComponentInChildren<TMP_Dropdown>(true);
            FillOptions(_dropdown);
            _dropdown.onValueChanged.AddListener(OnPicked);
            // [CHANGED] Bounce + intro like the menu buttons (Mistress), just after them; plays whenever it is shown.
            Kit.KitBounce.AddTo(_dropdown.gameObject);
            _stagger = Kit.KitStagger.AddTo(clone);
            _stagger.StartDelay = IntroDelay;
            Main.Log.Debug("LanguageCorner: shared language selector built.");
            return true;
        }

        // Same scaling as the menus, so the clone keeps its size.
        private static void CopyScaler(Canvas from, CanvasScaler to)
        {
            var src = from != null ? from.GetComponent<CanvasScaler>() : null;
            if (src == null) return;
            to.uiScaleMode = src.uiScaleMode;
            to.referenceResolution = src.referenceResolution;
            to.screenMatchMode = src.screenMatchMode;
            to.matchWidthOrHeight = src.matchWidthOrHeight;
        }

        private static void FillOptions(TMP_Dropdown dropdown)
        {
            _langs = (MessageDirector.Lang[])Enum.GetValues(typeof(MessageDirector.Lang));
            dropdown.options.Clear();
            foreach (var lang in _langs)
            {
                string code = lang.ToString().ToLowerInvariant();
                dropdown.options.Add(new TMP_Dropdown.OptionData(Settings.GameText.Get(LangKeyPrefix + code, lang.ToString())));
            }
        }

        // Vanilla's match: the enum name is the culture's two-letter code.
        private static void ShowCurrentLanguage()
        {
            if (_dropdown == null) return;
            string code = SRSingleton<GameContext>.Instance.MessageDirector.GetCulture().TwoLetterISOLanguageName;
            int index = Array.FindIndex(_langs, l => l.ToString().ToLowerInvariant() == code);
            if (index >= 0) _dropdown.SetValueWithoutNotify(index);
            _dropdown.RefreshShownValue();
        }

        private static void OnPicked(int index)
        {
            if (index < 0 || index >= _langs.Length) return;
            try
            {
                var game = SRSingleton<GameContext>.Instance;
                game.MessageDirector.SetCulture(_langs[index]);
                game.AutoSaveDirector.SaveProfile(); // as the game's own selector does
                SettingsContent.Prewarm(); // [CHANGED] the cached settings labels are in the old language: rebuild now
            }
            catch (Exception e) { Main.Log.Error("LanguageCorner: changing the language failed: " + e); }
        }

        // ---- Visibility -------------------------------------------------------------------------------------------

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Single) _inMainMenu = scene.name == MainMenuScene;
            if (!_inMainMenu) _paused = false;
            UpdateVisible();
            if (!_inMainMenu && _host != null) _host.StartCoroutine(WatchPauseNextFrame());
        }

        // The pause menu exists once the game scene's objects have woken up.
        private static IEnumerator WatchPauseNextFrame()
        {
            yield return null;
            var pause = SRSingleton<PauseMenu>.Instance;
            var ui = pause != null ? pause.pauseUI : null;
            if (ui != null && ui.GetComponent<PauseWatcher>() == null) ui.AddComponent<PauseWatcher>();
        }

        // Called by the watcher. Re-checked a frame later: the pause UI's own on / off state is what counts (it stays
        // on while a pause window like the Slimepedia hides the pause menu).
        private static void PauseUiChanged(GameObject pauseUi)
        {
            if (_host == null) return;
            _host.StartCoroutine(RecheckPause(pauseUi));
        }

        private static IEnumerator RecheckPause(GameObject pauseUi)
        {
            yield return null;
            _paused = pauseUi != null && pauseUi.activeSelf;
            UpdateVisible();
        }

        private static void UpdateVisible()
        {
            if (_content == null) return;
            bool show = _inMainMenu || _paused;
            if (show && !_content.activeSelf) ShowCurrentLanguage();
            _content.SetActive(show);
        }

        /// <summary>Hosts coroutines (lives on the corner's root).</summary>
        private sealed class Host : MonoBehaviour { }

        /// <summary>On the game's pause UI: reports it turning on / off.</summary>
        private sealed class PauseWatcher : MonoBehaviour
        {
            private void OnEnable() => PauseUiChanged(gameObject);
            private void OnDisable() => PauseUiChanged(gameObject);
            private void OnDestroy()
            {
                _paused = false; // game scene unloaded (e.g. quit to menu)
                UpdateVisible();
            }
        }
    }
}
