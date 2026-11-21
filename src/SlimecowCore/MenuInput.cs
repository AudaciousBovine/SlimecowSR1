using InControl;

namespace SlimecowCore
{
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

        /// <summary>True on the frame the key goes down. Gamepad bindings only count when the game's input is active.</summary>
        public bool WasPressed()
        {
            bool down = IsDown();
            bool pressed = down && !_wasDown;
            _wasDown = down;
            return pressed;
        }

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
