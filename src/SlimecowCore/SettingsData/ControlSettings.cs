using System;
using System.Collections.Generic;
using InControl;
using SRML.SR;
using Slimecow.Core.Foundation;
using Slimecow.Core.Lang;
using Slimecow.Core.UI;

namespace Slimecow.Core.SettingsData
{
    // [CHANGED] The "Controls" main tab (Mistress), in subtabs:
    //   General (Behavior: Toggle Grip; Gamepad) / Gameplay (Interaction; Tools) / Menu (Navigation) /
    //   Movement (Behavior: hold toggles; Controls: keys) / Vacpack (Vacgun; Slots) / Other (Shortcuts; "Other Mods":
    //   other SRML mods' keys, found when the window opens). Modules add theirs with
    //   ShowIn(SettingsRegistry.ControlsTab, <subtab>, <section>), e.g. Survival's Hold to Crouch (Movement, Behavior).
    //   Bound to the game like MainSettings; vanilla labels and defaults.
    // [CHANGED] Restructure (2026-11-29, slice 4c): moved from Legacy/Settings, namespace SlimecowCore, the group from
    // SettingsRegistry.ForGame, the menu keys from MenuKeyLibrary. Other mods' keys are added on
    // SettingsRegistry.Opening (Init) instead of by the old window; values are re-read by the window itself.
    // [SOURCE] OptionsUI (SetupInput: actions, label keys and order) / GamepadPanel / InputDirector decompiles,
    //          OptionsDirector.ResetProfile defaults; SRML OptionsUISetupInputPatch (modded keys: "key." + name).
    // [PERFORMANCE] Values are read when the settings window opens and after a change; each is a field / property
    //          read. The other mods' key list is checked once per window open.

    /// <summary>The game's control options and key bindings, bound to the game.</summary>
    internal static class ControlSettings
    {
        internal const string Id = SettingsRegistry.ControlsTab;
        private const string TabName = "Controls";
        private const string General = "General";
        private const string Gamepad = "Gamepad";
        /// <summary>[CHANGED] Subtab names, for modules' ShowIn.</summary>
        internal const string Movement = "Movement";
        internal const string Menu = "Menu";
        internal const string Vacpack = "Vacpack";
        internal const string Gameplay = "Gameplay"; // [CHANGED] was Tools; right after General (Mistress)
        internal const string Other = "Other";
        /// <summary>[CHANGED] Section headers within the subtabs (Mistress), also for modules' ShowIn.</summary>
        internal const string Behavior = "Behavior";
        internal const string Navigation = "Navigation";
        internal const string Keys = "Controls";
        internal const string Interaction = "Interaction";
        internal const string ToolKeys = "Tools";
        internal const string Vacgun = "Vacgun";
        internal const string Slots = "Slots";
        internal const string Shortcuts = "Shortcuts";
        internal const string OtherMods = "Other Mods";
        private const string ModdedKeyPrefix = "key."; // SRML's label key for a modded action: "key." + lower-case name

        static ControlSettings() { } // see CLAUDE.md lessons (field initialisers use Main.Log)

        internal static readonly SettingsGroup Group = SettingsRegistry.ForGame(Id, TabName, Main.Log);

        private static OptionsDirector Options => SRSingleton<GameContext>.Instance.OptionsDirector;
        private static InputDirector Input => SRSingleton<GameContext>.Instance.InputDirector;
        private static SRInput.PlayerActions Actions => SRInput.Actions;

        // [CHANGED] 2026-11-29 (Mistress): Slimecow default keys (WithSlimecowKeys: both slots; WithSlimecowPrimary: the first,
        // the game's second stays) and Radar / Report Issue hidden from the menu (still reset with the tab).
        // ---- General ----------------------------------------------------------------------------------------------

        internal static readonly BoolSetting ToggleGrip = Group.Bool("vacLockOnHold", true, "Enable Toggle Grip",
                "On: click once to grab an object with the vacpack and click again to let go. Off: hold the button to keep holding it.",
                General)
            .InSection(Behavior) // [CHANGED] header (Mistress)
            .WithLabelKey("l.lock_vac")
            .Bind(() => Options.vacLockOnHold, v => Options.vacLockOnHold = v);

        // ---- Gameplay (was Tools; declared here so it's the subtab after General) ----------------------------------

