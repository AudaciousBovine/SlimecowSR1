using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using Slimecow.Core.SettingsData;
using Slimecow.Core.UI;

namespace Slimecow.Core.Foundation
{
    // The title screen's buttons: the game's own main menu buttons, restyled in place as bubbles with a bounce
    // (Mistress). Clicks and keyboard selection stay vanilla.
    // Order (Mistress, 2026-11-26): the title transition covers the menu from Load. One frame later the buttons are
    // styled and given their hidden intro state, then the transition is told to fade. TitleEntrance plays their
    // entrance (UIStagger, 0.04 s apart) at its step after the fade.
    // Styled one frame after Load (as the old MenuButtons did): at Load the menu isn't laid out yet (every button
    // reported height 0, so the bubble ends came out square), and SRML adds its Mods button in that time too.
    // [CHANGED] Restructure (2026-11-26): new; the first piece of the old MenuButtons / MainMenuStyle back. Always on
    // for now (no "Main Menu Buttons" setting yet). The wait runs on the game's MainMenuUI (a MonoBehaviour), so no
    // runner object is needed and it stops with the menu. Fail soft: the transition is told to fade on every path.
    // [PERFORMANCE] Once per startup: a one-frame coroutine, then a handful of buttons. The bounce only runs while
    //               it moves.

    /// <summary>Styles the main menu's buttons and plays the title screen's entrance.</summary>
    internal static class TitleButtons
    {
        private const string GeneralCategory = CoreSettings.GeneralTab; // [CHANGED] Mistress: General, in Core and Main Settings

        // Explicit static constructor: the setting below needs Main.Log / the Core group (see CLAUDE.md lessons).
        static TitleButtons() { }

        /// <summary>
        /// [CHANGED] 2026-11-29 (Mistress): hide the game's Slime Rancher 2 advert on the main menu. The old key, so the
        /// earlier choice carries over. Live: applies to the open menu at once.
        /// </summary>
        internal static readonly BoolSetting HideSr2Advert = CoreSettings.Group.Bool("hideSr2Advert", true,
            "Hide Slime Rancher 2 advert", "Hides the \"Available Now!\" Slime Rancher 2 box on the main menu.", GeneralCategory)
            .InSection(CoreSettings.TitleScreenSection) // [CHANGED] 2026-12-01: in the Title Screen section (Mistress)
            .ShowIn(SettingsRegistry.MainTab, GeneralCategory, CoreSettings.TitleScreenSection); // also Main Settings → General (Mistress)

        /// <summary>Declares this piece's settings (Main.PreLoad, before the Core group loads) and follows them.</summary>
        internal static void DeclareSettings()
        {
            HideSr2Advert.Changed += _ => ApplyAdvert(); // whole session, like the setting
        }

        // Shows / hides the advert per the setting (no-op off the main menu).
        private static void ApplyAdvert()
        {
            var advert = VanillaMainMenu.Advert();
            if (advert != null) advert.SetActive(!HideSr2Advert.Value);
        }

        private static bool _styled;
        private static float _pendingDelay = -1f; // >= 0: PlayEntrance came before the buttons were styled

        /// <summary>
        /// Next frame: styles the buttons, hides them in their intro state and lets the title transition fade. Their
        /// entrance comes from <see cref="PlayEntrance"/>. Logs if the menu isn't found.
        /// </summary>
        internal static void Apply()
        {
            _styled = false;       // [CHANGED] a fresh menu (startup or back from a save): nothing pending from before
            _pendingDelay = -1f;
            var menu = VanillaMainMenu.Menu();
            if (menu == null)
            {
                Main.Log.Warn("TitleButtons: the main menu wasn't found; buttons left as is.");
                TitleTransition.Hide();
                return;
            }
            menu.StartCoroutine(StyleNextFrame(menu));
        }

        private static IEnumerator StyleNextFrame(MainMenuUI menu)
        {
            yield return null; // laid out by now, and SRML's Mods button is in
            try
            {
                var column = menu != null && menu.standardModePanel != null ? menu.standardModePanel.transform : null;
                if (column == null) Main.Log.Warn("TitleButtons: the main menu's button column wasn't found; buttons left as is.");
                else Style(column, menu);
            }
            catch (System.Exception e) { Main.Log.Error("TitleButtons: styling failed: " + e); }
            TitleTransition.Hide(); // the menu is ready (and hidden): fade the background now
        }

