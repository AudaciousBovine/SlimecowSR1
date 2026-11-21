# Survival — SlimecowSurvival

## Crouch
**State:** done and tested in-game 2026-11-21.

**How:** the game's UFPS crouch (left in, input removed). A postfix on the empty `vp_FPInput.InputCrouch` (called
every gameplay frame after the pause / input-allowed checks) runs `CrouchController.Tick`:
- Hold or toggle (`crouchHoldMode`), key "Crouch" via BindingRegistry, default Left Ctrl.
- `Crouch.TryStart` / `TryStop`, so the vanilla ceiling check (`vp_FPController.CanStop_Crouch`) applies; standing
  is retried until there is room.
- Jump or jetpack stands you up (vanilla `UpdateJumpForceFree` weakens jumps while crouched).
- Camera: `vp_FPCamera.PositionOffset.y × crouchCameraHeight` + `Refresh()` (spring eases), original restored.
- Speed: this frame's `InputMoveVector × crouchSpeedMultiplier` while crouched.

**Config:** `crouchEnabled`, `crouchHoldMode` (false), `crouchSpeedMultiplier` (0.75), `crouchCameraHeight` (0.5).

**Lessons**
- Don't store/restore `vp_FPController.MotorAcceleration`: UFPS state presets rewrite it, leaving a permanent
  slowdown. Scale the per-frame input instead.
- The Crouching mod uses `Crouch.Stop(0)`, which skips the ceiling check. Keep it disabled (same hook).

**Upgrade plan (discussed, not built)**
- CrouchController raises events (`Crouched`, `StoodUp`, `JumpedFromCrouch(time)`, `JetpackFromCrouch(time)`);
  each upgrade is its own feature subscribing to them.
- Crouch jump: extra upward force on `JumpedFromCrouch` via the game's `ForceImpact` message → `AddForce`.
- Jetpack launch: a bigger force on `JetpackFromCrouch`.
- Stats (speed, later stealth) = config base × upgrade bonuses.
- Registered as SRML personal upgrades in PreLoad, one id per tier; needs a shared embedded-PNG icon loader.
- To confirm: how the game checks upgrade ownership; whether modded upgrade ownership is saved automatically.

## Stealth
Later.

## Night Tarr
Later. Mistress is reading up on Tarr lore.
