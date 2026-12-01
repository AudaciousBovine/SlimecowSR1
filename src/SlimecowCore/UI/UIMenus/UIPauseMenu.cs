using UnityEngine;
using UnityEngine.UI;

namespace SlimecowCore
{
    // [CHANGED] 2026-11-30: new (Mistress). The PauseMenu: the button column drawn on the PauseScreen when the player
    // presses Esc (the PauseScreen itself is Foundation/PauseScreen). Slice 1: the game's Options button opens our
    // Settings window, which stacks over the pause menu (it stays visible behind); Slimepedia, Achievements, Report an
    // Issue and Screenshot hidden. Slice 2: bubble buttons. Quit To Menu / Quit To Desktop follow.
    // [SOURCE] TitleButtons.HookOptionsButton (same click replacement); PauseMenu decompile (Options() opens the game's
    //          Options prefab through a persistent listener, dropped here).
    // [PERFORMANCE] Once per game scene (PauseScreen.Ready). Nothing per frame.

    /// <summary>Our changes to the game's pause menu.</summary>
    internal static class UIPauseMenu
    {
        /// <summary>Main.Load: changes each game scene's pause menu once it exists (whole session).</summary>
        internal static void Init() => PauseScreen.Ready += OnReady;

        private static void OnReady()
        {
            HookOptionsButton();
            HideButtons();
            StyleButtons(); // after hiding: hidden ones are skipped
        }

        // [CHANGED] 2026-11-30 (Mistress): bubble buttons with bounce, popping in one after another every time the game
        // pauses (the column turns on with the pause screen). Buttons other mods add to the column get it too.
        // Styling while the pause screen is hidden works: the bubble layout only sets anchors.
        // [SOURCE] TitleButtons (bubble + UIBounce per button, UIStagger on the column); the old MenuButtons (Legacy,
        //          playOnEnable on the pause column).
        // [PERFORMANCE] Once per game scene; the pop-in per pause is one child search into a reused list. Hover / press is
        //               Unity's sprite swap. Nothing per frame.
        private static void StyleButtons()
        {
            var column = VanillaPauseMenu.ButtonColumn();
            if (column == null) { Main.Log.Warn("UIPauseMenu: the button column wasn't found; the game's look stays."); return; }
            int styled = 0;
            foreach (Transform child in column)
            {
                if (!child.gameObject.activeSelf) continue;
                var button = child.GetComponent<Button>();
                if (button == null || !UIBubbleButton.Apply(button)) continue;
                UIBounce.AddTo(button.gameObject); // default hover 1.05 / press 0.95
                styled++;
            }
            var stagger = UIStagger.AddTo(column.gameObject);
            stagger.PlayOnEnable = true;
            Main.Log.Debug($"UIPauseMenu: {styled} buttons styled.");
        }

        // [CHANGED] 2026-11-30 (Mistress): Slimepedia, Achievements, Report an Issue and Screenshot hidden (the
        // screenshot key still works). The game's Awake turns them on once, before Ready, so they stay hidden.
        // [SOURCE] The old MenuButtons (Legacy) hid the same; PauseMenu's public button fields.
        private static void HideButtons()
        {
            var menu = VanillaPauseMenu.Menu();
            if (menu == null) return;
            Hide(menu.pediaButton, "Slimepedia");
            Hide(menu.achievementsButton, "Achievements");
            Hide(menu.bugReportButton, "Report an Issue");
            Hide(menu.screenshotButton, "Screenshot");
        }

        private static void Hide(Button button, string what)
        {
            if (button == null) { Main.Log.Warn($"UIPauseMenu: the {what} button wasn't found; left as is."); return; }
            button.gameObject.SetActive(false);
        }

        // Replacing the click event drops the game's own Options listener (label kept).
        private static void HookOptionsButton()
        {
            var button = VanillaPauseMenu.OptionsButton();
            if (button == null) { Main.Log.Warn("UIPauseMenu: the Options button wasn't found; the game's Options stay."); return; }
            button.onClick = new Button.ButtonClickedEvent();
            button.onClick.AddListener(OpenSettings);
            Main.Log.Debug("UIPauseMenu: the Options button opens our Settings window.");
        }

        // Scaled like the pause menu's canvas (found at click time: it's only active while paused).
        private static void OpenSettings()
        {
            Canvas scaleFrom = VanillaPauseMenu.Canvas();
            UISettingsMenu.Open(scaleFrom);
        }
    }
}
