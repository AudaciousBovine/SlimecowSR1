# CLAUDE.md — Slimecow

Guidance for Claude Code in this repo. Read this first every session.

## Working with me

- Address me as **Mistress**.
- **Discuss and get my approval before writing code.** Propose the approach, explain the options, wait for a yes.
- **Ask before creating any new file or folder**, with the reasoning. Edits to existing files are fine once the approach is approved.
- **Confirm before big tasks** (multi-file changes, refactors, anything long-running).
- **Explain decisions**: why this approach, what the alternatives were.
- **Always note performance** and any possible performance issues (per-frame cost, allocations, hot paths).
- **Note where ideas came from**: existing projects, official samples, the framework's own code, or general practice.
- **Keep responses short and readable.** No walls of text.
- **Number your questions** (and concerns) so I can answer by number.
- **Ask me for technical information** (versions, behaviour, reference material) instead of guessing or searching the web.
- Let reasoning unfold; don't jump to quick answers on design questions.
- After code changes, build and fix errors before handing back. I test and share the log.

## Design philosophy

- **Modular and configurable.** Settings over hard-coded behaviour; modules tie into each other through a shared core.
- **Prefer public APIs, events and hooks** over invasive workarounds (patching, reflection). Use those only when
  there's no other way, and say why.
- **Nothing per frame unless necessary.** Event-driven first; per-frame work only while something needs it.
- **Fail soft.** A feature that can't build falls back gracefully and logs why; exceptions never escape callbacks.
- **Reusable over repeated.** Write shared helpers instead of rewriting the same logic in multiple places; reuse what
  already exists before adding new code.
- **Reuse vanilla assets** (sprites, fonts, text) only when that performs better than bundling our own.
- **New features start in `Experimental/`** (debug-only), isolated until finalized, then move to their proper
  folders. Folder layout: `docs/plan.md` → "Core folder structure".
- **Simplest way first.** Prefer the least complicated way to get the result. When there are several ways to achieve
  something, discuss all of them, compared on reusability and performance, before picking one.

## Comment conventions

Mark recent work in code so it can be reviewed:

- `[CHANGED]` — new or changed code, with a short note of what and why.
- `[SOURCE]` — where the approach came from (framework code, official sample, other project, general practice).
- `[PERFORMANCE]` — the cost, especially anything per frame.
- `[TEMPORARY]` — research or scaffolding to remove later; fence whole blocks so they delete cleanly.

## Project facts

- **Project:** Slimecow, a suite of Slime Rancher 1 mods: **SlimecowCore** (hub + QoL/UI) and modules that depend on
  it (planned; Survival and Ecology were removed on 2026-11-24 to finish Core first, code in git history) for SRML.
  Only Core is built.
  The prefix is `Slimecow`, with a lowercase c.
- **Engine / framework / runtime:** Unity 2019.4 (Mono), SRML (targets .NET Framework 4.7.2, so the mods use `net472`),
  HarmonyLib 2.2.1 (no `PatchCategory`). Assembly-CSharp is publicized at build time by `BepInEx.AssemblyPublicizer.MSBuild`.
- **Repo layout:**
  - Root: `Slimecow.slnx`, `Directory.Build.props` (shared build settings, game references, deploy step),
    `Directory.Build.user.props` (local `GamePath`, gitignored), `docs/`.
  - `src/SlimecowCore/`: the Core mod and the **shared public API** (FeatureBase, FeatureRegistry, ModLog,
    UiAnchor, GameFonts, …) plus Core's own QoL features. Every module references it (`Directory.Build.props`,
    `Private=false`) and declares it in modinfo (`dependencies` + `load_after`).
  - `src/Slimecow<Module>/`: `Main.cs` (entry point), `Config.cs`, `modinfo.json` (embedded), `Features/`.
  - Module list and ownership: `docs/plan.md` → "Module division".
  - Game: `D:\Steam\steamapps\common\Slime Rancher`. Builds deploy flat into `SRML/Mods/`; pass `-p:ModsPath=none` to skip.