        internal static readonly KeyBindSetting Interact = GameKey("interact", "Interact",
            "Uses what you're looking at: doors, switches, markets and gadgets.", Gameplay, Interaction, () => Actions.interact);
        internal static readonly KeyBindSetting GadgetMode = GameKey("gadgetMode", "Gadget Mode",
            "Switches the vacpack to placing gadgets, and back.", Gameplay, ToolKeys, () => Actions.toggleGadgetMode)
            .WithSlimecowPrimary(new KeyBindingSource(Key.G));
        internal static readonly KeyBindSetting Flashlight = GameKey("flashlight", "Flashlight",
            "Turns your flashlight on or off.", Gameplay, ToolKeys, () => Actions.light);
        internal static readonly KeyBindSetting Radar = GameKey("radar", "Radar",
            "Turns the radar on or off.", Gameplay, ToolKeys, () => Actions.radarToggle)
            .WithSlimecowKeys(null).HideFromMenu(); // unused (Mistress)
        internal static readonly KeyBindSetting Map = GameKey("map", "Map",
            "Opens the map.", Gameplay, ToolKeys, () => Actions.openMap);
        internal static readonly KeyBindSetting Pedia = GameKey("pedia", "Slimepedia",
            "Opens the Slimepedia.", Gameplay, ToolKeys, () => Actions.pedia)
            .WithSlimecowKeys(new KeyBindingSource(Key.Tab));

        // ---- Menu (Slimecow's menu keys) --------------------------------------------------------------------------

        internal static readonly KeyBindSetting MenuBack = ModdedKey(MenuKeyLibrary.BackId, "Menu Back",
            "Closes the top menu or goes back.", Menu, () => MenuKeyLibrary.Back);
        internal static readonly KeyBindSetting MenuProceed = ModdedKey(MenuKeyLibrary.ProceedId, "Menu Proceed",
            "Confirms in menus, like pressing the main button.", Menu, () => MenuKeyLibrary.Proceed);
        internal static readonly KeyBindSetting MenuDelete = ModdedKey(MenuKeyLibrary.DeleteId, "Menu Delete",
            "Deletes in menus, e.g. a colour preset (hold it).", Menu, () => MenuKeyLibrary.Delete);

        // ---- Movement ---------------------------------------------------------------------------------------------

        internal static readonly BoolSetting SprintHold = Group.Bool("sprintHold", false, "Hold to Sprint", "On: hold the run key to sprint. Off: press it once to start and again to stop.", Movement)
            .InSection(Behavior) // [CHANGED] header (Mistress); Survival's Hold to Crouch joins it
            .WithLabelKey("l.sprint_hold")
            .Bind(() => Options.sprintHold, v => Options.sprintHold = v);

        internal static readonly KeyBindSetting Forward = GameKey("forward", "Forward",
            "Walks forward.", Movement, Keys, () => Actions.verticalPos)
            .WithSlimecowKeys(new KeyBindingSource(Key.W)); // WASD only, no arrow keys (Mistress)
        internal static readonly KeyBindSetting Left = GameKey("left", "Left",
            "Walks left.", Movement, Keys, () => Actions.horizontalNeg)
            .WithSlimecowKeys(new KeyBindingSource(Key.A));
        internal static readonly KeyBindSetting Back = GameKey("back", "Back",
            "Walks backward.", Movement, Keys, () => Actions.verticalNeg)
            .WithSlimecowKeys(new KeyBindingSource(Key.S));
        internal static readonly KeyBindSetting Right = GameKey("right", "Right",
            "Walks right.", Movement, Keys, () => Actions.horizontalPos)
            .WithSlimecowKeys(new KeyBindingSource(Key.D));
        internal static readonly KeyBindSetting Jump = GameKey("jump", "Jump",
            "Jumps. Hold it to fly with the jetpack.", Movement, Keys, () => Actions.jump);
        internal static readonly KeyBindSetting Run = GameKey("run", "Run",
            "Runs faster, using energy.", Movement, Keys, () => Actions.run);

        // ---- Vacpack ----------------------------------------------------------------------------------------------

        internal static readonly KeyBindSetting Shoot = GameKey("shoot", "Shoot",
            "Shoots the selected slot's item out of the vacpack.", Vacpack, Vacgun, () => Actions.attack);
        internal static readonly KeyBindSetting Vac = GameKey("vac", "Vac",
            "Sucks up slimes, plorts, food and more.", Vacpack, Vacgun, () => Actions.vac);
        internal static readonly KeyBindSetting Burst = GameKey("burst", "Pulse Wave",
            "Pushes everything in front of you away (with the Pulse Wave upgrade).", Vacpack, Vacgun, () => Actions.burst);
        internal static readonly KeyBindSetting Slot1 = GameKey("slot_1", "Slot 1",
            "Selects vacpack slot 1.", Vacpack, Slots, () => Actions.slot1);
        internal static readonly KeyBindSetting Slot2 = GameKey("slot_2", "Slot 2",
            "Selects vacpack slot 2.", Vacpack, Slots, () => Actions.slot2);
        internal static readonly KeyBindSetting Slot3 = GameKey("slot_3", "Slot 3",
            "Selects vacpack slot 3.", Vacpack, Slots, () => Actions.slot3);
        internal static readonly KeyBindSetting Slot4 = GameKey("slot_4", "Slot 4",
            "Selects vacpack slot 4.", Vacpack, Slots, () => Actions.slot4);
        internal static readonly KeyBindSetting Slot5 = GameKey("slot_5", "Slot 5",
            "Selects vacpack slot 5.", Vacpack, Slots, () => Actions.slot5);
        internal static readonly KeyBindSetting PrevSlot = GameKey("prev_slot", "Previous Slot",
            "Selects the previous vacpack slot.", Vacpack, Slots, () => Actions.prevSlot);
        internal static readonly KeyBindSetting NextSlot = GameKey("next_slot", "Next Slot",
            "Selects the next vacpack slot.", Vacpack, Slots, () => Actions.nextSlot);

