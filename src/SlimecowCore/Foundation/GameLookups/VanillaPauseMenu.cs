using UnityEngine;
using UnityEngine.UI;

namespace Slimecow.Core.Foundation
{
    // [CHANGED] 2026-11-30: new (Mistress: Options from the pause menu). The game's pause menu, through its own
    // singleton and public fields; plain lookups only (the pause state lives in PauseScreen).
    // [SOURCE] PauseMenu decompile: SRSingleton, pauseUI (on / off = paused), optionsButton, enabled = its Esc handling
    //          (Update reads menu / cancel).
    // [PERFORMANCE] Field reads only; GetComponentInParent once per call. Not for per-frame use.

    /// <summary>The game's pause menu objects (only in a game scene).</summary>
    public static class VanillaPauseMenu
    {
        /// <summary>The game's PauseMenu. Null outside a game scene (or before it has woken up).</summary>
        public static PauseMenu Menu() => SRSingleton<PauseMenu>.Instance;

        /// <summary>The pause screen object the game turns on while paused. Null if not found.</summary>
        public static GameObject PauseUi()
        {
            var menu = Menu();
            return menu != null ? menu.pauseUI : null;
        }

        /// <summary>The pause menu's Options button. Null if not found.</summary>
        public static Button OptionsButton()
        {
            var menu = Menu();
            return menu != null ? menu.optionsButton : null;
        }

        /// <summary>[CHANGED] 2026-11-30: the pause menu's Save & Quit button. Null if not found.</summary>
        public static Button QuitButton()
        {
            var menu = Menu();
            return menu != null ? menu.quitButton : null;
        }

        /// <summary>
        /// [CHANGED] 2026-11-30: the column holding the pause menu's buttons (the Resume button's parent; other mods add
        /// theirs here too). Null if not found.
        /// </summary>
        public static Transform ButtonColumn()
        {
            var menu = Menu();
            return menu != null && menu.resumeButton != null ? menu.resumeButton.transform.parent : null;
        }

        /// <summary>
        /// The canvas the pause menu is drawn on (to scale our layers like it). Only found while paused (Unity 2019's
        /// GetComponentInParent skips inactive objects); null otherwise or if not found.
        /// </summary>
        public static Canvas Canvas()
        {
            var ui = PauseUi();
            return ui != null ? ui.GetComponentInParent<Canvas>() : null;
        }
    }
}
