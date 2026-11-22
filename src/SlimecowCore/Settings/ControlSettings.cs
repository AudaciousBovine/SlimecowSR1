using System;
using System.Collections.Generic;
using InControl;
using SRML.SR;

namespace SlimecowCore.Settings
{
    // [CHANGED] The "Controls" main tab (Mistress), in subtabs:
    //   General (Toggle Grip; Gamepad section) / Menu (our menu keys) / Movement (Hold to Sprint, movement keys) /
    //   Vacpack / Tools / Other (screenshot, GIF, report; "Other Mods" section: other SRML mods' keys, found when the
    //   window opens). Modules add theirs with ShowIn(CoreSettings.ControlsTab, <subtab>), e.g. Survival's Hold to
    //   Crouch and Crouch key in Movement. Bound to the game like MainSettings; vanilla labels and defaults.
    // [SOURCE] OptionsUI (SetupInput: actions, label keys and order) / GamepadPanel / InputDirector decompiles,
    //          OptionsDirector.ResetProfile defaults; SRML OptionsUISetupInputPatch (modded keys: "key." + name).
    // [PERFORMANCE] Values are read when the settings window opens and after a change; each is a field / property
    //          read. The other mods' key list is checked once per window open.

    /// <summary>The game's control options and key bindings, bound to the game.</summary>
    internal static class ControlSettings
    {
        internal const string Id = CoreSettings.ControlsTab;
        private const string TabName = "Controls";
        private const string General = "General";
        private const string Gamepad = "Gamepad";
        /// <summary>[CHANGED] Subtab names, for modules' ShowIn.</summary>
        internal const string Movement = "Movement";
        internal const string Menu = "Menu";
        internal const string Vacpack = "Vacpack";
        internal const string Tools = "Tools";
        internal const string Other = "Other";
        internal const string OtherMods = "Other Mods";
        private const string ModdedKeyPrefix = "key."; // SRML's label key for a modded action: "key." + lower-case name

        static ControlSettings() { } // see CLAUDE.md lessons (field initialisers use Main.Log)

        internal static readonly SettingsGroup Group = CoreSettings.ForGame(Id, TabName, Main.Log);

        private static OptionsDirector Options => SRSingleton<GameContext>.Instance.OptionsDirector;
        private static InputDirector Input => SRSingleton<GameContext>.Instance.InputDirector;
        private static SRInput.PlayerActions Actions => SRInput.Actions;

        // ---- General ----------------------------------------------------------------------------------------------

        internal static readonly BoolSetting ToggleGrip = Group.Bool("vacLockOnHold", true, "Enable Toggle Grip",
                "On: click once to grab an object with the vacpack and click again to let go. Off: hold the button to keep holding it.",
                General)
            .WithLabelKey("l.lock_vac")
            .Bind(() => Options.vacLockOnHold, v => Options.vacLockOnHold = v);

        // ---- Menu (Slimecow's menu keys) --------------------------------------------------------------------------

        internal static readonly KeyBindSetting MenuBack = ModdedKey(MenuKeys.BackId, "Menu Back", Menu, () => MenuKeys.Back);
        internal static readonly KeyBindSetting MenuProceed = ModdedKey(MenuKeys.ProceedId, "Menu Proceed", Menu, () => MenuKeys.Proceed);
        internal static readonly KeyBindSetting MenuDelete = ModdedKey(MenuKeys.DeleteId, "Menu Delete", Menu, () => MenuKeys.Delete);

        // ---- Movement ---------------------------------------------------------------------------------------------

        internal static readonly BoolSetting SprintHold = Group.Bool("sprintHold", false, "Hold to Sprint", null, Movement)
            .WithLabelKey("l.sprint_hold")
            .Bind(() => Options.sprintHold, v => Options.sprintHold = v);

        internal static readonly KeyBindSetting Forward = GameKey("forward", "Forward", Movement, () => Actions.verticalPos);
        internal static readonly KeyBindSetting Left = GameKey("left", "Left", Movement, () => Actions.horizontalNeg);
        internal static readonly KeyBindSetting Back = GameKey("back", "Back", Movement, () => Actions.verticalNeg);
        internal static readonly KeyBindSetting Right = GameKey("right", "Right", Movement, () => Actions.horizontalPos);
        internal static readonly KeyBindSetting Jump = GameKey("jump", "Jump", Movement, () => Actions.jump);
        internal static readonly KeyBindSetting Run = GameKey("run", "Run", Movement, () => Actions.run);

        // ---- Vacpack ----------------------------------------------------------------------------------------------

