using InControl;
using SRML.SR;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Slimecow.Core.Foundation
{
    // Rebindable menu keys shared by every Slimecow menu (Mistress): Menu Back (Q) steps out of menus, Menu Proceed
    // (E) confirms / continues, Menu Delete (X) holds hold-to-delete buttons. All are ignored while the player types in
    // a text box. Read them with a MenuKey (works on the main menu too).
    // [CHANGED] Restructure (2026-11-29, slice 4a): was MenuKeys in Legacy/MenuInput.cs (Mistress: MenuKeyLibrary +
    // MenuKey, each in its own file under Foundation/Input); ids unchanged, so existing bindings keep working.
    // [SOURCE] SRML BindingRegistry + TranslationPatcher; defaults via InControl AddDefaultBinding.
    // [PERFORMANCE] TypingInTextField caches the selected object's InputField, so per call it's one reference compare
    //               plus one bool read.

    /// <summary>The shared menu keys. Read each with its own <see cref="MenuKey"/>.</summary>
    public static class MenuKeyLibrary
    {
        internal const string BackId = "key.slimecow_menu_back"; // Settings key rows use the ids
        internal const string ProceedId = "key.slimecow_menu_proceed";
        internal const string DeleteId = "key.slimecow_menu_delete";
        private const string TranslationPrefix = "key."; // SRML's label key for a registered action
        private const string Unbound = "?";

        /// <summary>Menu Back action (default Q). Null before <see cref="Register"/>.</summary>
        public static PlayerAction Back { get; private set; }

        /// <summary>Menu Proceed action (default E). Null before <see cref="Register"/>.</summary>
        public static PlayerAction Proceed { get; private set; }

        /// <summary>Menu Delete action (default X), e.g. holding hold-to-delete buttons. Null before <see cref="Register"/>.</summary>
        public static PlayerAction Delete { get; private set; }

        /// <summary>
        /// Short display name of the action's first keyboard / mouse binding (e.g. "X"), for keycaps. "?" when unbound
        /// or null.
        /// </summary>
        public static string KeyName(PlayerAction action)
        {
            if (action == null) return Unbound;
            var bindings = action.Bindings;
            for (int i = 0; i < bindings.Count; i++)
                if (bindings[i] is KeyBindingSource || bindings[i] is MouseBindingSource) return bindings[i].Name;
            return Unbound;
        }

        /// <summary>Registers the actions. PreLoad only (SRML bindings can't be added later).</summary>
        internal static void Register()
        {
            Delete = RegisterKey(DeleteId, Key.X, "Menu Delete");
            Back = RegisterKey(BackId, Key.Q, "Menu Back");
            Proceed = RegisterKey(ProceedId, Key.E, "Menu Proceed");
        }

        private static PlayerAction RegisterKey(string id, Key key, string label)
        {
            var action = BindingRegistry.RegisterBindedAction(id);
            action.AddDefaultBinding(key);
            TranslationPatcher.AddUITranslation(TranslationPrefix + id, label);
            return action;
        }

        private static GameObject _lastSelected;
        private static InputField _lastField;

        /// <summary>True while a text box has keyboard focus (menu keys should then do nothing).</summary>
        public static bool TypingInTextField()
        {
            var es = EventSystem.current;
            var selected = es != null ? es.currentSelectedGameObject : null;
            if (selected != _lastSelected)
            {
                _lastSelected = selected;
                _lastField = selected != null ? selected.GetComponent<InputField>() : null;
            }
            return _lastField != null && _lastField.isFocused;
        }
    }
}
