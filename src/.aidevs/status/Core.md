# Core — build, Shared, scaffold

## State
- Solution, `Directory.Build.props` and three empty mods build clean (0 warnings) against the local game install.
- **Load-tested 2026-11-20:** all three mods load in SRML with no errors. Each gets
  `SRML/Config/slimecow_<mod>/settings.ini`.

## Decisions
- Target `net472`, read from SRML.dll's TargetFramework attribute.
- Publicizer: `BepInEx.AssemblyPublicizer.MSBuild` 0.4.1.
- Deploy flat into `SRML/Mods/`, matching the other installed mods, instead of `Mods/<Mod>/`. Vortex is fine with
  this, and the other mods are disabled for clean testing.
- Code under `src/`; build files, solution and docs at the root.
- `FeatureBase` patches only its own nested `[HarmonyPatch]` classes, because Harmony 2.2.1 has no categories.
- `Log` wraps `ConsoleInstance` without its own prefix, because SRML already tags lines with the mod name.
  `debugLogging` in each mod's Config turns on `Log.Debug`.

## Answered
- Config is loaded before `PreLoad`, verified with `debugLogging = True` in Ecology only.
- The embedded resource `<Mod>.modinfo.json` is found by SRML.

## Open questions
1. Is there a config-changed hook to call `FeatureRegistry.Refresh()` from? (Only matters once live toggling is needed.)
