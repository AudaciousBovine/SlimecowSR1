using UnityEngine.UI;

namespace SlimecowCore.Settings
{
    // [CHANGED] The "Game Settings" main tab (Mistress): Interface (Minimal HUD, Tutorials) and Camera (view, mouse,
    // gamepad look). Bound to the game like MainSettings; vanilla labels, defaults and slider ranges.
    // [SOURCE] OptionsUI / GamepadPanel / InputDirector decompiles (which system each control drives, ResetProfile
    //          defaults). Slider ranges are read from the game's Options prefab sliders (numbers only).
    // [PERFORMANCE] Values are read when the settings window opens and after a change; each is a field / property read.

    /// <summary>The game's interface and camera options, bound to the game.</summary>
    internal static class GameplaySettings
    {
        internal const string Id = CoreSettings.GameTab;
        private const string TabName = "Game Settings";
        private const string Interface = "Interface";
        private const string Hud = "HUD"; // [CHANGED] header in Interface (Mistress)
        private const string Camera = "Camera";
        private const string View = "View";
        private const string Mouse = "Mouse";
        private const string Gamepad = "Gamepad";
        // Placeholder ranges, replaced by the game's own slider ranges when the Options prefab is available.
        private const float FovMin = 50f, FovMax = 110f;
        private const float SensitivityMin = -1f, SensitivityMax = 1f;
        private const float SensitivityStep = 0.05f; // mouse wheel / snapping step (vanilla's slider is continuous)

        static GameplaySettings() { } // see CLAUDE.md lessons (field initialisers use Main.Log)

        internal static readonly SettingsGroup Group = CoreSettings.ForGame(Id, TabName, Main.Log);

        private static OptionsDirector Options => SRSingleton<GameContext>.Instance.OptionsDirector;
        private static InputDirector Input => SRSingleton<GameContext>.Instance.InputDirector;

        // ---- Interface --------------------------------------------------------------------------------------------

        internal static readonly BoolSetting MinimalHud = Group.Bool("minimalHud", false, "Minimal HUD", null, Interface)
            .WithLabelKey("l.minimal_hud").InSection(Hud)
            .Bind(() => Options.GetShowMinimalHUD(), v => Options.SetShowMinimalHUD(v));

        internal static readonly EnumSetting<OptionsDirector.EnabledTutorials> Tutorials = Group.Enum("tutorials", OptionsDirector.EnabledTutorials.ALL, "Tutorials", null, Interface)
            .WithOptionKeys("l.tutorials.").WithLabelKey("l.tutorials").InSection(Hud)
            .Bind(() => Options.enabledTutorials, v => Options.enabledTutorials = v);

        // ---- Camera: view -----------------------------------------------------------------------------------------

        internal static readonly FloatSetting Fov = Group.Float("fov", 75f, FovMin, FovMax, 1f, "Field of View", null, Camera)
            .WithLabelKey("l.fov").InSection(View)
            .Bind(() => Options.GetFOV(), v => Options.SetFOV(v));

        internal static readonly BoolSetting DisableCameraBob = Group.Bool("disableCameraBob", true, "Disable Camera Bob", null, Camera)
            .WithLabelKey("l.disable_camera_bob").InSection(View)
            .Bind(() => Options.disableCameraBob, v => Options.disableCameraBob = v);

        // ---- Camera: mouse ----------------------------------------------------------------------------------------

        internal static readonly FloatSetting MouseSensitivity = Group.Float("mouseSensitivity", 0f, SensitivityMin, SensitivityMax, SensitivityStep, "Sensitivity", null, Camera)
            .WithLabelKey("l.sensitivity").InSection(Mouse)
            .Bind(() => Input.MouseLookSensitivity, SetMouseSensitivity);

        internal static readonly BoolSetting DisableMouseSmooth = Group.Bool("disableMouseLookSmooth", false, "Disable Mouse Look Smoothing", null, Camera)
            .WithLabelKey("l.disable_mouse_look_smooth").InSection(Mouse)
            .Bind(() => Input.GetDisableMouseLookSmooth(), v => Input.SetDisableMouseLookSmooth(v));