        private static void Style(Transform column, MainMenuUI menu)
        {
            HideMovedButtons();
            int styled = 0;
            foreach (Transform child in column)
            {
                var button = child.GetComponent<Button>();
                if (button == null || !UIBubbleButton.Apply(button)) continue;
                UIBubbleButton.SetMenuWidth(button); // [CHANGED] 2026-11-30: shared width (360, Mistress; the game's was 350)
                UIBounce.AddTo(button.gameObject); // default hover 1.05 / press 0.95
                styled++;
            }
            UIBubbleButton.SetMenuSpacing(column); // [CHANGED] 2026-11-30: shared gap (8, the game's own here)
            Main.Log.Debug($"TitleButtons: {styled} buttons styled.");
            HookModsButton(); // [CHANGED] the Mods button opens our Mods menu (Mistress, 2026-11-26)
            HookOptionsButton(); // [CHANGED] the Options button opens our Settings window (Mistress, 2026-11-27)
            HookNewGameButton(); // [CHANGED] 2026-12-02: the New Game button opens our New Game window (Mistress)
            UILanguageSelector.Build(); // [CHANGED] moves to its own canvas (hides the column's row); popped in last below

            // [CHANGED] 2026-12-01 (Mistress's layout): Play at startup, the buttons in two groups on the left.
            TitleMenuLayout.Build(menu, column);
            TitleMenuLayout.HideForEntrance(); // each part waits in its intro start state
            _styled = true;
            if (_pendingDelay >= 0f) PlayEntrance(_pendingDelay); // the entrance was asked for already
        }

        // [CHANGED] 2026-11-29 (Mistress): About and Manage DLC are in Options → Main Settings → General now, and the
        // forum / support links on our About page, so they're hidden on the main menu (on every menu load: the scene brings them back).
        private static void HideMovedButtons()
        {
            ApplyAdvert(); // [CHANGED] 2026-11-29: the SR2 advert, per its setting
            Hide(VanillaMainMenu.AboutButton(), "About");
            Hide(VanillaMainMenu.ManageDlcButton(), "Manage DLC");
            Hide(VanillaMainMenu.ContactPanel(), "links"); // [CHANGED] 2026-11-29: Forum / Support are on our About page
        }

        private static void Hide(GameObject button, string what)
        {
            if (button == null) { Main.Log.Warn($"TitleButtons: the {what} button wasn't found; left as is."); return; }
            button.SetActive(false);
        }

        // [CHANGED] 2026-11-26: SRML's Mods button opens our Mods menu (a layer over the main menu) instead of SRML's.
        // Replacing the click event drops SRML's listener. Startup only, like the other title pieces.
        private static void HookModsButton()
        {
            var button = VanillaMainMenu.ModsButton();
            if (button == null) { Main.Log.Warn("TitleButtons: the Mods button wasn't found; SRML's menu stays."); return; }
            var scaleFrom = button.GetComponentInParent<Canvas>();
            button.onClick = new Button.ButtonClickedEvent();
            button.onClick.AddListener(() => UILayerStack.Toggle(UIModsMenu.LayerId, () => UIModsMenu.Open(scaleFrom), (RectTransform)button.transform));
            UILayerStack.QuietPressWhileOpen(button, UIModsMenu.LayerId); // [CHANGED] 2026-12-03: only the close sound
        }

        // [CHANGED] 2026-11-27: the game's Options button opens our Settings window (label kept, Mistress). Replacing the
        // click event drops the game's own Options listener.
        private static void HookOptionsButton()
        {
            var button = VanillaMainMenu.OptionsButton();
            if (button == null) { Main.Log.Warn("TitleButtons: the Options button wasn't found; the game's Options stay."); return; }
            var scaleFrom = button.GetComponentInParent<Canvas>();
            button.onClick = new Button.ButtonClickedEvent();
            button.onClick.AddListener(() => UILayerStack.Toggle(UISettingsMenu.LayerId, () => UISettingsMenu.Open(scaleFrom), (RectTransform)button.transform));
            UILayerStack.QuietPressWhileOpen(button, UISettingsMenu.LayerId); // [CHANGED] 2026-12-03: only the close sound
        }

        // [CHANGED] 2026-12-02: the game's New Game button opens our New Game window (Mistress). Replacing the click event
        // drops the game's own listener (its NewGameUI).
        private static void HookNewGameButton()
        {
            var button = VanillaMainMenu.NewGameButton();
            if (button == null) { Main.Log.Warn("TitleButtons: the New Game button wasn't found; the game's New Game stays."); return; }
            var scaleFrom = button.GetComponentInParent<Canvas>();
            button.onClick = new Button.ButtonClickedEvent();
            button.onClick.AddListener(() => UILayerStack.Toggle(UINewGameMenu.LayerId, () => UINewGameMenu.Open(scaleFrom), (RectTransform)button.transform));
            // [CHANGED] 2026-12-04 (Mistress): the main menu's windows open beside their button (UIWindow placement)
            UILayerStack.QuietPressWhileOpen(button, UINewGameMenu.LayerId); // [CHANGED] 2026-12-03: only the close sound
        }

        /// <summary>
        /// [CHANGED] Pops the buttons in one after another, starting after <paramref name="delay"/> seconds (called by
        /// TitleEntrance). If they aren't styled yet, it plays once they are.
        /// </summary>
        internal static void PlayEntrance(float delay)
        {
            if (!_styled) // not styled yet
            {
                _pendingDelay = delay;
                return;
            }
            _pendingDelay = -1f;
            _styled = false; // once per visit
            float next = TitleMenuLayout.PlayEntrance(delay); // [CHANGED] 2026-12-01: Play + Quit, or the column
            UILanguageSelector.PlayEntrance(next); // [CHANGED] the last one, one step after the buttons (Mistress)
        }
    }
}
