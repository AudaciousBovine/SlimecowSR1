using TMPro;
using UnityEngine;

namespace Slimecow.Core.Foundation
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
        private const string LanguageRowName = "LanguageRow"; // UI dump: standardModePanel/LanguageRow
        private const string ModsButtonName = "ModsButton";   // [CHANGED] added to the column by SRML (UI dump)
        private const string NewGameButtonName = "NewGameButton"; // [CHANGED] 2026-12-01 (old MenuButtons)
        private const string OptionsButtonName = "OptionsButton"; // [CHANGED] 2026-11-27 (UI dump; old MenuButtons)
        private const string AboutButtonName = "AboutButton";        // [CHANGED] 2026-11-29 (old MenuButtons)
        private const string DlcButtonName = "Manage DLC Button";    // [CHANGED] 2026-11-29 (old MenuButtons)
        // [CHANGED] 2026-11-29: the forum / support links (About dump: ContactPanel/ForumsButton|SupportButton/Text).
        private const string ContactPanelName = "ContactPanel";
        private const string AdvertName = "MessageOfTheDay"; // [CHANGED] 2026-11-29: the SR2 "Available Now!" box (old MenuButtons)
        private const string ForumPath = "ForumsButton/Text";
        private const string SupportPath = "SupportButton/Text";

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

        /// <summary>[CHANGED] The language selector (in the button column's LanguageRow). Null if not found.</summary>
        public static TMP_Dropdown LanguageDropdown()
        {
            var row = LanguageRow();
            return row != null ? row.GetComponentInChildren<TMP_Dropdown>(true) : null;
        }

        /// <summary>[CHANGED] The row holding the language selector (in the button column). Null if not found.</summary>
        public static RectTransform LanguageRow()
        {
            var column = ButtonColumn();
            return column != null ? column.Find(LanguageRowName) as RectTransform : null;
        }

        /// <summary>[CHANGED] SRML's Mods button in the column. Null if not found (e.g. SRML changed it).</summary>
        public static UnityEngine.UI.Button ModsButton()
        {
            var column = ButtonColumn();
            var mods = column != null ? column.Find(ModsButtonName) : null;
            return mods != null ? mods.GetComponent<UnityEngine.UI.Button>() : null;
        }

        /// <summary>[CHANGED] 2026-11-27: the game's Options button in the column. Null if not found.</summary>
        public static UnityEngine.UI.Button OptionsButton()
        {
            var column = ButtonColumn();
            var options = column != null ? column.Find(OptionsButtonName) : null;
            return options != null ? options.GetComponent<UnityEngine.UI.Button>() : null;
        }

        /// <summary>[CHANGED] 2026-12-01: the game's New Game button in the column. Null if not found.</summary>
        public static UnityEngine.UI.Button NewGameButton()
        {
            var column = ButtonColumn();
            var button = column != null ? column.Find(NewGameButtonName) : null;
            return button != null ? button.GetComponent<UnityEngine.UI.Button>() : null;
        }

        /// <summary>[CHANGED] 2026-11-29: the game's About button in the column. Null if not found.</summary>
        public static GameObject AboutButton() => ColumnChild(AboutButtonName);

        /// <summary>[CHANGED] 2026-11-29: the game's Manage DLC button in the column. Null if not found.</summary>
        public static GameObject ManageDlcButton() => ColumnChild(DlcButtonName);

        /// <summary>[CHANGED] 2026-11-29: the main menu's links panel (forum / support). Null if not found.</summary>
        public static GameObject ContactPanel()
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByName(VanillaTitle.SceneName);
            if (!scene.isLoaded) return null;
            foreach (var root in scene.GetRootGameObjects())
            {
                var found = FindDeep(root.transform, ContactPanelName);
                if (found != null) return found.gameObject;
            }
            return null;
        }

        /// <summary>[CHANGED] 2026-11-29: the Slime Rancher 2 advert box on the main menu. Null if not found.</summary>
        public static GameObject Advert()
        {
            var menu = Menu();
            var advert = menu != null ? menu.transform.Find(AdvertName) : null;
            return advert != null ? advert.gameObject : null;
        }

        /// <summary>[CHANGED] 2026-11-29: the game's forum address (its link's text). Null if not found.</summary>
        public static string ForumUrl() => LinkText(ForumPath);

        /// <summary>[CHANGED] 2026-11-29: the game's support address (its link's text). Null if not found.</summary>
        public static string SupportUrl() => LinkText(SupportPath);

        private static string LinkText(string path)
        {
            var panel = ContactPanel();
            var part = panel != null ? panel.transform.Find(path) : null;
            var text = part != null ? part.GetComponent<TMP_Text>() : null;
            return text != null ? text.text.Trim() : null;
        }

        private static Transform FindDeep(Transform t, string name)
        {
            if (t.name == name) return t;
            foreach (Transform child in t)
            {
                var found = FindDeep(child, name);
                if (found != null) return found;
            }
            return null;
        }

        private static GameObject ColumnChild(string name)
        {
            var column = ButtonColumn();
            var child = column != null ? column.Find(name) : null;
            return child != null ? child.gameObject : null;
        }

        /// <summary>The column holding the main menu buttons. Null if not found.</summary>
        public static Transform ButtonColumn()
        {
            var menu = Menu();
            return menu != null && menu.standardModePanel != null ? menu.standardModePanel.transform : null;
        }
    }
}
