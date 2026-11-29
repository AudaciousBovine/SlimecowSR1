using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SlimecowCore
{
    // The language selector, a shared piece (Mistress: it shows up in most menus): the bubble look, bounce and
    // Mistress's white globe and arrow instead of the game's dark ones (a dark sprite can't be tinted white).
    // [CHANGED] 2026-11-26: on its own pinned canvas (UILayerCanvas, band Pinned; docs/plan.md → "UI layers"), so it
    // shows on the main menu and everything opened from it, and in game while paused. Built once from the main menu's
    // LanguageRow (a clone: the game's code-added listeners aren't copied, so only ours runs); the original is hidden
    // on every main menu load. Fixed bottom right, above the version text (plan; the placement setting comes back
    // later). At startup it waits hidden for the title entrance, which pops it in last (TitleButtons).
    // [CHANGED] Restructure (2026-11-26): from the old MainMenuStyle (look) and LanguageCorner (canvas, options,
    // picking, visibility). Moved from Foundation/TitleScreen (was TitleLanguage): it's reused, not title-only.
    // [CHANGED] 2026-11-29: our popup list (UIDropdown.AttachList).
    // [SOURCE] UI dump: standardModePanel/LanguageRow holds a TMP_Dropdown with children "Image" (globe), "Arrow".
    //          MainMenuUI.SetupLanguages (options "l.lang_<code>", SetCulture + SaveProfile); PauseMenu decompile
    //          (PauseGame / UnPauseGame toggle pauseUI; sub-windows hide the PauseMenu object, not pauseUI).
    // [PERFORMANCE] Built once per session. Shown / hidden on scene loads and when the pause UI turns on / off (a
    //               watcher component on it). Nothing per frame; the bounce only runs while it moves. The scene-load
    //               subscription lives for the whole session (the selector does too).

    /// <summary>The language selector (shared across menus, on its own pinned canvas).</summary>
    internal static class UILanguageSelector
    {
        private const string RootName = "Slimecow Language Selector";
        private const string GlobeName = "Image"; // the dropdown's globe child (UI dump)
        private const string ArrowName = "Arrow"; // the dropdown's arrow child (UI dump)
        private const string LangKeyPrefix = "l.lang_";
        private const float RightMargin = 40f;    // from the screen's right edge (the old placement's edge margin)
        // [CHANGED] 2026-11-29: just above our one-line version text (was 80: room for the game's two lines).
        private const float VersionGap = 8f;
        private static float BottomMargin => TitleVersion.Top + VersionGap;

        private static GameObject _content; // the cloned row; shown / hidden
        private static Host _host;          // on the canvas root (always active): runs coroutines
        private static TMP_Dropdown _dropdown;
        private static UIBounce _bounce;
        private static MessageDirector.Lang[] _langs;
        private static string[] _codes;     // _langs as two-letter codes, lower case
        private static bool _inMainMenu, _paused, _waitingForEntrance;

        /// <summary>
        /// Main menu, once it's laid out: builds the selector the first time (from the game's LanguageRow) and hides
        /// the original. At startup it stays hidden until <see cref="PlayEntrance"/>. Logs and skips if the row isn't
        /// found.
        /// </summary>
        internal static void Build()
        {
            var row = VanillaMainMenu.LanguageRow();
            if (row == null)
            {
                Main.Log.Warn("UILanguageSelector: the main menu's language row wasn't found; left as is.");
                return;
            }
            if (_content != null) { row.gameObject.SetActive(false); return; }

            var canvas = UILayerCanvas.Create(RootName, UIBand.Pinned, row.GetComponentInParent<Canvas>());
            _host = canvas.gameObject.AddComponent<Host>();
            _content = Object.Instantiate(row.gameObject, canvas.transform, false);
            _content.name = row.name;
            PlaceBottomRight((RectTransform)_content.transform, new Vector2(row.rect.width, UIBubbleButton.Height));
            row.gameObject.SetActive(false);

            _dropdown = _content.GetComponentInChildren<TMP_Dropdown>(true);
            if (_dropdown == null || !Style(_dropdown)) return; // logged
            AttachList(_dropdown);
            FillOptions(_dropdown);
            _dropdown.onValueChanged.AddListener(OnPicked);
            _bounce = UIBounce.AddTo(_dropdown.gameObject);

            SceneManager.sceneLoaded += OnSceneLoaded; // whole session, like the selector
            _inMainMenu = true; // the main menu is already loaded (its sceneLoaded never reaches us)
            _waitingForEntrance = TitleTransition.Showing;
            UpdateVisible();
            Main.Log.Debug("UILanguageSelector: built on its own canvas.");
        }

        /// <summary>Pops the selector in after <paramref name="delay"/> seconds (the title entrance). No-op if not built.</summary>
        internal static void PlayEntrance(float delay)
        {
            _waitingForEntrance = false;
            UpdateVisible();
            if (_bounce != null && _content != null && _content.activeSelf) _bounce.PlayIntro(delay);
        }

        // Anchored to the bottom-right corner, keeping the size the game's layout gave the row.
        private static void PlaceBottomRight(RectTransform rect, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 0f);
            rect.sizeDelta = size;
            rect.anchoredPosition = new Vector2(-RightMargin, BottomMargin);
        }

        // Bubble look, white globe and arrow, the padding rule.
        private static bool Style(TMP_Dropdown dropdown)
        {
            if (!UIBubbleButton.Apply(dropdown))
            {
                Main.Log.Warn("UILanguageSelector: the dropdown has no image; left unstyled.");
                return false;
            }
            var white = ColorPresetLibrary.Get(ColorPresetLibrary.White);
            var globe = SetIcon(dropdown.transform, GlobeName, UISpriteLibrary.IconLanguage, white);
            var arrow = SetIcon(dropdown.transform, ArrowName, UISpriteLibrary.IconDropdownArrow, white);
            UIBubbleButton.Pad(dropdown, dropdown.captionText, globe, arrow);
            return true;
        }

        // [CHANGED] 2026-11-29 (Mistress): our popup list (UIDropdown: panel-shade list, row-shade rows, the current
        // language in Phosphor Core yellow; placed on top, opening upward from the bottom right). The game's own list
        // template is removed (a clone: the main menu's original keeps its own).
        private static void AttachList(TMP_Dropdown dropdown)
        {
            var old = dropdown.template;
            UIDropdown.AttachList(dropdown, ColorPresetLibrary.Get(ColorPresetLibrary.PinkSlime));
            if (old != null && old != dropdown.template) Object.Destroy(old.gameObject);
        }

        // Puts our white icon on one of the dropdown's own images (the game's are dark). Returns its rect, or null
        // (logged) if the child is missing.
        private static RectTransform SetIcon(Transform dropdown, string child, string sprite, Color tint)
        {
            var part = dropdown.Find(child);
            var image = part != null ? part.GetComponent<Image>() : null;
            if (image == null)
            {
                Main.Log.Warn($"UILanguageSelector: '{child}' wasn't found; the game's one stays.");
                return null;
            }
            UISpriteImage.Set(image, sprite, tint);
            return image.rectTransform;
        }

        // ---- Languages --------------------------------------------------------------------------------------------

        private static void FillOptions(TMP_Dropdown dropdown)
        {
            _langs = (MessageDirector.Lang[])System.Enum.GetValues(typeof(MessageDirector.Lang));
            _codes = new string[_langs.Length];
            dropdown.options.Clear();
            for (int i = 0; i < _langs.Length; i++)
            {
                string name = _langs[i].ToString();
                _codes[i] = name.ToLowerInvariant();
                dropdown.options.Add(new TMP_Dropdown.OptionData(VanillaText.Get(LangKeyPrefix + _codes[i], name)));
            }
        }

        // Vanilla's match: the enum name is the culture's two-letter code.
        private static void ShowCurrentLanguage()
        {
            if (_dropdown == null || _codes == null) return;
            string code = SRSingleton<GameContext>.Instance.MessageDirector.GetCulture().TwoLetterISOLanguageName;
            for (int i = 0; i < _codes.Length; i++)
            {
                if (_codes[i] != code) continue;
                _dropdown.SetValueWithoutNotify(i);
                break;
            }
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
            }
            catch (System.Exception e) { Main.Log.Error("UILanguageSelector: changing the language failed: " + e); }
        }

        // ---- Visibility -------------------------------------------------------------------------------------------

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            try
            {
                if (mode == LoadSceneMode.Single) _inMainMenu = scene.name == VanillaTitle.SceneName;
                if (_inMainMenu)
                {
                    var row = VanillaMainMenu.LanguageRow(); // back on the main menu: hide the game's own again
                    if (row != null) row.gameObject.SetActive(false);
                    // [CHANGED] 2026-11-26: the title replays (TitleSequence runs first): wait hidden for its entrance,
                    // which pops the selector in last, instead of showing over the transition.
                    if (TitleTransition.Showing) _waitingForEntrance = true;
                }
                else
                {
                    _paused = false;
                    if (_host != null) _host.StartCoroutine(WatchPauseNextFrame());
                }
                UpdateVisible();
            }
            catch (System.Exception e) { Main.Log.Error("UILanguageSelector: scene load handling failed: " + e); }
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
        // on while a pause window hides the pause menu).
        private static void PauseUiChanged(GameObject pauseUi)
        {
            if (_host != null) _host.StartCoroutine(RecheckPause(pauseUi));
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
            bool show = !_waitingForEntrance && (_inMainMenu || _paused);
            if (show && !_content.activeSelf) ShowCurrentLanguage();
            _content.SetActive(show);
        }

        /// <summary>Runs coroutines (on the canvas root, always active).</summary>
        private sealed class Host : MonoBehaviour { }

        /// <summary>On the game's pause UI: reports it turning on / off.</summary>
        private sealed class PauseWatcher : MonoBehaviour
        {
            private void OnEnable() => PauseUiChanged(gameObject);
            private void OnDisable() => PauseUiChanged(gameObject);
            private void OnDestroy()
            {
                _paused = false; // game scene unloaded (e.g. quit to the menu)
                UpdateVisible();
            }
        }
    }
}