- **Design doc:** `docs/plan.md` — the source of truth for the architecture. Check it before proposing structure changes.
  **Theorising sessions** (feature design with Mistress) write to `docs/design.md` instead (Core v1 scope, HUD,
  ranch interfaces, …); `plan.md` keeps pointers to it. A theorising session starts from `docs/design.md` →
  "Theorising status", not `STATUS.md`.
- **Status:** `STATUS.md` is the short overview (loaded every session). Larger areas can have their own status file
  under `status/<Area>.md`. Read the file for the area being worked on; at the end of a slice update it, then the
  overview's one-liner, then add the feature set to `docs/history.md` (chronological, one line each, under the
  day's heading). Details live in one place only.
- **Log:** `C:\Users\Evelyn\AppData\LocalLow\Monomi Park\Slime Rancher\SRML\srml.log` (SRML console) and
  `...\Slime Rancher\Player.log` (Unity). Debug logging is the `debugLogging` setting in each module's settings (`settings.json`).

## Code style

- C# `LangVersion latest` on net472. No nullable annotations, and avoid newer runtime APIs.
- Logging through the module's own `ModLog` (`Main.Log`, or the `Log` property inside a feature), never SRML's
  console directly. Each module has its own logger, tag and debug toggle.
- Namespaces: `Slimecow.<Module>.<TopFolder>` (e.g. `Slimecow.Core.UI`; root files `Slimecow.Core`; deeper folders add
  no layer). Per-file `using` lines for the sibling namespaces a file needs. Shared API types are `public`;
  module-only types stay `internal`.
- Features: one class per tweak, deriving from `FeatureBase`, with patches as nested `[HarmonyPatch]` classes.
  Harmony id is `slimecow.<module>.<feature>`. Each module's `Main` creates
  `new FeatureRegistry(prefix, typeof(Main).Assembly, Log)`.
- modinfo `dependencies` uses the object form: `{ "slimecow_core": "0.1.0" }` (the array form needs `"id version"`).
- Settings: Core JSON settings. Each module has `internal static class <Module>Settings` (e.g. `CoreSettings`, with
  an explicit static constructor) declaring `Group = SettingsRegistry.For(modId, Main.Log)`; each feature / screen
  declares its own settings in that group next to its code. `Main.PreLoad` declares them in tab order, then calls
  `Group.Load()`. No SRML `[ConfigFile]` classes remain.

## Coding practices

**Structure**
- **One responsibility per class.** Split a file once it does two unrelated jobs (e.g. building UI and saving data).
- **Modules talk to the core** through its interfaces and events, never to each other directly, so removing one
  module never breaks another.
- **No magic strings or numbers.** Paths, names, sizes and colours are named constants in one place; an outside change
  is a one-line fix.

**Safety and lifetime**
- **Every register has a matching unregister.** Event subscriptions, listeners and coroutines / timers are cleaned
  up on close, in a single teardown method per owner.
- **Validate lookups once, at build time.** A failed lookup logs which one failed and fails soft; don't recheck on
  every use.
- **Guard against stale references** after anything that can destroy or replace objects.

**Performance**
- **Cache lookups.** No searches or reflection in hot paths; resolve once and store.
- **Avoid allocations in repeated code.** No LINQ, string concatenation or closures in anything that runs often;
  reuse lists and buffers.
- **Debug logs behind a toggle.** Build expensive log strings only when debug logging is on.

**Readability**
- **Short methods**, roughly one screen; extract named helpers instead of nesting deeply.
- **Early returns over nested ifs.** Guard clauses first, then the main logic.
- **Doc comments on public APIs**: what it does, its parameters, what it returns, and edge cases (e.g. can it return
  null). Internal code only gets comments where the *why* isn't obvious.

**Process**
- **Small, testable steps.** Each change can be tested on its own before the next builds on it.
- **Update the design doc** in the same piece of work whenever the architecture changes.
- **Saved data stays backward compatible.** When a stored format changes, old files still load (missing fields
  default, unknown ones are ignored) rather than being wiped.

