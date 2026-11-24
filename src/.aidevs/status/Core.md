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

## UI kit direction (decided 2026-11-21)
- **Rebuild our own UI controls** (Core UI kit) instead of cloning the game's, to avoid game baggage (stylers
  overriding values, XlateText, persistent listeners, InitSelected) and to allow new control types and the HUD rework.
  Cloning stays OK for one-offs (menu buttons).
- **Sprites are bundled** in Core as embedded resources (`src/SlimecowCore/Assets/UI/`, ripped from the game by
  Mistress; committed to the repo). Mistress accepts the takedown risk. 9-slice borders / pixels-per-unit are
  re-applied from exact values read with the UI dump (sprite data section). Missing bundled sprite → fall back to
  the game's sprite of the same name (logged).
- Fonts stay referenced from the game (OpenSans SDF; TMP font assets can't simply be bundled).
- Several dump sprites are Unity built-ins, not the game's: UISprite, Background, Knob, Checkmark, UIMask,
  InputFieldBackground, DropdownArrow.
- **Vanilla button colours** (read from the game's close button): ColorTint transition multiplied with the image
  tint; normal #FFFFFF, hover/selected **#C8C8C8 (78.4 %)**, pressed **#B0B0B0 (69 %)**, disabled #808080, fade 0.1 s.
  Pink button / close tint #EA6191. Constants: `KeyCap.VanillaHover`, `VanillaPressed`, `VanillaDisabled`,
  `VanillaFadeSeconds` (move to a shared UI style file once more controls use them).
- Bundled sprites: `UI/UiSprites.cs` table (kit name = file name, game name, measured 9-slice borders: window, panel,
  slot 28; capsule 115/121/115/90; scroll 39; keycap 16), embedded via SlimecowCore.csproj. `UI/KeyCap.cs`: fixed
  1x/2x/3x keys, label auto-shrinks. The settings window's close button is now a pink clickable **Esc** keycap.
- Settings rows (sub-step 3) work with cloned controls for now; headers bold 34 and rows indented 32; controls fixed
  width. They will move to our own kit controls.
- **UI kit built and in use (2026-11-21):** `UI/Kit/UiStyle.cs` (all look values), `KitBasics.cs` (label, window,
  panel, slot, capsule button, icon button, tab, layout helpers), `KitInputs.cs` (checkbox with overflowing green tick,
  slider with fill tucked under the handle, dropdown with rounded-mask popup, text field), `KitScroll.cs`. The
  settings window uses only kit controls; `UiTemplates` is left for the cloned main-menu button and reading a few
  numbers (canvas scaling, Esc position). Sprite table supports icon crops. Reset = undo-arrow icon, shown only while
  a value differs from its default (`Setting.IsDefault`). Keycap corners halved (`CornersKeycap`).
- **Tooltips (2026-11-21):** `UI/Kit/KitTooltip.cs`, one shared tooltip per canvas; mouse: 0.4 s delay, appears by
  the cursor (doesn't follow), hides on exit; keyboard / gamepad: immediately beside the selected control; flips /
  clamps to stay on screen. `Kit.AddTooltip(go, text, onHover, onSelect)`, `Kit.HitArea(c)`. The settings window's
  description line is replaced by tooltips (whole-row hover, selected controls). No default / range extras (decided).

## Settings UI polish + colour picker (done and tested 2026-11-22)
- **Subtabs / section headers / Debug-last** checked in game.
- **Text boxes are the game's `SRInputField` + legacy Text** (font read from the New Game name box). Why: the game's
  `SRStandaloneInputModule.UpdateModule` deselects any mouse-selected object without a legacy `InputField`, so
  TMP_InputField never got focus; a disabled InputField marker is impossible (one Selectable per GameObject); a
  Harmony patch was rejected in favour of plain text boxes (Mistress). Bonus: Steam on-screen keyboard on gamepad
  (title = the setting's label via TranslationPatcher; untested).
- **StringSetting.WithChoices** → dropdown (FPS font picks from `GameFonts.Names`; stored as the font name).
- FPS counter applies changes in place (no rebuild, never blank). Scroll lists have an invisible hit area (wheel
  works over gaps / headers); transparent hit areas are culled. Rows build fail-soft (`TryRow`).
- Look: pink slider fill (white Slot sprite, `CornersSliderFill`), selected dropdown item pink (no tick).
- **Colour settings:** two lines, `[preset dropdown]` / `[swatch] [hex]`; hex shows alpha only when not opaque.
  Swatch opens **`KitColorPicker`** (one per window): split original/current swatch (click original = revert),
  presets, hex, RGBA sliders in channel colours with value boxes, live apply; closes on Esc / Menu Back / keycap /
  click outside.
- **ColorPresets:** 15 built-ins + the player's own in `SRML/Config/slimecow_core/color_presets.json` (written on
  every save / delete; empty name → "Custom N"; built-in names refused).
- **KitHoldButton:** hold mouse or its key 1 s to confirm; darker fill from the left; darker Small keycap shows
  the key; no press tint. Spacing: `UiStyle.ButtonKeycapInset` / `ButtonKeycapGap`.
- **Menu keys** (`MenuKeys` in `MenuInput.cs`): Menu Back (Q), Menu Proceed (E, unused yet), Menu Delete (X);
  ignored while typing. Settings window: Esc / Back closes the picker first, then the window.
- **Keycaps:** `KeyCapSize.Normal` (52 / font 20) and `Small` (36 / 14), constants in UiStyle (auto-size varied with
  when a key was built). `KeyCap.CloseKey` = the one Esc key for every window.
- **JsonFile:** shared safe read / atomic write (SettingsGroup and ColorPresets).

## Unified Settings window + main menu (done and tested 2026-11-22)
Layout as built: `docs/plan.md` → "Front-end remake" → "As built".
- **Game-backed settings** (`.Bind(get, set)`, `PullFromGame`, saved via `CoreSettings.SaveGameProfileIfChanged`):
  `Settings/MainSettings.cs`, `GameplaySettings.cs`, `ControlSettings.cs`. `ShowIn(tab, subtab, section)` shows a
  module's setting in another tab too (e.g. Survival's Hold to Crouch and Crouch key under Controls → Movement).
- **Display:** `DisplayResolution.cs` (vanilla-style list, Apply button, keep / revert dialog `KitDialog`, 15 s).
  Vanilla fullscreen = borderless (FullScreenWindow). Sensitivity setters NRE on the main menu, so backing fields
  are set there.
- **Reset Options** = hold button in the footer (`AutoSaveDirector.ResetProfile` parts that work on the main menu).
- **Key bindings:** `KeyBindSetting` (two keyboard / mouse slots, reset = the action's defaults, IsDefault compares
  slot by slot by type + name: profile-loaded bindings aren't equal objects), `UI/KeyRebinder.cs` (listen like the
  game's BindingLineUI; Esc cancels; right-click clears, row redraws next frame). InControl is publicized for
  `defaultBindings`.
- **Main menu:** `MainMenuStyle` (bubble layers from Mistress's art: Mask / Shade split at load, see
  `SpriteLayers`), Title choice (`UI_Title_Slimecow`, original's width, top-aligned), column lowered.
- **Language:** `UI/LanguageCorner.cs`: the game's dropdown cloned once onto our own DontDestroyOnLoad canvas
  (sorting 500); shown in the main menu scene and while the pause UI is on (watcher component on `pauseUI`,
  re-checked next frame; it stays on while pause windows hide the PauseMenu object).
- Slider values are text boxes (wheel steps when focused). Labels wrap.

## Pause menu + Settings caching (done and tested 2026-11-22)
- **Pause menu** (`MenuButtons`, "Pause menu" section): bubble buttons (same setting), Settings clone in place of
  Options (opens via `PauseMenu.WaitFor`), Report an Issue + Screenshot hidden, Save & Quit renamed "Quit To Menu",
  new "Quit To Desktop" (`SaveAllNow` + `OnSessionEnded`, quits only if the save worked). Labels English-only.
- **Settings caching** (`UI/SettingsContent.cs`): measured 90 ms (menu) / 260 ms (game) per open, all our build.
  Content built once, hidden on a DontDestroyOnLoad holder, prebuilt at main menu load (first page, then one page
  per frame); `SettingsWindow` is a per-open BaseUI shell the content moves into. Open ~5 ms; last tab kept.
  Rebuilt on language change (selector triggers it) or new other-mod keys. Lesson: Unity skips OnDestroy on objects
  never active, so cached content unsubscribes its rows explicitly (`Discard`).

## Save Manager + New Game / Edit Save (done and tested 2026-11-22)
- **Save Manager** (`UI/SaveManager.cs`, `UI/SaveCard.cs`): replaces Load Game (main menu Load button). Play / Edit /
  hold-to-Delete along the top; cards (big save icon + two rows: name, day, ranch, zones, last played · created /
  mode, money, slimes, discoveries, version), most recent first, click selects (no double-click). Ranch upgrades,
  slimes, zones, created show "–" until Slimecow save data exists. Copy: later.
- **New Game / Edit Save** (`UI/SaveSetupWindow.cs`): one window; two equal columns (Save Name + Save Icon grid |
  Gamemode Description + Gamemode in Adventure [Classic, Casual] / Special [Rush] categories). "To The Ranch!" →
  `AutoSaveDirector.LoadNewGame`; Edit "Save" → `Saves/SaveEditor.cs` (GameV12 read / write via StorageProvider,
  newest save file only, `.sav.bak` only on mode change, allowed-change table: Classic ↔ Casual, Rush locked; future
  Survival / Hardcore rules noted). "Adventure" is shown as "Classic" (`SaveCard.ModeName`).

## Save info for the Save Manager (done and tested 2026-11-22)
- `Saves/SaveInfo.cs`: `<game>.slimecow.json` next to the saves (FileStorageProvider.SavePath), keyed by the game's
  name (save files rotate). Written from SRML's `SaveRegistry.RegisterWorldDataSaveDelegate` (fires on every game
  save; no patch); `SRCallbacks.OnSaveGameLoaded` marks the play-time start. Deleted with the save.
- Values: created (first save), play time (`Time.time` between load and saves: stops while paused), ranch level
  (1 + `ProgressDirector.HasProgress(UNLOCK_OVERGROWTH/GROTTO/DOCKS/LAB)`), zones (1 + Slimepedia REEF, QUARRY, MOSS,
  DESERT, RUINS, WILDS, VALLEY entered), corral slimes (`Identifiable.IsSlime` actors where `CorralRegion.IsWithin`),
  discoveries (Slimepedia unlocked minus `GetInitUnlocked`; saves without info: game count − 26).
- Card: day + 1 (the game counts from 0); right column "play time · last played" / "Created date · version".
  Older saves show "–" until saved once (Mistress: fine).
- Lessons: the Slimepedia starts with the ranch expansions, The Ranch and the Slime Sea unlocked, so it can't measure
  purchases (use ProgressDirector). SRML's own per-save data (`<save>.mod`) is only readable while a game loads, so
  main-menu info needs our own file; Slimecow's in-game state will use SRML world data.

### Next (ask Mistress)
- Options: **Copy** in the Save Manager; Slimecow's in-game save data via SRML world data (modifiers, Survival);
  gamepad bindings; Main Menu remake; maybe hide the language selector on the loading screen. Menu Proceed has no use.

## Main menu polish (2026-11-22, tested)
- **Loading cover** (`UI/MenuCover.cs`): on every MainMenu scene load the game's loading image (`loading_bg`, read
  from `GameContext.UITemplates.loadingUI`'s "Background") covers the screen (overlay sorting 1000) until our menu
  changes are in, min 0.5 s, then fades out 0.25 s; 5 s safety timeout; plain colour if the image is missing. The
  real TitleUI canvas is lifted above the cover (logo can't jump); the version text waits invisible and fades in.
  The title is now swapped at `sceneLoaded` (the original never shows on the menu). The StandaloneStart screen
  before the menu still shows the game's logo (loads before mods; accepted).
- Lesson: don't toggle `CanvasGroup.interactable` and then remove the group: Selectables cache it and stay disabled.
- **Character** (`UI/MenuScene.cs`): Beatrix (`Art/BeatrixMainMenu`) mirrored across the camera's centre plane to
  the left, facing the centre, feet raycast to the ground. Always on. Static background will live here too.
- Title offset was the art's cropping (Mistress's art with ReSlimed on the right lines up); no code change.
- `[TEMPORARY]` scene dump on every scene load in `UiDump.cs` (all roots, cameras / canvases): keep until the
  Static background is done, then delete.

### Next (agreed)
- Button feel: `KitBounce` (hover 1.05×, press 0.95×) on main + pause menu buttons, staggered column fade-in.
- Continue hover → save card as the tooltip (`KitTooltip` shows content).
- ~~Static / Animated menu background~~ (done).
- Dropped: Slimecow-menus fallback, credits corner, gamepad (unless published and requested).

## Static menu background + dropdown fixes (2026-11-22, tested)
- **Menu Background** setting (Animated / Static, default Animated, live; Main Settings → General → Main Menu).
  Static (`MenuScene`): FPSCamera's Camera components off (AudioListener stays: music plays), roots Art, Slimes,
  Fallthrough Net, Range Lights deactivated, `loading_bg` on a canvas at -2 in the MainMenu scene. Back to Animated
  re-enables only what we switched off. Deactivate, not unload (menu scene is unloaded on game load anyway).
  FPS looked unchanged at 144 = V-Sync cap; the gain shows as GPU usage.
- `MenuCover.AddLoadingImage`: shared loading image, crop to fill (AspectRatioFitter EnvelopeParent).
- **KitDropdownPlacer** (all kit dropdowns + attached kit lists): list moved to the root canvas (unclipped), height
  corrected (TMP shrinks a short list ignoring the viewport inset: last row was cut), opens up when it doesn't fit
  below; hides the tooltip. Rule for all dropdowns: up to 5 rows visible.
- **Tooltips:** own canvas at `UiStyle.TooltipSorting` 30001 (above TMP lists at 30000); select-tooltip only for
  keyboard / gamepad selection (mouse clicks flashed it).

## Menu backgrounds + ReSlimed title (2026-11-22, tested)
- Titles moved to `Assets/Background` (embedded with the UI prefix); Title choices: Slime Rancher / Slimecow / ReSlimed.
- **Menu Background** is now a StringSetting with choices (`MenuBackgrounds` in `UI/MenuScene.cs`): Animated,
  Slime Rancher (stored "Static": older files load; the game's `loading_bg`, `UI_BG_Slimes` fallback), Home Dawn /
  Day / Dusk / Night, Random (new pick each menu load, never twice in a row), Day Sync (local time on load: dawn
  06–10, day 10–17, dusk 17–21, night 21–06). Picked once per menu load; the loading cover shows the same image.
- Bundled backgrounds use `UiSprites.LoadUncached` / `Free` (not cached): loaded per menu load, freed on MainMenu
  unload. SlimecowCore.dll is ~5.3 MB with the embedded images.

## Movable menus, windows, save card polish (2026-11-22, tested)
- **MenuPlacement** (`UI/MenuPlacement.cs`): Core → Main Menu sections "Menu Buttons" and "Language Selector" (Core
  tab only): Anchor (Left / Center / Right, along the bottom), Scale 0.5–2, Offset X ±960 / Y ±540 (reference px).
  Baseline 40 px from side / bottom; the shown position is clamped by the *visible* graphics (`Kit.ClampInside`
  with a list), so parts reach the screen edge but never go past; stored offsets untouched. The language
  selector's placement applies in every menu. Replaced `LowerColumn` / fixed corner code.
- **Menus stay visible behind our windows** (`MenuButtons.KeepBehind`): main menu and pause menu stay at full
  brightness, clicks blocked via `CanvasGroup.blocksRaycasts` only; PauseMenu component disabled meanwhile (its
  Update unpauses on Esc); selection restored on close. Game windows (vanilla Options, About, DLC) still hide them.
- **KitDraggable** (`UI/Kit/KitDraggable.cs`, added by `Kit.Window`): drag by the 76 px title strip
  (`UiStyle.WindowTitleStrip`), clamped on screen, back to its placed position on close (opens centred).
- **Half-size art** (Mistress): Window / Panel / Slot PNGs at 50 % → `UiSprites.Entry.ArtScale` 0.5 scales the
  9-slice border and pixels-per-unit (same look). Icons and titles also halved (fitted by aspect, no change).
  `UI_BG_Slimes` removed (Slime Rancher = the game's `loading_bg` only). The game's houseDawn/Day/Dusk/Night are
  only loaded in game (not on the menu), so the Home images stay bundled. New `UI_Frame_Button(.Glow).png` are for
  future buttons (unused).
- **Save card**: column widths measured with TMP (`"999"`, `"9,999,999"`, `"22 Nov 2026 · 1.4.4"`; cached), line
  gap 4; right column = icon + text (Played / Created icons, "Created" word dropped); long names shrink to fit
  (28 → min 18, then "…"); mode text removed (room for modifier icons later); per-icon hover tooltips (Day,
  Ranch expansions, Zones visited, Newbucks, Slimes in corrals, Slimepedia discoveries, Play time · last played,
  Created · game version, mode name).
- `[TEMPORARY]` scene dump removed from `UiDump.cs` (camera / canvas / RawImage details kept in the key dump).

### Next (ask Mistress)
- ~~Button feel~~ (done), ~~Continue → save-card tooltip~~ (done), modifier registry + icons on the save card.

## Save card: three rows (2026-11-22, tested)
- Layout (Mistress): row 1 = save name (from the card's left edge) · Day · Money · [Played] play time; save icon
  (2 rows, 96) under it; row 2 = modifier space · Ranch · Slimes · last played; row 3 = mode (icon + name) · Zones ·
  Discoveries · [Created] date · version. Rows 48, icons 44 (all the same size), ~4 cards visible.
- Stat columns: one measured width per column ("9999" / "9,999,999"); right column right-aligned per row, texts
  shrink to 14 then "…". Name shrinks 28 → 18 (24 characters max).
- Lesson: a cell whose layout group has a flexible child becomes flexible itself unless its LayoutElement sets
  flexibleWidth 0 explicitly; rows with different left parts then misaligned the columns.
- Modifiers (planned): only changed ones, icons hinting direction (+ / −), "+N" chip with a tooltip for overflow;
  modules register them with Core (id, icon, label, default, value format); values from per-save data.

## Continue tooltip (2026-11-22, tested)
- `UI/ContinuePreview.cs`: the main menu's Continue button shows the save it loads
  (`AutoSaveDirector.GetSaveToContinue`) as a display-only save card (`SaveCard.CreatePreview`: no button, no icon
  tooltips, no raycasts), on its own, 1120 wide. Built per menu load, rebuilt when one of our windows closes.
- `KitTooltip` content mode: a trigger's `Content` panel is borrowed into the tooltip (no box) and handed back when
  hidden. Same delay / placement / clamping as text tooltips.
- Since menus stay visible behind our windows, `MainMenuUI.MaybeShowContinue()` is called when they close (the game
  only re-checks Continue when the menu is switched on).
- Lesson: TMP measures ~0 on inactive objects: build measured UI while active (the preview's holder is activated for
  the build and hidden in the same frame); `SaveCard.Measure` only caches real measurements.

## Button feel (2026-11-22, tested: "springy, keep this")
- `UI/Kit/KitBounce.cs` (+ `KitMotion`): damped spring (stiffness 320, damping 18), hover / select 1.05, press
  0.95; intro = CanvasGroup alpha 0 → 1 over 0.15 s while growing from 0.9. Coroutine only while moving; unscaled
  time. `UI/Kit/KitStagger.cs`: plays the intros of all KitBounce below it, 0.04 s apart (values in `UiStyle`).
  Reusable (Mistress: e.g. save icons later).
- Used on: main menu column (intro on `MenuCover.Fading`), pause menu column (intro on each pause), language
  selector (0.2 s after). Setting "Menu Animations" (Core → Main Menu, also Main Settings → General) → `KitMotion.Enabled`.

## Cascades and motion polish (2026-11-23, tested)
- `UI/Kit/KitCascade.cs`: one-per-frame build queue, each item popping in (KitBounce intro); `HoverBounce = false`
  for intro-only items; `Clear()` / `Finish()`. Used by Slimepedia grid tiles, Achievements cards, Save Manager cards,
  Settings pages (headers + rows on first visit; no prebuild any more; visited pages kept; a page left mid-cascade
  is finished at once).
- Replays: Settings pages (KitStagger on each page, PlayOnEnable) and Achievements (on returning to the tab) replay
  the pop-in at `UiStyle.CascadeStep` (1/60 s); animation only, nothing rebuilt.
- `KitBounce.Lift`: while hovered / pressed (and until shrunk back) the element draws on its own override-sorting
  canvas above scroll clipping (save cards, Slimepedia tiles); intro overshoot never lifts.
- Fixes / lessons: a parent's OnEnable runs before its children count as active (`isActiveAndEnabled` false), so
  intros started from it now start in the child's own OnEnable, and KitStagger includes children still switching on.
  Animation steps are capped at 1/30 s per frame (long frames after a scene load skipped the intro). Main menu intro
  waits for the cover fade; pause menu Slimepedia and Achievements buttons hidden.

## Research: ideas Mistress is weighing (2026-11-23, nothing decided)
Theory only, for later planning. Details of each discussion were in chat; the facts worth keeping are here.
- **Vac recolour** (body / trim / glow, separate colours): depends on the vac's materials and shaders. Separate
  materials = direct colour change; one shared texture = a mask texture (Mistress paints) + maybe a custom shader. DLCs
  don't touch the vac (slime cosmetics + home colours only). Next: a `[TEMPORARY]` dump of the vac's renderers,
  materials, shaders and properties; the home chroma decompile to see how the game recolours.
- **Map zone hover**: locked zones show "???"; unlocked show name, known slimes / resources, more info. Zone under
  the mouse: invert MapUI's world→map coefficients (`GetMapPos`, main + desert) and ask the game which zone holds that
  point (needs ZoneDirector / Region / RegionRegistry / PlayerZoneTracker decompiles), or a painted zone mask.
  Slimes / resources per zone: from spawners, a table, or both.
- **World building** (copying game terrain / islands / props, gates, plots, buttons): clones of game objects are
  easy; the work is baked lighting on copies, cell / sector streaming, zone volumes (music, weather, "unknown
  location"), the map (fixed pictures), combining meshes for draw calls, and saving state (gates, plots by ID).
  A build mode (fly camera, palette, place / rotate / scale, JSON layout) is the realistic tool.
- **Third person**: camera (pull back, orbit, wall collision) is medium; vac aiming comes from the camera and must
  move to the player (vac decompile); the body is the hard part.
  - Menu Beatrix (`BeatrixMainMenu`, AnimDump 2026-11-23): **humanoid avatar** `mesh_beatrix_bodyAvatar` (valid),
    root motion on; controller `BeatrixIdle`, one layer, parameter `IdleIndex` (Int); clips only `bea_idle_loop`
    (3.97 s), `bea_idle_fidget_1` (2.50 s), `bea_idle_fidget_2` (3.97 s), all humanoid looping. **No walk / run /
    jump / jetpack.** Parts are skinned meshes (`*_ld`: skin, shirt, jacket, collar, pants, shoes, harness, bandana,
    wrists, hands with 34 bones, hair) plus her own `vac` and `slimepedia` meshes. Head separate
    (`mesh_beatrix_head`, non-humanoid avatar, no blend shapes: expressions are texture swaps,
    `Beatrix_eyes_smile` / `Beatrix_mouth_smile`).
  - So: movement animations must come from outside (humanoid clips in an asset bundle, retargeted by the avatar);
    her idles cover standing; her own vac mesh + Unity IK could aim it.
  - Ranch house copy (`BeatrixWithCamSetup`, AnimDump 2026-11-23): a **prefab loaded in the world scene** (not
    placed), same model and parts, same `BeatrixIdle` controller and the same 3 idle clips. So the whole game has
    only these 3 Beatrix clips. Useful: the prefab is available in gameplay, so a third-person body can be
    instantiated from it (no need for the menu scene).
  - Procedural animation (idea): easy = look-at, vac aiming, hair / bandana spring jiggle, leans, landing dip;
    medium = jump / fall / jetpack / crouch as poses blended by velocity; hard = walk / run (stylised bouncy walk,
    or two outside clips + procedural rest). Built-ins only (no Animation Rigging): `HumanPoseHandler` muscles,
    LateUpdate bone tweaks, Playables graph. Side idea: an in-game pose editor (muscle sliders, JSON).
- **Co-op multiplayer** (the reason for third person; theory, 2026-11-23): co-op on **one ranch**, up to **4 players**,
  **Steam** connection (invites / lobbies) likely, money and upgrades **separate per player** (Mistress).
  - Host-authoritative: the host's game runs the world (slimes, plots, economy, time, gordos) and saves the ranch;
    guests send actions and receive results. Per-player: position, vac contents, energy / health, money, upgrades
    (host keeps each guest's data).
  - Hardest: slime sync (only changes, nearby, a few times a second, smoothed); host keeping several areas loaded.
  - Remote players = Beatrix prefab driven by a replicated player-state struct (position, facing, speed, grounded,
    jetpack, vac, aim); procedural animation fits this.
  - Prior work: an SR2 multiplayer mod exists (design reference only: IL2CPP / MelonLoader). An SR1 one ("SRMP")
    may have existed, unconfirmed.
  - Order: body + procedural animation → network proof (players see each other move) → sync: time / weather →
    doors / plots / money → vac interactions → slimes.
  - **Design now:** a Core **player registry** (local player now, remote later) that modules use instead of the
    game's player directly; per-player state (e.g. Survival needs) belongs to a player; world changes (e.g. Ecology
    sizes) kept as state a host could sync.
- **Better visuals / ambience** (2026-11-23, not now): own module (`docs/plan.md`, SlimecowAmbience, name TBD).
  Mistress's complaints: flat lighting, little glow, few particles, static world; ReShade to be **replaced**.
  - No editor needed (first tier): ambient particles built in code with the game's particle textures (fireflies,
    pollen / dust, leaves, sea spray, embers, cave spores; small emitters around the player, capped), cloud shadows
    (scrolling sun cookie), emission + bloom glow (check camera HDR), time-of-day grading / ambient, ambient sound.
  - Needs Unity 2019.4 editor (Mistress may install it): shader bundles for a post stack (AO, LUT, sharpen, bloom),
    foliage wind, volumetric fog / light. Baked lighting can't be rebaked at runtime.
  - **First: ambient particles** (Mistress). Before starting: `[TEMPORARY]` dump of the gameplay camera's components
    (post stack, HDR), `SRQualitySettings` decompile (in decompiles/), `TimeDirector` decompile.

## System UI in slime colours (2026-11-24, tested)
- Roles and colours: `docs/plan.md` → "Slime roles". Code: `UiStyle` (`PinkBase` / `PhosphorBase` / `BoomBase`,
  `Surface*`, `ColorStates`, `SlimeColors.FromBase`, `ApplySlimeTransition`).
- Windows pink with a 6 px solid white outline (white Panel image + pink "Body" child); panels / rows / fields pink;
  plum `TextDark`; Slimepedia text uses `DeviceText` (old slate) and its own scrollbars (`KitScroll` `device: true`)
  and Esc (`KeyCap.CloseKey(device: true)`). Esc of system windows sits inside the top-right (`CloseKeyInset`).
- Tabs Phosphor; selected = yellow + white outline (two layers). Dropdowns Phosphor with a pink list, current item
  yellow. Sliders / scrollbars: row-pink track, Pink fill, Phosphor handle. Capsule buttons Pink (`CapsuleButton`
  with `SlimeColors`). Checkbox: pink 48 px box with the cropped Pink slime.
- Boom: `KitHoldButton` (cracks from the centre, shake, pop), `KitCracks` (UI_Overlay_BoomCracks tiled at 256 px,
  pinned to the bottom-right, dark shadow, clipped to the host's shape; hover mode for Esc / revert).
- "Setting Icons" (Core → Interface): Slimes (EnableSlime / RevertSlime) or Icons (tick / RevertArrow, no cracks);
  live via `KitIconStyle`. Sprites cropped in the `UiSprites` table.
- Bounce (`KitBounce`) on tabs, buttons, dropdowns, slider / scroll handles, checkboxes (+ icon pop-in), revert,
  text fields. Follows Menu Animations.
- Bouncing system controls use `Lift` (draw over list / frame clipping); the Settings list's clip edge is the panel's
  left edge (padding inside the list). Revert icons hide via a wrapper's CanvasGroup (page replays faded the shared one).
- Key slots: row pink (`SlimeColors.Row`), bounce; keyboard = pink keycaps scaled to fill the slot; mouse =
  `KitMouse`; waiting = Phosphor yellow.
- Mouse icons (`KitMouse`, in KitInputs.cs): Mistress's greyscale `UI_Mouse_Base` + one greyscale click overlay
  (`UiSprites.Mouse*`), all 424² on one canvas, sharing one crop (`MouseCrop`); the base is brightened at load
  (`Process.Brighten`: lightest grey -> white) so tints keep their brightness. Colours per menu in `UiStyle`:
  system = body Pink Highlighted #FF99AF, click white; device (Slimepedia hints) = white body, orange click.
- `KitBounce` animates hover / press / select only when the element is fully inside its clipping list
  (`FullyVisible`, RectMask2D above it); half-scrolled elements no longer lift out over the frame.
- Open: Phosphor role beyond controls; primary "proceed" buttons (white outline idea); unused `UI_UndoArrow.png`.

