namespace Slimecow.Core.Foundation
{
    // Finds the game's Options window prefab, to read its numbers (e.g. slider ranges). Nothing is cloned or shown.
    // Named VanillaOptionsMenu, not VanillaOptions: that one saves / resets the game's options (SettingsData).
    // [CHANGED] 2026-11-29: new (Mistress); from the old UiTemplates.OptionsPrefab.
    // [SOURCE] MainMenuUI.optionsUI / PauseMenu.optionsUI (decompile): both reference the same Options prefab.
    // [PERFORMANCE] A few field reads per call (the main menu lookup scans the scene's root objects). Call once.

    /// <summary>The game's Options window prefab.</summary>
    public static class VanillaOptionsMenu
    {
        /// <summary>
        /// The Options window prefab's OptionsUI (from the main menu, or the pause menu in game). Null if neither is
        /// loaded or it changed. Read its numbers only: it's the game's prefab.
        /// </summary>
        public static OptionsUI Prefab()
        {
            var menu = VanillaMainMenu.Menu();
            var prefab = menu != null ? menu.optionsUI : null;
            if (prefab == null && SRSingleton<PauseMenu>.Instance != null) prefab = SRSingleton<PauseMenu>.Instance.optionsUI;
            return prefab != null ? prefab.GetComponent<OptionsUI>() : null;
        }
    }
}
