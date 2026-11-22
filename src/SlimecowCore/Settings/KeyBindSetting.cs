using System;
using System.Collections.Generic;
using InControl;
using Newtonsoft.Json.Linq;

namespace SlimecowCore.Settings
{
    // [CHANGED] A key binding row (Mistress: key bindings in Controls; modules show theirs in their own tab too).
    // Wraps one of the game's rebindable actions (vanilla, SRML-registered, ours) with two keyboard / mouse slots
    // (SRInput PRIMARY / SECONDARY). Not stored by Slimecow: the game keeps bindings in its profile, saved when the
    // settings window closes. Reset = the action's own default bindings.
    // [SOURCE] BindingLineUI / SRInput / InputDirector decompiles (slots, defaults via InControl AddDefaultBinding,
    //          onKeysChanged); InControl PlayerAction (ResetBindings, RemoveBinding, defaultBindings, publicized).
    // [PERFORMANCE] The action is resolved once and cached. IsDefault compares a handful of bindings; called when
    //          rows refresh (on key changes), never per frame.

    /// <summary>A rebindable action as a setting row. Create with <see cref="SettingsGroup.KeyBind"/>.</summary>
    public sealed class KeyBindSetting : Setting
    {
        /// <summary>The two keyboard / mouse slots, as the game's binding lines have.</summary>
        public static readonly SRInput.ButtonType[] Slots = { SRInput.ButtonType.PRIMARY, SRInput.ButtonType.SECONDARY };

        private readonly Func<PlayerAction> _resolve;
        private PlayerAction _action;

        public KeyBindSetting(string key, Func<PlayerAction> action, string label, string description, string category)
            : base(key, label, description, category)
        {
            _resolve = action;
        }

        /// <summary>The action, or null if it doesn't exist (yet). Resolved on first use.</summary>
        public PlayerAction Action
        {
            get
            {
                if (_action != null || _resolve == null) return _action;
                try { _action = _resolve(); }
                catch (Exception e) { Log?.Warn($"Key binding '{Key}': action not available: {e.Message}"); }
                return _action;
            }
        }

        /// <summary>
        /// An action resolver by registered name (e.g. an SRML <c>RegisterBindedAction</c> id), so a module's key row
        /// doesn't need its feature's field. Null if no action has that name.
        /// </summary>
        public static Func<PlayerAction> Named(string actionName) => () =>
        {
            foreach (var a in SRInput.Actions.Actions)
                if (a.Name == actionName) return a;
            return null;
        };

        /// <summary>True for keyboard and mouse bindings (the slots shown here; gamepad comes later).</summary>
        public static bool IsKeyboardMouse(BindingSource b) =>
            b != null && (b.BindingSourceType == BindingSourceType.KeyBindingSource ||
                          b.BindingSourceType == BindingSourceType.MouseBindingSource);

        /// <summary>Removes the binding in a slot (right-click on a slot). Does nothing if the slot is empty.</summary>
        public void Clear(SRInput.ButtonType slot)
        {
            var action = Action;
            var binding = action != null ? SRInput.GetBinding(action, slot) : null;
            if (binding == null) return;
            action.RemoveBinding(binding);
            NoteChanged();
        }

        /// <summary>Tells the game the keys changed (refreshes every key row) and marks the profile for saving.</summary>
        public void NoteChanged()
        {
            Group?.MarkGameChanged();
            try { SRSingleton<GameContext>.Instance.InputDirector.NoteKeysChanged(); }
            catch (Exception e) { Log?.Warn($"Key binding '{Key}': notifying the game failed: {e.Message}"); }
            RaiseAnyChanged();
        }

        /// <summary>Lets the row redraw (slots + reset arrow), e.g. when the game reports changed keys.</summary>
        internal void Refresh() => RaiseAnyChanged();

        internal override bool Stored => false;
        public override bool IsBound => true; // the game's own state

        /// <summary>True when the keyboard / mouse bindings equal the action's defaults (or there is no action).</summary>
        public override bool IsDefault
        {
            get
            {
                var action = Action;
                if (action == null) return true;
                // [CHANGED] Slot by slot, by what the slot shows (type + name): bindings loaded from the profile don't
                // compare equal to the default objects in InControl, even for the same key (Mistress's test).
                var defaults = new List<BindingSource>(Slots.Length);
                foreach (var d in action.defaultBindings)
                    if (IsKeyboardMouse(d) && defaults.Count < Slots.Length) defaults.Add(d);
                for (int i = 0; i < Slots.Length; i++)
                {
                    string now = Describe(SRInput.GetBinding(action, Slots[i]));
                    string def = Describe(i < defaults.Count ? defaults[i] : null);
                    if (now != def) return false;
                }
                return true;
            }
        }

        private static string Describe(BindingSource b) => b == null ? "" : b.BindingSourceType + ":" + b.Name;

        /// <summary>Back to the action's default bindings (all of them, as the game's reset does per action).</summary>
        public override void Reset()
        {
            var action = Action;
            if (action == null) return;
            action.ResetBindings();
            NoteChanged();
        }

        internal override bool PullFromGame(bool notify) => false; // rows refresh on the game's onKeysChanged
        internal override JToken ToJson() => JValue.CreateNull();
        internal override bool TryLoad(JToken token, out string error) { error = null; return true; }
        internal override void LoadInitial() { }
        internal override void ResetSilently() { }
    }
}
