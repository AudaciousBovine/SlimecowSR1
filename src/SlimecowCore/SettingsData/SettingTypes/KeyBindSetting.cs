using System;
using System.Collections.Generic;
using InControl;
using Newtonsoft.Json.Linq;

namespace Slimecow.Core.SettingsData
{
    // A key binding as a setting (Mistress: key bindings in Controls; modules show theirs in their own tab too).
    // Wraps one of the game's rebindable actions (vanilla, SRML-registered, ours) with two keyboard / mouse slots
    // (SRInput PRIMARY / SECONDARY). Not stored by Slimecow: the game keeps bindings in its profile. Reset = the
    // action's own default bindings.
    // [CHANGED] Restructure (2026-11-25): moved to SettingsData/SettingTypes, namespace SlimecowCore. Raises
    // AppliedToGame instead of calling its group (the group marks the game's options for saving). Dead IsBound /
    // LoadInitial removed. Docs no longer describe the old Settings window. IsDefault compares without allocating.
    // [SOURCE] BindingLineUI / SRInput / InputDirector decompiles (slots, defaults via InControl AddDefaultBinding,
    //          onKeysChanged); InControl PlayerAction (ResetBindings, RemoveBinding, defaultBindings, publicized).
    // [PERFORMANCE] The action is resolved once and cached. IsDefault compares a handful of bindings with a reused
    //          buffer; called when key displays refresh (on key changes), never per frame.

    /// <summary>One of the game's rebindable actions as a setting, with two keyboard / mouse slots.</summary>
    public sealed class KeyBindSetting : Setting
    {
        /// <summary>The two keyboard / mouse slots, as the game's own binding lines have.</summary>
        public static readonly SRInput.ButtonType[] Slots = { SRInput.ButtonType.PRIMARY, SRInput.ButtonType.SECONDARY };

        // Reused by IsDefault (main thread only), so checking allocates nothing.
        private static readonly List<BindingSource> _defaultsBuffer = new List<BindingSource>(2);

        private readonly Func<PlayerAction> _resolve;
        private PlayerAction _action;
        private BindingSource[] _slimecowKeys; // [CHANGED] 2026-11-29: primary / secondary (null = empty slot)
        private bool _keepGameSecondary;       // WithSlimecowPrimary: the second slot stays the game's default

        public override bool HasSlimecowDefault => _slimecowKeys != null;

        /// <summary>
        /// [CHANGED] 2026-11-29 (Mistress): Slimecow's default keys (primary, then secondary; null = empty), used instead of
        /// the game's while "Use Slimecow defaults" is on. Gamepad bindings are left alone. Call at declaration.
        /// </summary>
        public KeyBindSetting WithSlimecowKeys(BindingSource primary, BindingSource secondary = null)
        {
            _slimecowKeys = new[] { primary, secondary };
            return this;
        }

        /// <summary>
        /// [CHANGED] 2026-11-29: like <see cref="WithSlimecowKeys"/> for the first slot only; the second keeps the game's
        /// default key.
        /// </summary>
        public KeyBindSetting WithSlimecowPrimary(BindingSource primary)
        {
            _slimecowKeys = new[] { primary, null };
            _keepGameSecondary = true;
            return this;
        }

        private bool UseSlimecowKeys => _slimecowKeys != null && SettingsRegistry.UseSlimecowDefaults;

        // The default keyboard / mouse keys right now, slot by slot (into the reused buffer).
        private void FillDefaults(PlayerAction action)
        {
            _defaultsBuffer.Clear();
            foreach (var d in action.defaultBindings)
                if (IsKeyboardMouse(d) && _defaultsBuffer.Count < Slots.Length) _defaultsBuffer.Add(d);
            if (!UseSlimecowKeys) return;
            var gameSecond = _defaultsBuffer.Count > 1 ? _defaultsBuffer[1] : null;
            _defaultsBuffer.Clear();
            _defaultsBuffer.Add(_slimecowKeys[0]);
            _defaultsBuffer.Add(_keepGameSecondary ? gameSecond : _slimecowKeys[1]);
        }

        /// <param name="key">Unique key (not stored; the game keeps the bindings).</param>
        /// <param name="action">Finds the game's action (e.g. <see cref="Named"/>). Called once, on first use.</param>
        /// <param name="label">Display label. Null or empty = the key.</param>
        /// <param name="description">Tooltip text. Null = none.</param>
        /// <param name="category">Subtab. Null = none.</param>
        public KeyBindSetting(string key, Func<PlayerAction> action, string label, string description, string category)
            : base(key, label, description, category)
        {
            _resolve = action;
        }

