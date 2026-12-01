using InControl;

namespace Slimecow.Core.Foundation
{
    // Key presses that also work in menus. SRML-registered bindings live in the game's gameplay input set
    // (SRInput.Actions; menus use SRInput.PauseActions), which doesn't report presses on the main menu, so this reads
    // the bindings directly.
    // [CHANGED] Restructure (2026-11-29, slice 4a): split out of Legacy/MenuInput.cs into its own file (Mistress).
    // [SOURCE] InControl binding sources (PlayerAction.Bindings, KeyBindingSource / MouseBindingSource.GetState);
    //          the keys come from the player's binding, so rebinding in the controls menu keeps working.
    // [PERFORMANCE] Per call: one action read plus 1–2 binding checks, no allocations (indexed loop).

    /// <summary>
    /// One rebindable action read so <see cref="WasPressed"/> works everywhere (menus and in game). Call
    /// <see cref="WasPressed"/> exactly once per frame per instance (it tracks the previous frame).
    /// </summary>
    public sealed class MenuKey
    {
        private readonly PlayerAction _action;
        private bool _wasDown;

        /// <param name="action">The action (e.g. from <see cref="MenuKeyLibrary"/>). May be null: never pressed.</param>
        /// <param name="ignoreHeld">
        /// A key already held now isn't a press until it's released and pressed again (e.g. the key that just opened a
        /// window shouldn't close it on its first frame). Create it in game, not during loading (it reads the key).
        /// </param>
        public MenuKey(PlayerAction action, bool ignoreHeld = false)
        {
            _action = action;
            if (ignoreHeld) _wasDown = IsDown();
        }

        /// <summary>True on the frame the key goes down.</summary>
        public bool WasPressed()
        {
            bool down = IsDown();
            bool pressed = down && !_wasDown;
            _wasDown = down;
            return pressed;
        }

        /// <summary>True while the key is held (any number of calls per frame).</summary>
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
