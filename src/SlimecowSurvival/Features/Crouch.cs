using HarmonyLib;
using InControl;
using SlimecowCore;
using SRML.SR;

namespace SlimecowSurvival.Features
{
    // [CHANGED] Re-enables the game's built-in (UFPS) crouch with a rebindable key.
    // [SOURCE] The game left vp_FPInput.InputCrouch empty but still calls it every gameplay frame (vp_FPInput.Update);
    //          the Crouching mod hooks the same method. Keybind via SRML BindingRegistry.
    // [PERFORMANCE] One postfix on a method the game already calls each frame; logic in CrouchController.

    /// <summary>Crouch: hold or toggle (config), default key Left Ctrl. Stealth comes later.</summary>
    internal sealed class Crouch : FeatureBase, IPreLoadFeature
    {
        internal const string BindingId = "key.slimecow_crouch"; // [CHANGED] internal: the settings key row finds the action by it
        internal const string BindingLabelKey = "key." + BindingId;
        internal const string BindingLabel = "Crouch";

        public override string Name => "Crouch";
        public override bool ConfigEnabled => ModSettings.CrouchEnabled.Value;

        public void PreLoad()
        {
            CrouchController.Key = BindingRegistry.RegisterBindedAction(BindingId);
            CrouchController.Key.AddDefaultBinding(Key.LeftControl);
            TranslationPatcher.AddUITranslation(BindingLabelKey, BindingLabel);
        }

        protected override void OnDisable() => CrouchController.Reset();

        // [CHANGED] Fills the game's empty crouch-input method. Runs after its pause / input-allowed checks.
        [HarmonyPatch(typeof(vp_FPInput), "InputCrouch")]
        private static class InputCrouchPatch
        {
            private static void Postfix(vp_FPInput __instance) => CrouchController.Tick(__instance);
        }
    }
}
