# Core — build, Shared, scaffold

## State
- Solution, `Directory.Build.props` and three empty mods build clean (0 warnings) against the local game install.
- Not yet deployed or load-tested in SRML.

## Decisions
- Target `net472`, read from SRML.dll's TargetFramework attribute.
- Publicizer: `BepInEx.AssemblyPublicizer.MSBuild` 0.4.1 (Q4 = a).
- Deploy flat into `SRML/Mods/`, matching the other installed mods, instead of `Mods/<Mod>/`.
- Code under `src/`; build files, solution and docs at the root.
- `FeatureBase` patches only its own nested `[HarmonyPatch]` classes, because Harmony 2.2.1 has no categories.
- `Log` wraps `ConsoleInstance` and adds a `debugLogging` toggle in each mod's Config.

## Open questions
1. Is `Config` loaded before `PreLoad` runs? `Log.Init` reads `Config.debugLogging` there.
2. Does SRML find `modinfo.json` under the resource name `<Mod>.modinfo.json`? The in-game load test will tell.
3. Where is the SRML log file written?
4. Vortex manages `SRML/Mods/`. Will it object to unmanaged DLLs?
5. Is there a config-changed hook to call `FeatureRegistry.Refresh()` from?
