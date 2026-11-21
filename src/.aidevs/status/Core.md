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
1. ~~Config-changed hook for `FeatureRegistry.Refresh()`~~: solved by the JSON settings' change events.

## JSON settings system (sub-step 1 done and tested 2026-11-21)
- Files: `Settings/Setting.cs` (base + `Setting<T>`), `Settings/SettingTypes.cs` (bool, int, float, string, enum,
  colour), `Settings/SettingsGroup.cs` (one module's `SRML/Config/<id>/settings.json`), `Settings/CoreSettings.cs`
  (all groups, save on quit), `ModSettings.cs` (Core's settings).
- Typed settings with label, description, category, range/step, `Changed` / `AnyChanged` events (handler errors
  caught), `ThrottleSeconds` UI hint. Value reads are plain field reads.
- File: Newtonsoft JObject; missing keys → defaults, unknown keys kept, invalid values → default + warning,
  out-of-range → clamped + warning. Atomic save (tmp + replace). Saved on quit (and later on settings UI close).
- **Unreadable file** (invalid JSON): backed up to `.bak`, defaults for the session, file **not overwritten**.
- One-time `legacy:` import from the old SRML Config fields when no JSON exists. Used for Core, then Core's
  `Config.cs` was deleted so SRML no longer reads its ini (a bad ini value made SRML refuse to load the whole mod).
- Live: FPS counter rebuilds on any look-setting change; `fpsCounterEnabled` → `Features.Refresh()`; debug
  logging switches instantly.
- Decisions: everything live by default (ResizeableSlimes shows live sizing is fine); throttle for costly
  reactions; save on UI close + quit.
- **MenuKey** (`MenuInput.cs`): rebindable keys that also work on the main menu. SRML bindings live in the
  gameplay input set (`SRInput.Actions`; menus use `SRInput.PauseActions`), which doesn't report presses there.
  MenuKey also reads the bound keyboard/mouse keys directly. FPS toggle uses it.

## Next Core steps (agreed order)
1. ~~Settings sub-step 2: Survival and Ecology on JSON settings, Config.cs deleted~~ (done 2026-11-21; defaults,
   no import; Ecology's minScale/maxScale replaced by per-setting ranges 0.25–4; scaling re-applies live).
2. Settings sub-step 3: feature dependencies (`Requires`; runs = own toggle on AND requirements running; never
   changes other toggles; greyed out with a reason in the UI; cycles detected and logged).
3. Settings UI (main + pause menu buttons). Sub-steps: (1) ~~UI dump tool~~ (done: `UiDump.cs`, key "Slimecow: Dump UI
   (debug)", output `SRML/slimecow_uidump.txt`); (2) ~~main-menu button + empty window~~ (done 2026-11-21: `UI/UiTemplates.cs`
   clones the Options prefab's MainPanel, `UI/SettingsWindow.cs` is a BaseUI, `UI/MenuButtons.cs` clones OptionsButton
   after SRML's Mods); (3) setting rows + live apply; (4) pause-menu entry (`PauseMenu.InstantiateAndWait/WaitFor`)
   + keyboard/gamepad navigation; (5) polish (reset, descriptions, restart badge).
4. Save data. 5. Upgrade stations. Event bus only as needed.