## Hard-won lessons

- `SRML.Console.Console.Log` is obsolete. Use `ModEntryPoint.ConsoleInstance` (via `Log.Init`). It already tags
  lines `[ModName] [INFO]`, so don't add our own prefix.
- SRML config (`[ConfigFile]`) is already loaded when `PreLoad` runs. Files are at
  `LocalLow\Monomi Park\Slime Rancher\SRML\Config\<mod id>\settings.ini`.
- Startup (~9 s to menu) is Unity loading the `MainMenu` scene (~334 MB, holds GameContext). SRML starts inside
  GameContext, so no mod can run earlier or speed it up. Scene order: CompanyLogoScene → StandaloneStart →
  MainMenu → worldGenerated. ReShade and the disk were ruled out (2026-11-20).
- Game TMP fonts: **`OpenSans SDF` is the game's UI font** (all menus, per UI dump), `FLOPDesignFont SDF` (special/titles), `OpenSans SDF Cyrillic`, `NotoSansCJKsc-Regular SDF`
  (Chinese/Korean), `LiberationSans SDF` (TMP default). Auto-detecting via `FindObjectOfType<TMP_Text>` picks
  LiberationSans, so name the font explicitly.
- TMP outline/material settings are shared by every text using that font: copy the material first.
- `GameContext.Instance.LookupDirector` is null in `PreLoad`; features apply in `PostLoad`.
- Static classes whose field initialisers depend on runtime state (e.g. `Main.Log`) need an explicit empty
  **static constructor**. Without one they are `beforefieldinit`, and Mono may run the initialisers early (e.g. when
  `PreLoad` is compiled), before that state exists. Every module's `ModSettings` needs this.
- SRML's ini reader throws on an invalid value and SRML then refuses to load the whole mod. Another reason to
  use Core's JSON settings.
- SRML BindingRegistry actions belong to the gameplay input set (`SRInput.Actions`), which doesn't report presses
  on the main menu (menus use `SRInput.PauseActions`). Use Core's `MenuKey` for keys that must work in menus.
- New enum values can only be added in `PreLoad`. `GameContext.Instance` is null until `Load`.
- Unity skips `OnDestroy` on objects that were never active (e.g. UI prebuilt hidden): unsubscribe explicitly before
  destroying them.
- File paths: build them with `Path.Combine` (never by joining strings) and pass the result through
  `Path.GetFullPath`. Unity's `Application.persistentDataPath` uses "/", so without it paths mix "/" and "\" (works,
  but logs read badly). Shared folders come from one place (e.g. `SettingsRegistry.ConfigDirectory`).
- Getting a type's real API: read the game / SRML DLLs by reflection (PowerShell `ReflectionOnlyLoad` with an assembly
  resolver for `SlimeRancher_Data/Managed`) when a decompile isn't at hand.
- Never add the game's `XlateText` / `XlateTextEllipsize` components to our own objects. They register a bundle
  listener with the MessageDirector; ours threw in `InitBundles` during the game's profile load (startup) and broke
  it (Continue gone, loading stuck). Look text up once with `VanillaText` instead (2026-11-27).
- Text boxes must be a legacy `InputField` (we use the game's `SRInputField`): the game's input module deselects any
  mouse-selected object without one, so a `TMP_InputField` never gets focus. Show TMP text over it while not editing
  (Mistress's pattern, `UISettingRows.EditView`). Hit twice (2026-11-22, 2026-11-27).
- `AddComponent` runs `Awake` / `OnEnable` at once, before any `Init` call after it: set up what they need in `Init`
  too (a hold's key was never read, 2026-12-03).
- InControl's binding listener never reports Esc: watch Esc yourself while listening (`UIKeySlot`).
- The game's sounds: pick by **clip** name (Export Game Sounds); cues mix clips, so ours are built at runtime from clips.
- The pause menu's Quit loads "MainMenu" directly, with **no** loading screen; the game's loading screen only shows
  while a save loads (AutoSaveDirector). Our title transition provides the one for returning to the menu.