        // ---- Other ------------------------------------------------------------------------------------------------

        internal static readonly KeyBindSetting Screenshot = GameKey("screenshot", "Screenshot",
            "Saves a screenshot.", Other, Shortcuts, () => Actions.screenshot)
            .WithSlimecowPrimary(new KeyBindingSource(Key.F10));
        internal static readonly KeyBindSetting RecordGif = GameKey("recordgif", "Record GIF",
            "Saves the last few seconds as a GIF (needs Buffer Video).", Other, Shortcuts, () => Actions.recordGif)
            .WithSlimecowPrimary(new KeyBindingSource(Key.F8));
        internal static readonly KeyBindSetting ReportIssue = GameKey("reportissue", "Report Issue",
            "Opens the game's issue report.", Other, Shortcuts, () => Actions.reportIssue)
            .WithSlimecowKeys(null).HideFromMenu(); // not usable with mods (Mistress)

        // ---- Gamepad ----------------------------------------------------------------------------------------------

        // [CHANGED] Own shorter label (Mistress); the game's adds "(May fix some issues with camera spin)".
        internal static readonly BoolSetting DisableGamepad = Group.Bool("disableGamepad", false, "Disable Gamepad Input",
                "Ignores all gamepad and joystick input. Can fix the camera spinning on its own when a controller or other device sends stray input.",
                General)
            .InSection(Gamepad)
            .Bind(() => Input.GetDisableGamepad(), v => Input.SetDisableGamepad(v));

        /// <summary>
        /// Forces the static fields to initialise (Core PreLoad), so the page exists before the window opens, and adds
        /// other mods' keys each time the Settings window opens.
        /// </summary>
        internal static void Init()
        {
            SettingsRegistry.Opening += AddOtherModKeys; // whole session, so no unregister
            // [CHANGED] 2026-12-01 (Mistress): how to rebind, as a legend in the footer (was every key row's tooltip).
            Group.Legend.Add(UILegend.Item.Click(Mouse.LeftButton, CoreUITexts.LegendRebind));
            Group.Legend.Add(UILegend.Item.Click(Mouse.RightButton, CoreUITexts.LegendClear));
            Group.Legend.Add(UILegend.Item.Press(UIWindow.CloseKeyLabel, CoreUITexts.LegendCancel));
            Main.Log.Debug($"Control settings: {Group.All.Count} options.");
        }

        // ---- Helpers ----------------------------------------------------------------------------------------------

        // A vanilla action, labelled like the game's controls menu ("key.<id>").
        // [CHANGED] 2026-12-01 (Mistress): each key's tooltip says what its action does (how to rebind goes in a legend).
        private static KeyBindSetting GameKey(string id, string fallback, string description, string subtab, string section,
                                              Func<PlayerAction> action) =>
            Group.KeyBind("key_" + id, action, fallback, description, subtab).WithLabelKey("key." + id).InSection(section);

        // One of our own SRML-registered actions (Menu → Navigation). [CHANGED] 2026-12-01 (Mistress): labelled with our
        // own text (translatable), no longer SRML's English-only "key." label.
        private static KeyBindSetting ModdedKey(string actionName, string fallback, string description, string subtab,
                                                Func<PlayerAction> action) =>
            Group.KeyBind("key_" + actionName, action, fallback, description, subtab).InSection(Navigation);

        private static readonly HashSet<string> _otherModKeys = new HashSet<string>();

        // [CHANGED] Rows for SRML-registered keys no Slimecow setting shows (other mods): Other subtab, "Other Mods"
        // section (Mistress). Added before Disable Gamepad, so they stay out of General. Each is added once per session.
        private static void AddOtherModKeys()
        {
            int added = 0;
            var shown = new HashSet<string>();
            foreach (var group in SettingsRegistry.Groups)
                foreach (var s in group.All)
                    if (s is KeyBindSetting k && k.Action != null) shown.Add(k.Action.Name);

            foreach (var action in Actions.Actions)
            {
                if (!BindingRegistry.IsModdedAction(action) || shown.Contains(action.Name)) continue;
                if (!_otherModKeys.Add(action.Name)) continue;
                var captured = action;
                var row = new KeyBindSetting("mod_" + action.Name, () => captured, action.Name, null, Other) // [CHANGED] 2026-12-01: no tooltip (we don't know what it does)
                    .WithLabelKey(ModdedKeyPrefix + action.Name.ToLowerInvariant()).InSection(OtherMods);
                Group.AddBefore(row, DisableGamepad);
                added++;
            }
            if (added > 0) Main.Log.Debug($"Control settings: {added} keys from other mods.");
        }
    }
}