        internal static readonly KeyBindSetting Shoot = GameKey("shoot", "Shoot", Vacpack, () => Actions.attack);
        internal static readonly KeyBindSetting Vac = GameKey("vac", "Vac", Vacpack, () => Actions.vac);
        internal static readonly KeyBindSetting Burst = GameKey("burst", "Pulse Wave", Vacpack, () => Actions.burst);
        internal static readonly KeyBindSetting Slot1 = GameKey("slot_1", "Slot 1", Vacpack, () => Actions.slot1);
        internal static readonly KeyBindSetting Slot2 = GameKey("slot_2", "Slot 2", Vacpack, () => Actions.slot2);
        internal static readonly KeyBindSetting Slot3 = GameKey("slot_3", "Slot 3", Vacpack, () => Actions.slot3);
        internal static readonly KeyBindSetting Slot4 = GameKey("slot_4", "Slot 4", Vacpack, () => Actions.slot4);
        internal static readonly KeyBindSetting Slot5 = GameKey("slot_5", "Slot 5", Vacpack, () => Actions.slot5);
        internal static readonly KeyBindSetting PrevSlot = GameKey("prev_slot", "Previous Slot", Vacpack, () => Actions.prevSlot);
        internal static readonly KeyBindSetting NextSlot = GameKey("next_slot", "Next Slot", Vacpack, () => Actions.nextSlot);

        // ---- Tools ------------------------------------------------------------------------------------------------

        internal static readonly KeyBindSetting Interact = GameKey("interact", "Interact", Tools, () => Actions.interact);
        internal static readonly KeyBindSetting GadgetMode = GameKey("gadgetMode", "Gadget Mode", Tools, () => Actions.toggleGadgetMode);
        internal static readonly KeyBindSetting Flashlight = GameKey("flashlight", "Flashlight", Tools, () => Actions.light);
        internal static readonly KeyBindSetting Radar = GameKey("radar", "Radar", Tools, () => Actions.radarToggle);
        internal static readonly KeyBindSetting Map = GameKey("map", "Map", Tools, () => Actions.openMap);
        internal static readonly KeyBindSetting Pedia = GameKey("pedia", "Slimepedia", Tools, () => Actions.pedia);

        // ---- Other ------------------------------------------------------------------------------------------------

        internal static readonly KeyBindSetting Screenshot = GameKey("screenshot", "Screenshot", Other, () => Actions.screenshot);
        internal static readonly KeyBindSetting RecordGif = GameKey("recordgif", "Record GIF", Other, () => Actions.recordGif);
        internal static readonly KeyBindSetting ReportIssue = GameKey("reportissue", "Report Issue", Other, () => Actions.reportIssue);

        // ---- Gamepad ----------------------------------------------------------------------------------------------

        // [CHANGED] Own shorter label (Mistress); the game's adds "(May fix some issues with camera spin)".
        internal static readonly BoolSetting DisableGamepad = Group.Bool("disableGamepad", false, "Disable Gamepad Input",
                "Ignores all gamepad and joystick input. Can fix the camera spinning on its own when a controller or other device sends stray input.",
                General)
            .InSection(Gamepad)
            .Bind(() => Input.GetDisableGamepad(), v => Input.SetDisableGamepad(v));

        /// <summary>Forces the static fields to initialise (Core PreLoad), so the group exists before the UI opens.</summary>
        internal static void Init() => Main.Log.Debug($"Control settings: {Group.All.Count} options.");

        /// <summary>Before the settings window shows them: the current values and rows for other mods' keys.</summary>
        internal static void PrepareForWindow()
        {
            Group.PullFromGame(false);
            AddOtherModKeys();
        }

        // ---- Helpers ----------------------------------------------------------------------------------------------

        // A vanilla action, labelled like the game's controls menu ("key.<id>").
        private static KeyBindSetting GameKey(string id, string fallback, string subtab, Func<PlayerAction> action) =>
            Group.KeyBind("key_" + id, action, fallback, null, subtab).WithLabelKey("key." + id);

        // An SRML-registered action, labelled the way SRML labels it ("key." + its lower-case name).
        private static KeyBindSetting ModdedKey(string actionName, string fallback, string subtab, Func<PlayerAction> action) =>
            Group.KeyBind("key_" + actionName, action, fallback, null, subtab)
                 .WithLabelKey(ModdedKeyPrefix + actionName.ToLowerInvariant());

        private static readonly HashSet<string> _otherModKeys = new HashSet<string>();

        // [CHANGED] Rows for SRML-registered keys no Slimecow setting shows (other mods): Other subtab, "Other Mods"
        // section (Mistress). Added before Disable Gamepad, so they stay out of General. Each is added once per session.
        private static void AddOtherModKeys()
        {
            var shown = new HashSet<string>();
            foreach (var group in CoreSettings.Groups)
                foreach (var s in group.All)
                    if (s is KeyBindSetting k && k.Action != null) shown.Add(k.Action.Name);

            foreach (var action in Actions.Actions)
            {
                if (!BindingRegistry.IsModdedAction(action) || shown.Contains(action.Name)) continue;
                if (!_otherModKeys.Add(action.Name)) continue;
                var captured = action;
                var row = new KeyBindSetting("mod_" + action.Name, () => captured, action.Name, null, Other)
                    .WithLabelKey(ModdedKeyPrefix + action.Name.ToLowerInvariant()).InSection(OtherMods);
                Group.AddBefore(row, DisableGamepad);
            }
        }
    }
}
