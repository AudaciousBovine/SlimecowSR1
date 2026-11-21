# Core — SlimecowCore (hub, shared API, QoL/UI)

## State
- **Core step 1 done and tested 2026-11-21:** SlimecowQoL became **SlimecowCore** (mod id `slimecow_core`), and
  the former `src/Shared/` source is now Core's **public API** (namespace `SlimecowCore`). Survival and Ecology
  reference Core and declare it as a dependency. In game: Core loads first, every module logs under its own name,
  FPS counter / Slime Scaling / Crouch all work, 0 errors.
- Core's QoL features: FPS counter (details in `status/QoL.md`).

## Public API (src/SlimecowCore)
- `IFeature`, `FeatureBase` (own Harmony instance, nested `[HarmonyPatch]` classes, `Log` property),
  `FeatureRegistry(prefix, assembly, log)` (scans the module's assembly; `PreLoadAll` / `ApplyAll` / `Refresh`),
  `IPreLoadFeature`, `ModLog` (per-module logger + debug toggle), `UiAnchor` / `ScreenAnchor`, `GameFonts`.

## Decisions
- Target `net472`, read from SRML.dll's TargetFramework attribute.
- Publicizer: `BepInEx.AssemblyPublicizer.MSBuild` 0.4.1.
- Deploy flat into `SRML/Mods/`, matching the other installed mods. Vortex is fine with this; other mods are
  disabled for clean testing.
- Code under `src/`; build files, solution and docs at the root.
- `FeatureBase` patches only its own nested `[HarmonyPatch]` classes, because Harmony 2.2.1 has no categories.
- **Modules reference Core** via `Directory.Build.props` (`ProjectReference`, `Private=false`: Core.dll is only
  deployed by Core) and modinfo `"dependencies": { "slimecow_core": "0.1.0" }` + `"load_after": ["slimecow_core"]`.
  SRML also accepts an array form, but each entry then needs `"id version"` (from the ProtoMod decompile).
- **Per-module `ModLog`** instead of a static logger: a shared static would tag every line as Core and share one
  debug toggle.
- Namespace `SlimecowCore` (matches the assembly and the module naming).
- On the rename, the QoL `settings.ini` was copied to `SRML/Config/slimecow_core/`; old `SlimecowQoL.dll` deleted.
  The old `slimecow_qol` config folder is unused.

## Answered
- Config is loaded before `PreLoad`, verified with `debugLogging = True` in Ecology only.
- The embedded resource `<Mod>.modinfo.json` is found by SRML.

## Open questions
1. Is there a config-changed hook to call `FeatureRegistry.Refresh()` from? Superseded once Core's own JSON
   settings system (with change events) exists.

## Next Core steps (plan as we go)
- Event bus, JSON settings system + settings UI (main / pause menu buttons), save data, upgrade stations.
