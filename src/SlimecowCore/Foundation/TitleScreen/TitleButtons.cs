using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace SlimecowCore
{
    // The title screen's buttons: the game's own main menu buttons, restyled in place as bubbles with a bounce
    // (Mistress). Clicks and keyboard selection stay vanilla.
    // Order (Mistress, 2026-11-26): the title transition covers the menu from Load. One frame later the buttons are
    // styled and given their hidden intro state, then the transition is told to fade. Once it has faded, the buttons
    // pop in (UIStagger, 0.04 s apart).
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
        private static UIStagger _stagger;

        /// <summary>
        /// Next frame: styles the buttons, hides them in their intro state and lets the title transition fade; once it
        /// has faded, the buttons pop in. Logs if the menu isn't found.
        /// </summary>
        internal static void Apply()
        {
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
                else Style(column);
            }
            catch (System.Exception e) { Main.Log.Error("TitleButtons: styling failed: " + e); }
            TitleTransition.Hide(); // the menu is ready (and hidden): fade the background now
        }

        private static void Style(Transform column)
        {
            int styled = 0;
            foreach (Transform child in column)
            {
                var button = child.GetComponent<Button>();
                if (button == null || !UIBubbleButton.Apply(button)) continue;
                UIBounce.AddTo(button.gameObject); // default hover 1.05 / press 0.95
                styled++;
            }
            Main.Log.Debug($"TitleButtons: {styled} buttons styled.");

            _stagger = UIStagger.AddTo(column.gameObject);
            if (!TitleTransition.Showing)
            {
                _stagger.Play(); // no transition up (e.g. it failed): play at once
                _stagger = null;
                return;
            }
            _stagger.Hide(); // each button waits in its intro start state
            TitleTransition.Faded += OnTransitionFaded; // removed when it fires
        }

        private static void OnTransitionFaded()
        {
            TitleTransition.Faded -= OnTransitionFaded;
            if (_stagger != null) _stagger.Play(); // Unity null: gone if the menu was unloaded
            _stagger = null;
        }
    }
}
