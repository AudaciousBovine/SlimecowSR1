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
    // - the version text tucked into the bottom-right corner (game version at the bottom, SRML's above);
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
        private const string LoadButtonName = "LoadGameButton"; // [CHANGED] opens the Save Manager
        private const string NewGameButtonName = "NewGameButton"; // [CHANGED] opens our New Game
        private const string LanguageRowName = "LanguageRow";
        private const string AboutButtonName = "AboutButton";        // opened from Settings → General instead
        private const string DlcButtonName = "Manage DLC Button";    // opened from Settings → General instead
        private const string AdvertName = "MessageOfTheDay";         // the SR2 "Available Now!" box
        private const string LinksName = "ContactPanel";             // forum + support links
        private const string TitleCanvasName = "TitleUI";             // [CHANGED] holds the logo + version text
        private const string WatermarkName = "Watermark";             // the version text
        private const string TitleImageName = "TitleImage";           // [CHANGED] the logo (sprite logoTitle)
        private const float VersionMargin = 8f; // [CHANGED] version text: from the right and bottom edges

        private static bool _initialized;
        private static Runner _runner;
        private static MenuPlacement _columnPlacement; // [CHANGED] created in Init (needs ModSettings, i.e. Main.Log)

        public static void Init()
        {
            if (_initialized) return;
            _initialized = true;

            var go = new GameObject("Slimecow UI Runner");
            Object.DontDestroyOnLoad(go);
            _runner = go.AddComponent<Runner>();

            SceneManager.sceneLoaded += OnSceneLoaded; // lives for the whole session, so no unregister needed
            LanguageCorner.Init(); // [CHANGED] shared language selector in all menus (Mistress)
            MenuScene.Init();      // [CHANGED] Menu Background setting (live)
            _columnPlacement = new MenuPlacement(ModSettings.MenuButtonsPlacement); // [CHANGED] movable column
            // [CHANGED] Button motion (Mistress): switch follows the setting; the main menu intro starts with the cover's fade.
            Kit.KitMotion.Enabled = ModSettings.MenuAnimations.Value;
            ModSettings.MenuAnimations.Changed += on => Kit.KitMotion.Enabled = on;
            MenuCover.Fading += PlayMainMenuIntro;
            // [CHANGED] Live: re-apply when the toggles change (no-op while no main menu exists).
            ModSettings.HideSr2Advert.Changed += _ => ApplyOptionalParts();
            ModSettings.HideMenuLinks.Changed += _ => ApplyOptionalParts();
            ModSettings.BubbleMenuButtons.Changed += _ => ApplyOptionalParts(); // [CHANGED]
            ModSettings.Title.Changed += _ => ApplyOptionalParts();             // [CHANGED]
        }

        private static MainMenuUI _menu; // the current main menu (null / destroyed outside it)

        // [CHANGED] Shows / hides the SR2 announcement and the links per the settings (Mistress).
        private static void ApplyOptionalParts()
        {
            MainMenuStyle.Apply(null, LanguageCorner.Dropdown); // [CHANGED] the shared selector (exists in game too)
            if (_pauseColumn != null) MainMenuStyle.Apply(_pauseColumn, null); // [CHANGED] pause menu buttons
            if (_menu == null) return;
            SetChildActive(_menu.transform, AdvertName, !ModSettings.HideSr2Advert.Value);
            SetChildActive(_menu.transform, LinksName, !ModSettings.HideMenuLinks.Value);
            var column = _menu.standardModePanel != null ? _menu.standardModePanel.transform : null;
            MainMenuStyle.Apply(column, null); // [CHANGED]
            ApplyTitle(); // [CHANGED]
        }

        // [CHANGED] Slimecow logo (Mistress). The original sprite and placement are saved per menu load and restored
        // before each apply, so toggling is clean. [SOURCE] UI dump: TitleUI/TitleImage (logoTitle 2000×764).
        // [PERFORMANCE] One sprite swap per menu load / toggle; the texture (≈8 MB) is decoded once and cached.
        /// <summary>Title setting choices: "" = the game's logo, else a <see cref="UiSprites"/> name.</summary>
        internal static readonly string[] TitleNames = { "", UiSprites.TitleLogo, UiSprites.TitleReslimed };
        internal static readonly string[] TitleLabels = { "Slime Rancher", "Slimecow", "ReSlimed" };

        private static Image _title;
        private static Sprite _titleOriginal;
        private static Vector2 _titleSize, _titlePosition;
        private static bool _titlePreserveAspect;

        private static void CaptureTitle(Scene scene) // [CHANGED] at scene load, before the first frame
        {
            var rt = FindInSceneRoots(scene, TitleCanvasName, TitleImageName);
            _title = rt != null ? rt.GetComponent<Image>() : null;
            if (_title == null) { Main.Log.Warn("MenuButtons: title image not found; logo left as is."); return; }
            _titleOriginal = _title.sprite;
            _titleSize = rt.sizeDelta;
            _titlePosition = rt.anchoredPosition;
            _titlePreserveAspect = _title.preserveAspect;
        }

        private static void ApplyTitle()
        {
            if (_title == null) return; // not found, or the menu is gone
            var rt = _title.rectTransform;
            rt.sizeDelta = _titleSize;
            rt.anchoredPosition = _titlePosition;
            _title.sprite = _titleOriginal;
            _title.preserveAspect = _titlePreserveAspect;
            string choice = ModSettings.Title.Value;
            if (string.IsNullOrEmpty(choice) || _titleOriginal == null) return; // "" = the game's own title

            var ours = UiSprites.Get(choice);
            if (ours == null) return; // logged by UiSprites
            FitBelowOriginalTop(rt, _titleOriginal, ours);
            _title.sprite = ours;
            _title.preserveAspect = false; // the box now has our art's exact shape
        }

        // Our logo is drawn as wide as the original was drawn, with the same top edge and centre; it is taller, so it
        // extends further down (Mistress: same width, longer).
        private static void FitBelowOriginalTop(RectTransform rt, Sprite original, Sprite ours)
        {
            var box = rt.rect;
            float drawnW = box.width, drawnH = box.height;
            if (_titlePreserveAspect) // the original is fitted inside its box, centred
            {
                float scale = Mathf.Min(box.width / original.rect.width, box.height / original.rect.height);
                drawnW = original.rect.width * scale;
                drawnH = original.rect.height * scale;
            }
            float top = box.center.y + drawnH / 2f;
            float centreX = box.center.x;

            rt.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, drawnW);
            rt.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, drawnW * ours.rect.height / ours.rect.width);
            var now = rt.rect; // same pivot, new size
            var shift = new Vector2(centreX - now.center.x, top - now.yMax);
            rt.anchoredPosition += Vector2.Scale(shift, rt.localScale);
        }

        private static void SetChildActive(Transform parent, string name, bool active)
        {
            var child = parent.Find(name);
            if (child != null) child.gameObject.SetActive(active);
            else Main.Log.Warn($"MenuButtons: main menu part '{name}' not found.");
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == MainMenuScene)
            {
                MenuScene.Apply(scene); // [CHANGED] the 3D scene (character, background image): first, the cover uses it
                CoverMainMenu(scene); // [CHANGED] no vanilla flash before our changes
                _runner.StartCoroutine(InjectMainMenuNextFrame());
            }
            else _runner.StartCoroutine(InjectPauseMenuNextFrame()); // [CHANGED] pause UI is hidden until paused: no flash
        }

        // [CHANGED] Mistress: the vanilla menu showed for a moment, then our changes popped in. Now the loading image
        // covers it until they're in (MenuCover). The logo is swapped here already (before the first frame) and its
        // canvas is lifted above the cover; the version text waits under the cover (it is moved on injection).
        private static void CoverMainMenu(Scene scene)
        {
            Canvas titleCanvas = null;
            GameObject watermark = null;
            try
            {
                CaptureTitle(scene);
                ApplyTitle();
                foreach (var root in scene.GetRootGameObjects())
                    if (root.name == TitleCanvasName) titleCanvas = root.GetComponent<Canvas>();
                var mark = titleCanvas != null ? titleCanvas.transform.Find(WatermarkName) : null;
                if (mark != null) watermark = mark.gameObject;
            }
            catch (System.Exception e) { Main.Log.Error("MenuButtons: preparing the title failed: " + e); }
            MenuCover.Show(titleCanvas, watermark, MenuScene.CurrentImage); // [CHANGED] same picture as the background
        }

        // ---- Pause menu ([CHANGED] Mistress: same look as the main menu, Settings in place of Options) -------------
        // [SOURCE] UI dump: HUD Root/PauseMenu/PauseUI/Buttons; PauseMenu decompile (WaitFor: hides the pause menu
        //          until a BaseUI window closes; SettingsWindow is a BaseUI).
        // [PERFORMANCE] Once per game scene load (skipped when already done). Nothing per frame.

        private const string PauseColumnName = "Buttons";
        private const string PauseReportName = "BugReportButton";     // hidden (Mistress)
        private const string PauseScreenshotName = "ScreenshotButton"; // hidden (Mistress); the key still works
        private const string QuitDesktopName = "SlimecowQuitDesktopButton";
        private const string QuitDesktopLabel = "Quit To Desktop";
        private const string QuitMenuLabel = "Quit To Menu"; // the game's Save & Quit, renamed

        // Same as the game's Save & Quit (PauseMenu.Quit), then closes the game instead of loading the main menu.
        private static void QuitToDesktop()
        {
            try
            {
                if (!SRSingleton<GameContext>.Instance.AutoSaveDirector.SaveAllNow()) return; // save failed: stay
                SRSingleton<SceneContext>.Instance.OnSessionEnded();
            }
            catch (System.Exception e) { Main.Log.Error("MenuButtons: saving before quitting failed: " + e); return; }
            Application.Quit();
        }
        private static Transform _pauseColumn; // the pause menu's button column (null / destroyed outside a game)

        private static IEnumerator InjectPauseMenuNextFrame()
        {
            yield return null; // the game scene's objects have woken up
            try { InjectPauseMenu(); }
            catch (System.Exception e) { Main.Log.Error("MenuButtons: pause menu injection failed: " + e); }
        }

        private static void InjectPauseMenu()
        {
            var pause = SRSingleton<PauseMenu>.Instance;
            if (pause == null || pause.pauseUI == null) return; // not a game scene (or not loaded yet)
            var column = pause.pauseUI.transform.Find(PauseColumnName);
            var template = column != null ? column.Find(OptionsButtonName) : null;
            if (template == null) { Main.Log.Warn("MenuButtons: pause menu OptionsButton not found."); return; }
            if (column.Find(ButtonName) != null) return; // already added

            var button = CloneButton(template, column, template.GetSiblingIndex());
            button.onClick.AddListener(() => OpenFromPauseMenu(pause));
            template.gameObject.SetActive(false);

            // [CHANGED] Fewer buttons, clearer quit choices (Mistress).
            SetChildActive(column, PauseReportName, false);
            SetChildActive(column, PauseScreenshotName, false);
            // [CHANGED] Achievements live in the Slimecow Slimepedia now (Mistress); PauseMenu.Awake only shows it once.
            if (pause.achievementsButton != null) pause.achievementsButton.gameObject.SetActive(false);
            // [CHANGED] Not needed: the Slimepedia has its own key (Mistress). It also opened the game's own window directly.
            if (pause.pediaButton != null) pause.pediaButton.gameObject.SetActive(false);
            var quit = column.Find(QuitButtonName);
            if (quit != null)
            {
                var desktop = CloneButton(quit, column, quit.GetSiblingIndex() + 1, QuitDesktopName, QuitDesktopLabel);
                desktop.onClick.AddListener(QuitToDesktop);
                SetFixedLabel(quit, QuitMenuLabel); // after cloning, so the clone's text isn't "Quit To Menu" first
            }
            else Main.Log.Warn("MenuButtons: pause menu QuitButton not found; quit buttons left as they are.");
            _pauseColumn = column;
            AddMotion(column, playOnEnable: true); // [CHANGED] bounce + intro each time the game is paused
            Main.Log.Debug("Settings button added to the pause menu (vanilla Options hidden).");
            ApplyOptionalParts();
        }

        /// <summary>
        /// Opens Settings from the pause menu. [CHANGED] The pause menu stays visible behind it (Mistress); its input is
        /// off meanwhile (see KeepBehind).
        /// </summary>
        internal static void OpenFromPauseMenu(PauseMenu pause)
        {
            var window = SettingsWindow.Create();
            if (window == null || pause == null) return;
            if (pause.pauseUI != null) KeepBehind(pause.pauseUI, pause, window);
            else pause.WaitFor(window.gameObject); // fallback: the game's way (hides it)
        }

        private static IEnumerator InjectMainMenuNextFrame()
        {
            yield return null; // let SRML add its Mods button first, so ours goes after it
            try { InjectMainMenu(); }
            catch (System.Exception e) { Main.Log.Error("MenuButtons: main menu injection failed: " + e); }
            MenuCover.Hide(); // [CHANGED] always, even if the injection failed (fail soft)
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
            HookSaveButtons(menu, container); // [CHANGED] Load + New Game open ours
            ContinuePreview.Attach(menu);     // [CHANGED] Continue shows its save card as a tooltip (Mistress)

            MoveLanguageToCorner(menu, container);
            MoveVersionToCorner(menu);
            _menu = menu;
            ApplyOptionalParts();
            // [CHANGED] Settings pre-build waits until the menu intro has played (it took frames from the cascade).
            _runner.StartCoroutine(PrewarmSettingsLater());
            _mainStagger = AddMotion(container, playOnEnable: false); // [CHANGED] intro played by the cover's fade
        }

        // ---- Motion ([CHANGED] Mistress: button feel) ---------------------------------------------------------------
        private static Kit.KitStagger _mainStagger; // the main menu column's intro (null / destroyed outside it)
        private const float SettingsPrewarmDelay = 1.5f; // [CHANGED] seconds after the menu shows: after its intro

        // [CHANGED] Pre-builds the Settings window once the main menu intro has played (no-op when already built;
        // opening Settings earlier just builds it then).
        private static IEnumerator PrewarmSettingsLater()
        {
            yield return new WaitForSecondsRealtime(SettingsPrewarmDelay);
            SettingsContent.Prewarm();
        }

        // Bounce on every button of a column, plus a staggered intro for the column. Fail soft.
        private static Kit.KitStagger AddMotion(Transform column, bool playOnEnable)
        {
            try
            {
                foreach (Transform child in column)
                    if (child.GetComponent<Button>() != null) Kit.KitBounce.AddTo(child.gameObject);
                var stagger = Kit.KitStagger.AddTo(column.gameObject);
                stagger.PlayOnEnable = playOnEnable;
                return stagger;
            }
            catch (System.Exception e) { Main.Log.Error("MenuButtons: adding button motion failed: " + e); return null; }
        }

        // The cover starts fading: the buttons wait (invisible) until it has gone, then cascade in like the pause menu's,
        // then the language selector. [CHANGED] Mistress: starting with the fade hid most of the cascade behind the cover.
        private static void PlayMainMenuIntro()
        {
            if (_mainStagger == null) return;
            _mainStagger.StartDelay = MenuCover.FadeSeconds;
            _mainStagger.Play();
            LanguageCorner.PlayIntro(MenuCover.FadeSeconds);
        }

        // [CHANGED] Language selector: out of the button column (so it re-lays out), then handed to LanguageCorner.
        // The column and the selector are placed by their Core settings (MenuPlacement, Mistress).
        private static void MoveLanguageToCorner(MainMenuUI menu, Transform column)
        {
            var language = column.Find(LanguageRowName) as RectTransform;
            var quit = column.Find(QuitButtonName) as RectTransform;
            var canvas = menu.transform as RectTransform;
            if (language != null && canvas != null)
            {
                language.SetParent(canvas, false); // first, so the column re-lays out without it
                LanguageCorner.TakeOver(language, menu.GetComponent<Canvas>());
            }
            else Main.Log.Warn("MenuButtons: language row not found; language selector left in place.");
            PlaceColumn((RectTransform)column, quit);
        }

        // [CHANGED] The column's placement setting; the space under Quit is inset so Quit itself sits on the margin.
        private static void PlaceColumn(RectTransform column, RectTransform quit)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(column);
            float inset = quit != null ? BottomIn(quit, column) : 0f;
            _columnPlacement.Attach(column, inset);
        }

        private static readonly Vector3[] Corners = new Vector3[4]; // reused

        // An item's bottom edge, measured up from the bottom of another rect (in that rect's local units).
        private static float BottomIn(RectTransform item, RectTransform space)
        {
            item.GetWorldCorners(Corners); // [0] = bottom-left
            return space.InverseTransformPoint(Corners[0]).y - space.rect.yMin;
        }

        // [CHANGED] Version text (one TMP text on the TitleUI canvas, "Slime Rancher v…\nSRML v…") to the bottom-right
        // corner, lines reversed so the game's version is at the bottom with SRML's above it (Mistress).
        // Its XlateText is removed so the game doesn't rewrite it in the original order (the text is version numbers;
        // only "v" would be translated). [SOURCE] UI dump: TitleUI/Watermark, key l.version_watermark.
        private static void MoveVersionToCorner(MainMenuUI menu)
        {
            var watermark = FindInSceneRoots(menu.gameObject.scene, TitleCanvasName, WatermarkName);
            var text = watermark != null ? watermark.GetComponent<TMP_Text>() : null;
            if (text == null) { Main.Log.Warn("MenuButtons: version text not found; left in place."); return; }

            var xlate = watermark.GetComponent<XlateText>();
            if (xlate != null) Object.DestroyImmediate(xlate);
            var lines = text.text.Split('\n');
            System.Array.Reverse(lines);
            text.text = string.Join("\n", lines);
            text.alignment = TextAlignmentOptions.BottomRight;

            // [CHANGED] Tucked into the corner with a small margin (Mistress), not level with Quit.
            watermark.anchorMin = watermark.anchorMax = watermark.pivot = new Vector2(1f, 0f);
            watermark.anchoredPosition = new Vector2(-VersionMargin, VersionMargin);
        }

        private static RectTransform FindInSceneRoots(Scene scene, string rootName, string childName)
        {
            foreach (var root in scene.GetRootGameObjects())
                if (root.name == rootName) return root.transform.Find(childName) as RectTransform;
            return null;
        }

        // [CHANGED] Name / label parameters (also used for Quit To Desktop).
        private static Button CloneButton(Transform template, Transform parent, int siblingIndex,
                                          string name = ButtonName, string label = ButtonLabel)
        {
            var clone = Object.Instantiate(template.gameObject, parent, false);
            clone.name = name;
            clone.transform.SetSiblingIndex(siblingIndex);
            SetFixedLabel(clone.transform, label);

            var button = clone.GetComponent<Button>();
            button.onClick = new Button.ButtonClickedEvent(); // drop the template's persistent listeners
            return button;
        }

        // A button's text without the game's translation (which would rewrite it). English until Slimecow's own
        // translations exist.
        private static void SetFixedLabel(Transform button, string label)
        {
            foreach (var xlate in button.GetComponentsInChildren<XlateText>(true)) Object.DestroyImmediate(xlate);
            var text = button.GetComponentInChildren<TMP_Text>(true);
            if (text != null) text.text = label;
        }

        // Opens Settings over the main menu (which stays visible behind it).
        internal static void OpenFromMainMenu(MainMenuUI menu) => WaitOnMainMenu(menu, SettingsWindow.Create());

        // [CHANGED] Shared by Settings and the Save Manager. The menu stays visible behind the window (Mistress; it was
        // hidden like the game's InstantiateAndWaitForDestroy) and only ignores clicks until the window is destroyed.
        private static void WaitOnMainMenu(MainMenuUI menu, BaseUI window)
        {
            if (window == null || menu == null) return;
            KeepBehind(menu.gameObject, null, window);
            // [CHANGED] The game re-checks Continue only when the menu is switched on, which no longer happens: do it
            // here (a save may have been deleted or added), and rebuild Continue's save card.
            window.onDestroy += () =>
            {
                if (menu == null) return;
                try { menu.MaybeShowContinue(); }
                catch (System.Exception e) { Main.Log.Error("MenuButtons: refreshing Continue failed: " + e); }
                ContinuePreview.Refresh();
            };
        }

        // [CHANGED] A menu stays visible behind one of our windows (main menu and pause menu, Mistress):
        // - clicks are blocked with CanvasGroup.blocksRaycasts only (never "interactable": it greys the buttons and got
        //   them stuck once);
        // - inputHandler (the PauseMenu, whose Update unpauses on Esc / menu) is disabled meanwhile, so Esc only closes
        //   our window;
        // - the selection before opening is restored on close (keyboard users land where they were).
        // [SOURCE] PauseMenu decompile (Update: menu / cancel → UnPauseGame; WaitFor hid the whole object instead).
        // [PERFORMANCE] Once per open / close.
        private static void KeepBehind(GameObject behind, Behaviour inputHandler, BaseUI window)
        {
            var group = behind.GetComponent<CanvasGroup>();
            if (group == null) group = behind.AddComponent<CanvasGroup>();
            bool blocked = group.blocksRaycasts;
            group.blocksRaycasts = false;
            if (inputHandler != null) inputHandler.enabled = false;
            var events = UnityEngine.EventSystems.EventSystem.current;
            var selected = events != null ? events.currentSelectedGameObject : null;

            window.onDestroy += () =>
            {
                if (group != null) group.blocksRaycasts = blocked;
                if (inputHandler != null) inputHandler.enabled = true;
                var now = UnityEngine.EventSystems.EventSystem.current;
                if (now != null && selected != null && selected.activeInHierarchy) now.SetSelectedGameObject(selected);
            };
        }

        // [CHANGED] Load opens the Save Manager and New Game our New Game window, instead of the game's (Mistress).
        private static void HookSaveButtons(MainMenuUI menu, Transform column)
        {
            Redirect(menu, column, LoadButtonName, "Save Manager", () => SaveManager.Create());
            Redirect(menu, column, NewGameButtonName, "New Game", () => SaveSetupWindow.CreateNew());
        }

        // A main menu button opens our window instead of the game's (its persistent listener is dropped).
        private static void Redirect(MainMenuUI menu, Transform column, string buttonName, string what, System.Func<BaseUI> open)
        {
            var found = column.Find(buttonName);
            var button = found != null ? found.GetComponent<Button>() : null;
            if (button == null) { Main.Log.Warn($"MenuButtons: '{buttonName}' not found; the game's {what} stays."); return; }
            button.onClick = new Button.ButtonClickedEvent();
            button.onClick.AddListener(() =>
            {
                try { WaitOnMainMenu(menu, open()); }
                catch (System.Exception e) { Main.Log.Error($"MenuButtons: opening {what} failed: {e}"); }
            });
        }

        /// <summary>Hosts coroutines for static code.</summary>
        private sealed class Runner : MonoBehaviour { }
    }
}
