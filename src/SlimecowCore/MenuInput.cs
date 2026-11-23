using InControl;
using SRML.SR;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SlimecowCore
{
    // [CHANGED] Rebindable menu keys shared by all Slimecow windows (Mistress): Menu Back (Q) steps out of menus,
    // Menu Proceed (E) confirms / continues dialogues. Both are ignored while the player types in a text field.
    // [SOURCE] SRML BindingRegistry + TranslationPatcher (as for the FPS / Crouch keys); defaults via InControl
    //          AddDefaultBinding (as Crouch does).
    // [PERFORMANCE] TypingInTextField caches the selected object's InputField, so per frame it's one reference
    //          compare plus one bool read.

    /// <summary>The shared menu keys. Each window makes its own <see cref="MenuKey"/> from these actions.</summary>
    public static class MenuKeys
    {
        internal const string BackId = "key.slimecow_menu_back"; // [CHANGED] internal: settings key rows use the ids
        internal const string ProceedId = "key.slimecow_menu_proceed";
        internal const string DeleteId = "key.slimecow_menu_delete";

        /// <summary>Menu Back action (default Q). Null before <see cref="Register"/>.</summary>
        public static PlayerAction Back { get; private set; }

        /// <summary>Menu Proceed action (default E). Null before <see cref="Register"/>.</summary>
        public static PlayerAction Proceed { get; private set; }

        /// <summary>[CHANGED] Menu Delete action (default X), e.g. hold to delete a preset. Null before Register.</summary>
        public static PlayerAction Delete { get; private set; }

        /// <summary>
        /// [CHANGED] Short display name of the action's first keyboard / mouse binding (e.g. "X"), for keycaps.
        /// "?" when unbound.
        /// </summary>
        public static string KeyName(PlayerAction action)
        {
            if (action == null) return "?";
            var bindings = action.Bindings;
            for (int i = 0; i < bindings.Count; i++)
                if (bindings[i] is KeyBindingSource || bindings[i] is MouseBindingSource) return bindings[i].Name;
            return "?";
        }

        /// <summary>Registers the actions. PreLoad only (SRML bindings can't be added later).</summary>
        internal static void Register()
        {
            Delete = BindingRegistry.RegisterBindedAction(DeleteId);
            Delete.AddDefaultBinding(Key.X);
            TranslationPatcher.AddUITranslation("key." + DeleteId, "Menu Delete");

            Back = BindingRegistry.RegisterBindedAction(BackId);
            Back.AddDefaultBinding(Key.Q);
            TranslationPatcher.AddUITranslation("key." + BackId, "Menu Back");

            Proceed = BindingRegistry.RegisterBindedAction(ProceedId);
            Proceed.AddDefaultBinding(Key.E);
            TranslationPatcher.AddUITranslation("key." + ProceedId, "Menu Proceed");
        }

        private static GameObject _lastSelected;
        private static InputField _lastField;

        /// <summary>True while a text field has keyboard focus (menu keys should then do nothing).</summary>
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

    // [CHANGED] Key presses that also work in menus. SRML-registered bindings live in the game's gameplay input set
    // (SRInput.Actions; menus use SRInput.PauseActions), which doesn't report presses on the main menu.
    // [SOURCE] InControl binding sources (PlayerAction.Bindings, KeyBindingSource / MouseBindingSource.GetState);
    //          the keys come from the player's binding, so rebinding in the controls menu keeps working.
    // [PERFORMANCE] Per call: one action read plus 1-2 binding checks, no allocations (indexed loop, no foreach).

    /// <summary>
    /// Wraps a rebindable action so <see cref="WasPressed"/> works everywhere (menus and in game).
    /// Call <see cref="WasPressed"/> exactly once per frame per instance (it tracks the previous frame).
    /// </summary>
    public sealed class MenuKey
    {
        private readonly PlayerAction _action;
        private bool _wasDown;

        /// <param name="action">The action, e.g. from SRML BindingRegistry. May be null: never pressed.</param>
        public MenuKey(PlayerAction action)
        {
            _action = action;
        }

        /// <summary>
        /// [CHANGED] <paramref name="ignoreHeld"/>: a key already held now isn't a press until it's released and pressed
        /// again (e.g. the key that just opened a window shouldn't close it on its first frame, Mistress's test).
        /// Create it in game, not during loading (it reads the key's state).
        /// </summary>
        public MenuKey(PlayerAction action, bool ignoreHeld) : this(action)
        {
            if (ignoreHeld) _wasDown = IsDown();
        }

        /// <summary>True on the frame the key goes down. Gamepad bindings only count when the game's input is active.</summary>
        public bool WasPressed()
        {
            bool down = IsDown();
            bool pressed = down && !_wasDown;
            _wasDown = down;
            return pressed;
        }

        /// <summary>[CHANGED] True while the key is held (any number of calls per frame).</summary>
        public bool IsHeld => IsDown();

        private bool IsDown()
        {
            if (_action == null) return false;
            if (_action.IsPressed) return true;

            // Read keyboard / mouse bindings directly; works even while the owning action set is inactive.
            var bindings = _action.Bindings;
            for (int i = 0; i < bindings.Count; i++)
            {
                var b = bindings[i];
                if ((b is KeyBindingSource || b is MouseBindingSource) && b.GetState(null)) return true;
            }
            return false;
        }
    }
}
