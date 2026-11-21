using InControl;
using SlimecowCore;
using UnityEngine;

namespace SlimecowSurvival.Features
{
    // [CHANGED] Per-frame crouch state: input (hold/toggle), jump/jetpack stand-up, camera height and move speed
    //           (speed scales this frame's move input; no stored speed value).
    // [SOURCE] Input logic mirrors the game's own vp_FPInput.InputRun (hold vs toggle). Camera via
    //          vp_FPCamera.PositionOffset + Refresh() as in the Crouching mod, but restoring stored originals.
    //          Standing up uses Crouch.TryStop so the game's ceiling check (vp_FPController.CanStop_Crouch) applies.
    // [PERFORMANCE] Per frame: one key read and a few bool checks. Component lookups cached per player instance.

    /// <summary>Drives the game's built-in UFPS crouch activity. Ticked from the vp_FPInput.InputCrouch patch.</summary>
    internal static class CrouchController
    {
        public static PlayerAction Key; // set in PreLoad; null if registration failed

        private static vp_FPInput _input;          // player instance the cache belongs to
        private static vp_FPCamera _camera;

        private static bool _wantCrouch;            // desired state; we keep trying to stand while false
        private static bool _applied;               // camera currently in crouch mode
        private static float _originalCameraY;

        /// <summary>Called every gameplay frame (after the game's pause / input checks).</summary>
        public static void Tick(vp_FPInput input)
        {
            if (Key == null || input == null) return;
            if (input != _input) Bind(input);

            var player = input.FPPlayer;
            ReadInput(player);

            // Jumping or jetpacking stands you up so the jump is normal (vanilla weakens it while crouched).
            if (player.Crouch.Active && (player.Jump.Active || player.Jetpack.Active)) _wantCrouch = false;

            if (_wantCrouch && !player.Crouch.Active && !player.Jetpack.Active) player.Crouch.TryStart(true);
            else if (!_wantCrouch && player.Crouch.Active) player.Crouch.TryStop(true); // fails under a ceiling; retried

            SyncEffects(player.Crouch.Active);

            // [CHANGED] Speed via this frame's input instead of MotorAcceleration: InputMove sets the vector fresh
            // every frame just before this runs, so there is no stored value to restore (fixes residual slowdown).
            if (player.Crouch.Active)
                player.InputMoveVector.Set(player.InputMoveVector.Get() * Mathf.Max(0f, Config.crouchSpeedMultiplier));
        }

        /// <summary>Restores the camera and stands up. Called when the feature is disabled.</summary>
        public static void Reset()
        {
            _wantCrouch = false;
            if (_input != null && _input.FPPlayer != null && _input.FPPlayer.Crouch.Active) _input.FPPlayer.Crouch.Stop(0f);
            SyncEffects(false);
        }

        private static void ReadInput(vp_FPPlayerEventHandler player)
        {
            if (Config.crouchHoldMode) _wantCrouch = Key.IsPressed;
            else if (Key.WasPressed) _wantCrouch = !player.Crouch.Active;
        }

        // Applies or restores the camera height when the crouch state changes, however it changed.
        private static void SyncEffects(bool crouched)
        {
            if (crouched == _applied) return;
            _applied = crouched;

            if (crouched)
            {
                if (_camera != null)
                {
                    _originalCameraY = _camera.PositionOffset.y;
                    SetCameraY(_originalCameraY * Mathf.Clamp(Config.crouchCameraHeight, 0.1f, 1f));
                }
                Main.Log.Debug("Crouch on.");
            }
            else
            {
                if (_camera != null) SetCameraY(_originalCameraY);
                Main.Log.Debug("Crouch off.");
            }
        }

        private static void SetCameraY(float y)
        {
            var offset = _camera.PositionOffset;
            _camera.PositionOffset = new Vector3(offset.x, y, offset.z);
            _camera.Refresh(); // camera spring eases to the new height
        }

        // Caches components for a new player instance (a new one exists after each world load).
        private static void Bind(vp_FPInput input)
        {
            _input = input;
            _wantCrouch = false;
            _applied = false; // the new player starts standing with fresh values
            _camera = input.transform.root.GetComponentInChildren<vp_FPCamera>(true);
            if (_camera == null) Main.Log.Warn("Crouch: vp_FPCamera not found, camera change disabled.");
            Main.Log.Debug("Crouch bound to player.");
        }
    }
}
