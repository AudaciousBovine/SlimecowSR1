using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace SlimecowCore
{
    // The title screen's buttons: the game's own main menu buttons, restyled in place as bubbles with a bounce
    // (Mistress). Clicks and keyboard selection stay vanilla.
    // Styled one frame after Load (as the old MenuButtons did): at Load the menu isn't laid out yet (every button
    // reported height 0, so the bubble ends came out square), and SRML adds its Mods button in that time too.
    // [CHANGED] Restructure (2026-11-26): new; the first piece of the old MenuButtons / MainMenuStyle back. Always on
    // for now (no "Main Menu Buttons" setting yet). The wait runs on the game's MainMenuUI (a MonoBehaviour), so no
    // runner object is needed and it stops with the menu.
    // [PERFORMANCE] Once per startup: a one-frame coroutine, then a handful of buttons. The bounce only runs while
    //               it moves.

    /// <summary>Styles the main menu's buttons.</summary>
    internal static class TitleButtons
    {
        /// <summary>
        /// Next frame, gives every button in the main menu column the bubble look and a bounce. Logs if the menu isn't
        /// found.
        /// </summary>
        internal static void Apply()
        {
            var menu = VanillaMainMenu.Menu();
            if (menu == null)
            {
                Main.Log.Warn("TitleButtons: the main menu wasn't found; buttons left as is.");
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
                if (column == null)
                {
                    Main.Log.Warn("TitleButtons: the main menu's button column wasn't found; buttons left as is.");
                    yield break;
                }
                int styled = 0;
                foreach (Transform child in column)
                {
                    var button = child.GetComponent<Button>();
                    if (button == null || !UIBubbleButton.Apply(button)) continue;
                    UIBounce.AddTo(button.gameObject); // default hover 1.05 / press 0.95
                    styled++;
                }
                Main.Log.Debug($"TitleButtons: {styled} buttons styled.");
            }
            catch (System.Exception e) { Main.Log.Error("TitleButtons: styling failed: " + e); }
        }
    }
}
