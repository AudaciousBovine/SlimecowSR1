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
        private const string LanguageRowName = "LanguageRow";
        private const string AboutButtonName = "AboutButton";        // opened from Settings → General instead
        private const string DlcButtonName = "Manage DLC Button";    // opened from Settings → General instead
        private const string AdvertName = "MessageOfTheDay";         // the SR2 "Available Now!" box
        private const string LinksName = "ContactPanel";             // forum + support links
        private const string TitleCanvasName = "TitleUI";             // [CHANGED] holds the logo + version text
        private const string WatermarkName = "Watermark";             // the version text
        private const string TitleImageName = "TitleImage";           // [CHANGED] the logo (sprite logoTitle)
        private const float CornerMargin = 40f; // [CHANGED] from the screen's left / right edge (canvas pixels)
        private const float VersionMargin = 8f; // [CHANGED] version text: from the right and bottom edges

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
            ModSettings.BubbleMenuButtons.Changed += _ => ApplyOptionalParts(); // [CHANGED]
            ModSettings.Title.Changed += _ => ApplyOptionalParts();             // [CHANGED]
        }

        private static MainMenuUI _menu; // the current main menu (null / destroyed outside it)

        // [CHANGED] Shows / hides the SR2 announcement and the links per the settings (Mistress).
        private static void ApplyOptionalParts()
        {
            if (_menu == null) return;
            SetChildActive(_menu.transform, AdvertName, !ModSettings.HideSr2Advert.Value);
            SetChildActive(_menu.transform, LinksName, !ModSettings.HideMenuLinks.Value);
            var column = _menu.standardModePanel != null ? _menu.standardModePanel.transform : null;
            MainMenuStyle.Apply(column, LanguageDropdown(column)); // [CHANGED]
            ApplyTitle(); // [CHANGED]
        }

        // [CHANGED] Slimecow logo (Mistress). The original sprite and placement are saved per menu load and restored
        // before each apply, so toggling is clean. [SOURCE] UI dump: TitleUI/TitleImage (logoTitle 2000×764).
        // [PERFORMANCE] One sprite swap per menu load / toggle; the texture (≈8 MB) is decoded once and cached.
        /// <summary>Title setting choices: "" = the game's logo, else a <see cref="UiSprites"/> name.</summary>
        internal static readonly string[] TitleNames = { "", UiSprites.TitleLogo };
        internal static readonly string[] TitleLabels = { "Slime Rancher", "Slimecow" };

        private static Image _title;
        private static Sprite _titleOriginal;
        private static Vector2 _titleSize, _titlePosition;
        private static bool _titlePreserveAspect;

        private static void CaptureTitle(MainMenuUI menu)
        {
            var rt = FindInSceneRoots(menu.gameObject.scene, TitleCanvasName, TitleImageName);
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

        // [CHANGED] The language dropdown: in the bottom-left corner (moved there), else still in the column.
        private static Selectable LanguageDropdown(Transform column)
        {
            var row = _menu.transform.Find(LanguageRowName) ?? (column != null ? column.Find(LanguageRowName) : null);
            return row != null ? row.GetComponentInChildren<TMPro.TMP_Dropdown>(true) : null;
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
            MoveVersionToCorner(menu);
            CaptureTitle(menu); // [CHANGED]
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
                LowerColumn(column, quit, canvas);
                return;
            }

            language.SetParent(canvas, false); // first, so the column re-lays out without it
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)column);
            LowerColumn(column, quit, canvas); // [CHANGED] before pinning: the language selector follows Quit
            PinToCorner(language, quit, right: false);
        }

        // [CHANGED] Button column moved down so Quit's bottom edge is CornerMargin above the screen bottom, the same
        // margin as the language selector's from the side (Mistress: less padding at the bottom; always).
        // [PERFORMANCE] Once per main-menu load.
        private static void LowerColumn(Transform column, RectTransform quit, RectTransform canvas)
        {
            if (quit == null || canvas == null || !(column is RectTransform rt)) return;
            float shift = CornerMargin - BottomInCanvas(quit, canvas);
            var world = canvas.TransformVector(new Vector3(0f, shift, 0f)); // canvas units → the column's parent's
            rt.anchoredPosition += new Vector2(0f, rt.parent.InverseTransformVector(world).y);
        }

        // An item's bottom edge, measured up from the bottom of a full-screen canvas (works across canvases).
        private static float BottomInCanvas(RectTransform item, RectTransform canvas)
        {
            var corners = new Vector3[4];
            item.GetWorldCorners(corners); // [0] = bottom-left
            return canvas.InverseTransformPoint(corners[0]).y - canvas.rect.yMin;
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

        // [CHANGED] Corner placement: bottom-left or bottom-right of the item's (full-screen) canvas, the item's
        // bottom edge level with Quit's. Works across canvases (compares via world space).
        private static void PinToCorner(RectTransform item, RectTransform quit, bool right)
        {
            var canvas = (RectTransform)item.parent;
            float quitBottom = BottomInCanvas(quit, canvas); // [CHANGED] shared helper

            var corner = new Vector2(right ? 1f : 0f, 0f);
            item.anchorMin = item.anchorMax = item.pivot = corner;
            item.anchoredPosition = new Vector2(right ? -CornerMargin : CornerMargin, quitBottom);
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