        internal static readonly BoolSetting InvertMouseY = Group.Bool("invertMouseLookY", false, "Invert Mouse Look Y Axis", null, Camera)
            .WithLabelKey("l.invert_mouse_look_y").InSection(Mouse)
            .Bind(() => Input.GetInvertMouseLookY(), v => Input.SetInvertMouseLookY(v));

        // ---- Camera: gamepad --------------------------------------------------------------------------------------

        internal static readonly BoolSetting InvertGamepadY = Group.Bool("invertGamepadLookY", false, "Invert Gamepad Look Y Axis", null, Camera)
            .WithLabelKey("l.invert_gamepad_look_y").InSection(Gamepad)
            .Bind(() => Input.GetInvertGamepadLookY(), v => Input.SetInvertGamepadLookY(v));

        internal static readonly FloatSetting GamepadSensitivityX = Group.Float("gamepadLookSensitivityX", 0f, SensitivityMin, SensitivityMax, SensitivityStep, "X Look Sensitivity", null, Camera)
            .WithLabelKey("l.x_look_sensitivity").InSection(Gamepad)
            .Bind(() => Input.GamepadLookSensitivityX, SetGamepadSensitivityX);

        internal static readonly FloatSetting GamepadSensitivityY = Group.Float("gamepadLookSensitivityY", -0.2f, SensitivityMin, SensitivityMax, SensitivityStep, "Y Look Sensitivity", null, Camera)
            .WithLabelKey("l.y_look_sensitivity").InSection(Gamepad)
            .Bind(() => Input.GamepadLookSensitivityY, SetGamepadSensitivityY);

        /// <summary>Forces the static fields to initialise (Core PreLoad), so the group exists before the UI opens.</summary>
        internal static void Init() => Main.Log.Debug($"Game settings: {Group.All.Count} options.");

        /// <summary>Before the settings window shows them: slider ranges from the game's Options window, then values.</summary>
        internal static void PrepareForWindow()
        {
            var options = UI.UiTemplates.OptionsPrefab;
            var ui = options != null ? options.GetComponent<OptionsUI>() : null;
            if (ui != null)
            {
                RangeFrom(Fov, ui.fovSlider);
                RangeFrom(MouseSensitivity, ui.sensitivitySlider);
                var gamepad = ui.gamepadPanel != null ? ui.gamepadPanel.GetComponent<GamepadPanel>() : null;
                if (gamepad != null)
                {
                    RangeFrom(GamepadSensitivityX, gamepad.lookSensitivityXSlider);
                    RangeFrom(GamepadSensitivityY, gamepad.lookSensitivityYSlider);
                }
            }
            Group.PullFromGame(false);
        }

        // ---- Helpers ----------------------------------------------------------------------------------------------

        private static void RangeFrom(FloatSetting setting, Slider slider)
        {
            if (slider != null) setting.SetRange(slider.minValue, slider.maxValue);
        }

        // [CHANGED] The game's sensitivity setters also update the player through SceneContext, which doesn't exist on
        // the main menu (null reference there). Outside a game, store the value only: the game applies it to the
        // player when one spawns (InputDirector.NoteNewPlayer). [SOURCE] InputDirector decompile.
        private static bool InGame => SRSingleton<SceneContext>.Instance != null;

        private static void SetMouseSensitivity(float v)
        {
            if (InGame) Input.MouseLookSensitivity = v; else Input.mouseLookSensitivity = v;
        }

        private static void SetGamepadSensitivityX(float v)
        {
            if (InGame) Input.GamepadLookSensitivityX = v; else Input.gamepadLookSensitivityX = v;
        }

        private static void SetGamepadSensitivityY(float v)
        {
            if (InGame) Input.GamepadLookSensitivityY = v; else Input.gamepadLookSensitivityY = v;
        }
    }
}