        /// <summary>The action, or null if it doesn't exist (yet). Resolved on first use, then cached.</summary>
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
        /// An action finder by registered name (e.g. an SRML <c>RegisterBindedAction</c> id), so a module's key setting
        /// doesn't need its feature's field. The finder returns null if no action has that name.
        /// </summary>
        public static Func<PlayerAction> Named(string actionName) => () =>
        {
            foreach (var a in SRInput.Actions.Actions)
                if (a.Name == actionName) return a;
            return null;
        };

        /// <summary>True for keyboard and mouse bindings (the slots handled here; gamepad comes later).</summary>
        public static bool IsKeyboardMouse(BindingSource b) =>
            b != null && (b.BindingSourceType == BindingSourceType.KeyBindingSource ||
                          b.BindingSourceType == BindingSourceType.MouseBindingSource);

        /// <summary>Removes the binding in one slot. Does nothing if the slot is empty or there is no action.</summary>
        public void Clear(SRInput.ButtonType slot)
        {
            var action = Action;
            var binding = action != null ? SRInput.GetBinding(action, slot) : null;
            if (binding == null) return;
            action.RemoveBinding(binding);
            NoteChanged();
        }

        /// <summary>
        /// Call after changing this action's bindings: tells the game the keys changed (every key display refreshes),
        /// lets the owning group mark the game's options for saving, and fires <see cref="Setting.AnyChanged"/>.
        /// </summary>
        public void NoteChanged()
        {
            RaiseAppliedToGame();
            try { SRSingleton<GameContext>.Instance.InputDirector.NoteKeysChanged(); }
            catch (Exception e) { Log?.Warn($"Key binding '{Key}': notifying the game failed: {e.Message}"); }
            RaiseAnyChanged();
        }

        /// <summary>Fires <see cref="Setting.AnyChanged"/> so displays redraw, e.g. when the game reports changed keys.</summary>
        internal void Refresh() => RaiseAnyChanged();

        internal override bool Stored => false;

        /// <summary>True when the keyboard / mouse bindings equal the action's defaults (or there is no action).</summary>
        public override bool IsDefault
        {
            get
            {
                var action = Action;
                if (action == null) return true;
                // Slot by slot, by what the slot shows (type + name): bindings loaded from the profile don't compare
                // equal to InControl's default objects, even for the same key (Mistress's test).
                FillDefaults(action);
                for (int i = 0; i < Slots.Length; i++)
                {
                    var now = SRInput.GetBinding(action, Slots[i]);
                    var def = i < _defaultsBuffer.Count ? _defaultsBuffer[i] : null;
                    if (!SameKey(now, def)) return false;
                }
                return true;
            }
        }

        private static bool SameKey(BindingSource a, BindingSource b)
        {
            if (a == null || b == null) return a == b;
            return a.BindingSourceType == b.BindingSourceType && a.Name == b.Name;
        }

        /// <summary>Back to the action's default bindings (all of them, as the game's own reset does per action).</summary>
        public override void Reset()
        {
            var action = Action;
            if (action == null) return;
            action.ResetBindings();
            if (UseSlimecowKeys) ApplySlimecowKeys(action);
            NoteChanged();
        }

        // The game's keyboard / mouse bindings replaced by ours (primary first); gamepad bindings stay.
        // [CHANGED] 2026-11-29: cleared in one go (ClearBindings is immediate; RemoveBinding only takes effect on
        // InControl's next update, so the old key was still there and ours was added beside it: Mistress's test), then
        // our keys (primary first) and the gamepad bindings put back.
        private void ApplySlimecowKeys(PlayerAction action)
        {
            FillDefaults(action); // ours (+ the game's second when kept), before the bindings change
            var keys = _defaultsBuffer.ToArray();
            var gamepad = new List<BindingSource>();
            foreach (var b in action.Bindings)
                if (!IsKeyboardMouse(b)) gamepad.Add(b);
            action.ClearBindings();
            foreach (var key in keys)
                if (key != null) action.AddBinding(key);
            foreach (var b in gamepad) action.AddBinding(b);
        }

        internal override bool PullFromGame(bool notify) => false; // displays refresh on the game's onKeysChanged
        internal override JToken ToJson() => JValue.CreateNull();
        internal override bool TryLoad(JToken token, out string error) { error = null; return true; }
        internal override void ResetSilently() { }
    }
}
