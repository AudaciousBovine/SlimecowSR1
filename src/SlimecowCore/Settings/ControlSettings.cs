namespace SlimecowCore.Settings
{
    // [CHANGED] The "Controls" main tab (Mistress): General (Hold to Sprint, Toggle Grip; modules add theirs with
    // ShowIn(CoreSettings.ControlsTab, "General"), e.g. Survival's Hold to Crouch) and Gamepad. Key binding rows come
    // in a later step. Bound to the game like MainSettings; vanilla labels and defaults.
    // [SOURCE] OptionsUI / GamepadPanel / InputDirector decompiles, OptionsDirector.ResetProfile defaults.
    // [PERFORMANCE] Values are read when the settings window opens and after a change; each is a field / property read.

    /// <summary>The game's control options, bound to the game.</summary>
    internal static class ControlSettings
    {
        internal const string Id = CoreSettings.ControlsTab;
        private const string TabName = "Controls";
        private const string General = "General";
        private const string Gamepad = "Gamepad";
        /// <summary>[CHANGED] Section for movement options, for modules' ShowIn.</summary>
        internal const string Movement = "Movement";

        static ControlSettings() { } // see CLAUDE.md lessons (field initialisers use Main.Log)

        internal static readonly SettingsGroup Group = CoreSettings.ForGame(Id, TabName, Main.Log);

        private static OptionsDirector Options => SRSingleton<GameContext>.Instance.OptionsDirector;
        private static InputDirector Input => SRSingleton<GameContext>.Instance.InputDirector;

        // [CHANGED] Sections General / Movement / Gamepad (Mistress). Modules add to Movement with
        // ShowIn(CoreSettings.ControlsTab, "General", "Movement") (e.g. Survival's Hold to Crouch).
        internal static readonly BoolSetting ToggleGrip = Group.Bool("vacLockOnHold", true, "Enable Toggle Grip",
                "On: click once to grab an object with the vacpack and click again to let go. Off: hold the button to keep holding it.",
                General)
            .WithLabelKey("l.lock_vac").InSection(General)
            .Bind(() => Options.vacLockOnHold, v => Options.vacLockOnHold = v);

        internal static readonly BoolSetting SprintHold = Group.Bool("sprintHold", false, "Hold to Sprint", null, General)
            .WithLabelKey("l.sprint_hold").InSection(Movement)
            .Bind(() => Options.sprintHold, v => Options.sprintHold = v);

        // [CHANGED] Own shorter label (Mistress); the game's adds "(May fix some issues with camera spin)".
        internal static readonly BoolSetting DisableGamepad = Group.Bool("disableGamepad", false, "Disable Gamepad Input",
                "Ignores all gamepad and joystick input. Can fix the camera spinning on its own when a controller or other device sends stray input.",
                General)
            .InSection(Gamepad)
            .Bind(() => Input.GetDisableGamepad(), v => Input.SetDisableGamepad(v));

        /// <summary>Forces the static fields to initialise (Core PreLoad), so the group exists before the UI opens.</summary>
        internal static void Init() => Main.Log.Debug($"Control settings: {Group.All.Count} options.");

        /// <summary>Before the settings window shows them: the current values.</summary>
        internal static void PrepareForWindow() => Group.PullFromGame(false);
    }
}
