using UnityEngine;

namespace SlimecowCore
{
    // Finds the game's main menu (MainMenuUI) through the MainMenu scene's top-level objects, and its button column
    // through the game's own public field.
    // [CHANGED] Restructure (2026-11-26): new (Mistress); the column field from the old MenuButtons (which used
    // FindObjectOfType).
    // [SOURCE] MainMenuUI decompile: standardModePanel holds the main buttons (New Game, Continue, Load, Options, ...).
    // [PERFORMANCE] One GetRootGameObjects (a small array) and a GetComponent per root. Call once per menu load and
    //               keep the result, never per frame.

    /// <summary>The game's main menu objects.</summary>
    public static class VanillaMainMenu
    {
        /// <summary>The game's MainMenuUI. Null if the main menu scene isn't loaded.</summary>
        public static MainMenuUI Menu()
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByName(VanillaTitle.SceneName);
            if (!scene.isLoaded) return null;
            foreach (var root in scene.GetRootGameObjects())
            {
                var menu = root.GetComponent<MainMenuUI>();
                if (menu != null) return menu;
            }
            return null;
        }

        /// <summary>The column holding the main menu buttons. Null if not found.</summary>
        public static Transform ButtonColumn()
        {
            var menu = Menu();
            return menu != null && menu.standardModePanel != null ? menu.standardModePanel.transform : null;
        }
    }
}
