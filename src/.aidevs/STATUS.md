# Slimecow — Status overview

The project at a glance. **Read this with CLAUDE.md and the design doc every session.** Details, history and plans
live in each area's own status file (below); read the one for the area being worked on. At the end of each slice (or
session): update that area's file, then the one-liners here, then `docs/history.md` (what we did, by day). Facts live in one place only: here is a summary and a
pointer, never the details.

_Last updated: 2026-12-04 (Question numbers restart at 1 each session; Q-numbers in the status files are
history)_

---

## Next session — start here: the Core restructure (in progress)

Mistress designed Core's new folder / class structure (`docs/plan.md` → "Architecture" → "Core folder structure":
tree, rules, class homes). We're rebuilding Core into it **piece by piece, slowly, so Mistress can follow**.

**How it works:**
- All old code sits in `src/SlimecowCore/Legacy/` (not compiled; `[TEMPORARY]` block in the csproj). The game ran
  vanilla from the start; each piece comes back into its new folder.
- Per piece: **audit the file first** (what it does, dead code, coupling, comments, naming, performance) and show
  Mistress → she approves / renames → `git mv` (keeps history) → clean up → build (0 warnings) → commit when she says.
  Testable pieces: she tests, I read the log.
- Deferred items wait in `Legacy/Deferred/` (listed under Rules below). Delete `Legacy/` + the csproj block once empty.

**Done (2026-11-25):**
- `Foundation/Logging/ModLog`, `Foundation/Files/JsonFile` (one-step `File.Replace` save),
  `Foundation/GameLookups/VanillaText` (was GameText; bundle-name constants).
- `SettingsData/`: `SettingTypes/` (Setting base + Action, Bool, Int, Float, String, Enum, Color, KeyBind,
  `IChoiceSetting`), `SettingPlacement`, `SettingExtensions`, `SettingsGroup`, `SettingsRegistry` (was CoreSettings),
  `VanillaOptions` (game profile save / reset), `CoreSettings` (was ModSettings; only the group + Debug logging).
  Settings load / save tested in game: debug logging follows the file, old keys kept.
- Decisions on the way: lookups are `Vanilla`-prefixed; our own-text name still open (Mistress thinks on it);
  no names one character apart (`ColorPreset` / `ColorPresetLibrary`); each feature / screen declares its own
  settings (option 2); setting data never describes its look; file paths via `Path.Combine` + `Path.GetFullPath`.
- `UI/UIStyle/`: `UIStyle` (shared text sizes, layout, corners only), `UISpriteLibrary` (universal, categories,
  **starts empty**, rebuilt as pieces come back) + `UISpriteLoader` + `UISpriteProcessing` (was SpriteLayers).
  Leftovers waiting for their owners: `Legacy/UI/Kit/UiStyleLeftovers.cs`, `Legacy/UI/UISpriteLeftovers.cs`.
- Decisions (details in `docs/plan.md` → "Colours and state colouring"): colours are plain colours ("Pink Slime" is a
  preset name), all named colours incl. screen-specific ones are built-in presets (grouped, some hidden);
  `SlimeColors` dropped; state colours → `UIStateColoring` (derived or explicit; setup step, component only for
  multi-graphic controls); controls name their job, the theme picks the colour; one fixed lighten / darken set;
  surfaces derived by default, overridable; outlines → `UIOutline` add-on; one-element sizes live with the element.
  Open: `TitleSlimecow` rename (was TitleLogo) to confirm.
- `Foundation/TitleScreen/TitleTransition` (was MenuCover), **tested in game**: starts in `Main.Load`, covers with the
  game's loading picture, fades once the MainMenu scene is loaded (it already is at `Load`: SRML loads mods inside
  that scene's load, so its `sceneLoaded` never reaches us). Drawn **behind** the game's logo (TitleUI -1) and
  buttons (MainMenuUI 0) at -2 (Mistress, 2026-11-26): the real logo never moves, no lift or copy needed; the
  buttons may show on top briefly (fine, replaced later); the version text only appears with the menu anyway.
  Open: also on return to the menu from a save (Mistress decides later).
- `Foundation/GameLookups/VanillaSprites` (LoadingImage from the LoadingUI template, no scan); the sprite library's
  source is bundled **or** vanilla (the old "game's as backup" left out for now); first entry `LoadingImage`.
- `UI/UIBehaviors/`: `UIImageFit` (Fill / Fit), `UIStretch` (pin to parent edges, was Kit.Fill).
- **2026-11-26:** `UI/UIBehaviors/UIBounce` (was KitBounce; hover / press / select only, plus per-use `Damping`,
  `Wobble` squash-and-stretch and `Jiggle(strength, delay)`) + `UIMotion` (switch + spring). Intro, visibility check
  and lift wait in `Legacy/UI/Kit/UIBounceLeftovers.cs`. `Foundation/GameLookups/VanillaTitle` (TitleUI canvas +
  logo, owns the "MainMenu" scene name). `Foundation/TitleScreen/TitleLogo`: the game's logo stays and reacts
  (hover 0.97 shrink, press 0.94, damping 8, wobble 0.05; tested, Mistress: "feels right"). TitleTransition's hold
  and fade count capped frame steps (the game draws no frames for a while after Load).
- **Title buttons (2026-11-26, tested):** `SettingsData/ColorPresets/` (`ColorPreset` + Group / Hidden,
  `ColorPresetLibrary`: built-ins Slimes + Vanilla incl. Bubble Pink `EA6191` and White, `Get(name)`; the player's
  presets file + picker lookups wait in `Legacy/Settings/ColorPresetsLeftovers.cs`), bubble sprites in the library,
  `UI/UIElements/UISpriteImage` (sliced sprite + corners) and `UIBubbleButton` (restyles a game button in place),
  `Foundation/GameLookups/VanillaMainMenu`, `Foundation/TitleScreen/TitleButtons` (bubble + UIBounce on every main
  menu button, one frame after Load: heights are 0 at Load). Not yet: language dropdown, "Main Menu Buttons"
  setting / restore; `UIRoundEnds` only if a window resize shows wrong ends.
- **Title entrance (2026-11-26, tested, Mistress's order):** Load → `TitleTransition.Show` (order 1, over the menu and
  3D scene; the game's TitleUI lifted to 2 so the logo never moves; version text hidden, fades in with the fade;
  clicks blocked) → next frame `TitleButtons` styles the buttons, hides them in their intro state, calls `Hide` →
  0.5 s hold, 0.25 s fade → `Faded` event → `TitleLogo` jiggles (0.8) and the buttons pop in 0.04 s apart
  (`UI/UIBehaviors/UIStagger`, was KitStagger; `UIBounce` intro back). No vanilla flash. The `[TEMPORARY]`
  frame-number debug lines are gone (removed 2026-11-26).
- **Title add-ons (2026-11-26, tested, Mistress: "perfect"):** `Foundation/TitleScreen/TitleAddOns` puts Mistress's
  Slimecow (620×112) above "Slime Ra" and Reslimed (720×300, new art) under "cher" as siblings of the game's logo
  (own hover jiggle, the logo's feel via `TitleLogo.ApplyFeel`), pinned to the corners of an invisible frame the size
  of the **drawn** logo art (the game fits the logo to its box height: scale 0.722, not the box width). Scale 1, offsets
  in logo-art px: Slimecow (542, -63) from the art's top-left, Reslimed (-83, -78) from its bottom-right.
  `Foundation/TitleScreen/TitleEntrance` plays the entrance after `Faded`: 0.2 s Slimecow spawns + jiggles, +0.4 s
  logo jiggles, +0.6 s Reslimed, +0.4 s buttons. `UIBounce` fix: a waiting intro and jiggle count down together.
  `Assets/Title` embedded. **Open:** placement is computed once at startup (a live aspect-ratio change on the menu
  won't re-place them; a size-change listener would); all title pieces only run at startup (return to the menu from
  a save: still Mistress's call).
- **Assets cleared (Mistress, 2026-11-26):** `Assets/` keeps only what's in use (the 4 bubble PNGs); new empty
  `Background/`, `Icons/`, `Title/` folders. Art is re-added as each piece returns (old files in git history; their
  names / cutting values in `Legacy/UI/UISpriteLeftovers.cs`). Note: the csproj only embeds `Assets/UI`, `Icons` and
  `Background`, so a new `Title/` needs its own embed line when art lands there.
- **Language selector (2026-11-26, tested, Mistress: "looks good"):** `UI/UIComponents/UILanguageSelector` (shared
  piece, not title-only) styles the main menu's `LanguageRow` dropdown in place: bubble look, UIBounce, Mistress's
  white `UI_Icon_Language` globe and `UI_Icon_DropdownArrow` (Assets/UI). `UIBubbleButton` works on dropdowns too
  (MeshDropdownStyler off, popup list text keeps its colour). **Bubble padding rule (Mistress):** `UIBubbleButton.Pad`:
  16 from each round end, 4 between icons and text, long text auto-shrinks to min 14; every bubble uses it.
  `VanillaMainMenu.LanguageDropdown()`.
- **UI layers + selector canvas (2026-11-26, tested, Mistress: "looks nice"):** Mistress's menu model in
  `docs/plan.md` → "UI layers" (menus stack as layers, never hide the one below; click brings to front; reopen =
  bring to front; Esc closes the top; our own menus replace the game's; same stack in game). `UI/UILayers/
  UILayerCanvas` (bands Background 10, Layers 100–399, Pinned 500, Popups 600, Transition 900; `Create`). The
  language selector is a clone on the Pinned band, bottom right (40 / 80), main menu + paused; pops in one step after
  the buttons (`UIStagger.Play` returns the next delay). **Bubble text size** `UIBubbleButton.TextSize` = 36 for every
  bubble, shrinks to 14; the text box fills the bubble's height (the caption's insets made it smaller). The game's
  links (`ContactPanel`) overlap it: hidden later, with their own menu (Mistress: wait until we have menus).
- **Layer stack + window kit (2026-11-26, tested with temporary test windows on the Mods button):**
  `UI/UILayers/UILayerStack` + `UIMenuLayer` (open / bring to front on click / reopen = front / Esc closes the top),
  `UIDraggable` (header strip; half off screen at sides and bottom, never the top), vanilla sprites by name
  (`VanillaSprites.ByName`, one scan, nothing kept; window / panel / slot / scroll / capsule re-cut; keycap and frame
  buttons bundled), `UIColorShades` (25 / 15 / 60 / 50 / 75), `VanillaFonts`, `UILabel` (white; black on light),
  `UIOutline` (flat white), `UIKeycap`, `UIWindow`, `UIScrollList`, `UICapsuleButton`, `UISlotCard`; `UIBounce` lift +
  visibility check back. All sizes / paddings set with Mistress (plan → "Surface roles", "Spacing rules"; values in
  each element). Text sits on the face above the art's lip (capsule, keycap).
- **Mods menu (2026-11-26, tested, Mistress: "looks and behaves great"):** `UI/UIMenus/UIModsMenu`, the first real
  layer: 1100×680 window "Mods (N)", left a 320 list of mod cards (name centred, version right; selected = Phosphor
  Core yellow), right the info panel (name heading centred, Author / Version / Dependencies, description), footer Open
  Mods / Config Folder; pops in on every open (window, then parts; `UIBounce.AddIntroOnly` for non-buttons). Data from
  `Foundation/GameLookups/SrmlMods` (SRML public API). The main menu's Mods button opens it (`TitleButtons`,
  `VanillaMainMenu.ModsButton`; SRML's listener dropped). The temporary test windows and value dump are gone.
  Known: labels English until Localization.
- **Title replay + loading screens (2026-11-27, tested, Mistress: "looks good"):** `Foundation/TitleScreen/
  TitleSequence` runs the title (transition, logo, add-ons, buttons + Mods hook + selector, entrance) from Main.Load
  and again on every return to the main menu (MainMenu sceneLoaded). Quit has no game loading screen (lesson in
  CLAUDE.md), so the transition provides it. `UI/UIComponents/UILoadingScreen` matches the vanilla layout: picture
  (fill), a random bouncing icon (the game's 13 + its "Icon" animation), "Loading" with our own dots (the game's
  timing), a random tip; auto-save note left out. The transition uses it, and `HookGameScreens` (Main.Load) puts a
  hook on the game's loading screen template so Continue / Load / New Game show ours too (game parts hidden by
  graphic, LoadingUI logic untouched). Lookups: `VanillaSprites.LoadingIcons / LoadingIconAnimation /
  LoadingTemplate`, `VanillaText.RandomLoadingTip / LoadingTextSetup`. **Fixed:** the game's `XlateTextEllipsize` on
  our text broke the profile load (Continue gone, loading stuck); never add the game's Xlate components (CLAUDE.md).
- **Backgrounds (2026-11-27, tested):** Mistress's 12 pictures (`Assets/Backgrounds`, .jpg; `UISpriteLoader` reads
  .png / .jpg) in the library (`UISpriteLibrary.Backgrounds`, `FreeWith` frees a picture with its object).
  `UI/UIStyle/UIBackgrounds`: `Random()` (all 12 incl. Gadgets, no repeat) and `ForTimeOfDay()` (Home, hours 6 / 10
  / 17 / 21; unused until the Options setting). Every loading screen (title transition + the game's) and every title
  visit shows a random one. `Foundation/TitleScreen/TitleBackground` (canvas -2 in the MainMenu scene) switches the
  menu's 3D off (cameras + Art / Slimes / Fallthrough Net / Range Lights) and adds an empty stand-in main camera
  (the menu slimes' CameraFacingBillboard threw 12 NREs per load without one). Setting (vanilla 3D / random / time of
  day) waits for the Options menu.
- **Settings window (2026-11-27, in progress, slices tested):** the main menu's Options button (label kept) opens
  `UI/UIMenus/UISettingsMenu` (1200×720 "Options": main tabs left in "as built" order, game tabs / gap / mod tabs;
  right panel with wrapping subtabs, hidden for one category, and section headers; pages built on first visit per
  open; saves on close). `UI/UIComponents/UISettingRows`: label | 300 control column | reset (Mistress's
  `UI_Icon_RevertArrow`, shown while changed); Bool = Pink Slime checkbox 40 with her `UI_Icon_EnableCheckmark`;
  Int / Float = slider (panel-shade track, Pink fill, Phosphor knob) + value box (game's `SRInputField` under a TMP
  label, wheel steps while editing); choices = `UI/UIElements/UIDropdown` (Phosphor capsule 56, popup list with
  Phosphor Core selected, placed on the root canvas, `AttachList` for game dropdowns). Tabs and subtabs are
  `UI/UIElements/UITabButton` (capsule-button size via shared `UICapsuleButton.Corners / AddLabel`; selected =
  Phosphor Core + 4 px white outline). Settings save only when changed. `[TEMPORARY]` test settings in `CoreSettings`
  (Test tab). Then (2026-11-29): String = `UI/UIElements/UITextBox` (game's `SRInputField` + TMP on top; shared),
  sliders = `UI/UIElements/UISlider` (shared, own value box); Colour = [preset dropdown] / [swatch] [hex], swatch opens
  `UI/UIMenus/UIColorPicker` (layer 640×540: Original / Current, presets, hex, name + Save + hold Delete, RGBA, live);
  player presets back in `ColorPresetLibrary` (`color_presets.json`, group "Yours", built-ins can't be deleted,
  `Changed` refreshes open dropdowns); `UI/UIElements/UIHoldButton` (Boom, 1 s, Mistress's `UI_Overlay_BoomCracks`
  spreading from the centre, shake, big pop; no press tint; its key waits for `MenuKey`). Game pages (slice 3, tested):
  `SettingsData/MainSettings` (General: Manage DLC / About as full-row Pink action buttons opening the game's windows,
  Settings reopens after; Buffer Video. Video: Display = Resolution / Fullscreen pending + Apply → `UI/UIMenus/
  UIConfirmDialog` keep / revert 15 s (`SettingsData/DisplayResolution`, list rebuilt on `SettingsRegistry.Opening`),
  VSync; Quality. Audio volumes), `SettingsData/GameplaySettings` (Interface, Camera; slider ranges read once from the
  game's Options prefab via `Foundation/GameLookups/VanillaOptionsMenu`). The window re-reads game values on open,
  saves the game's profile on close; footer: Reset Options (hold). `UI/UIBehaviors/UICracks` (hold buttons + every
  window's Esc keycap on hover). Vanilla Options button dropped (Mistress). Controls (slice 4, tested):
  `Foundation/Input/MenuKeyLibrary` + `MenuKey` (Menu Back / Proceed / Delete; Back closes the top layer, never while
  typing or rebinding; hold buttons can take a key, picker Delete = Menu Delete; `UIKeycap` small size),
  `UI/UIElements/UIKeySlot` (keycaps full size / Mistress's two-layer mouse / text, click to rebind the game's way,
  right-click clears, 56 tall, slider-track shade), `SettingsData/ControlSettings` (31 options; other mods' keys on
  `Opening`). Temporary test settings removed. **The Settings window is complete.** Open: pause menu opening,
  descriptions as tooltips.
- **After the Settings window (2026-11-29, tested):** language selector uses `UIDropdown.AttachList`; tooltips
  (`UI/UIComponents/UITooltip`: one shared tooltip on the Popups band, panel shade + 3 px white outline, follows the
  mouse; setting descriptions on whole-row hover, descriptions for every game option); About / Manage DLC / the link
  panel / the SR2 advert (setting "Hide Slime Rancher 2 advert", Core + Main Settings → General) hidden on the main
  menu; `UI/UIMenus/UIAboutMenu` (+ `VanillaAbout`: the game's logo, credits, copyright; privacy / Forum / Support) and
  `UI/UIMenus/UIDlcMenu` (+ `VanillaDlc`: items, View in Store / Installed, refresh on open and focus) open on top of
  Options; `Foundation/TitleScreen/TitleVersion` (one line "Slime Rancher v … SRML v …" bottom right; SRML's version by
  reflection, it's internal); "Use Slimecow defaults" (Core → General; `WithSlimecowDefault` / `WithSlimecowKeys` /
  `WithSlimecowPrimary`, Mistress's overrides in Gameplay / Control settings; `HideFromMenu` for Radar / Report Issue);
  Reset per tab ("Reset Control Settings" …).
- **Pause menu, slice 1 (2026-11-30, tested):** Mistress's split: **PauseScreen** (`Foundation/PauseScreen/
  PauseScreen`: the freeze + input lock, later switched by the "Pause When Menu Open" modifier; for now wraps the game's
  pause: `Paused` / `PausedChanged`, `Ready` per game scene, the game's Esc off while our layers are open, unpausing
  closes all layers) and **PauseMenu** (`UI/UIMenus/UIPauseMenu`: Options opens our Settings window; Slimepedia,
  Achievements, Report an Issue, Screenshot hidden). `VanillaPauseMenu` lookups; `UILayerStack.Changed` / `CloseAll`;
  the language selector uses `PauseScreen` (its watcher moved there). `ShowWhen(condition)` on settings (About: main
  menu only). Fixes (Mistress: our code causes no errors anywhere): SRML's NRE on every main menu load (we hid its
  `TitleUI/Watermark` with SetActive; now only its text is off), "Missing translation" warnings (`VanillaText.Get`
  checks `Exists` first). Slice 2 (tested): bubble buttons + UIBounce, popping in (UIStagger `PlayOnEnable`) on every
  pause (also after a game dialog like Emergency Return closes); `VanillaPauseMenu.ButtonColumn`. Slice 3 (tested):
  Save & Quit → "Quit To Menu" (game's click kept, its XlateText removed), a copy "Quit To Desktop" below it
  (`SaveData/GameSession`: `SaveAndEnd` like the game's Save & Quit, `QuitToDesktop`; no confirmation, Mistress).
  Menu bubbles share `UIBubbleButton.MenuWidth` 360 (Mistress's 4-px rule; game: main 350, pause min 480) and
  `MenuSpacing` 8 (pause was 16), main + pause menus + language selector.
- **Namespaces (2026-11-30):** `Slimecow.Core.<TopFolder>`, per-file usings (plan → "Core folder structure").
- **Localization (2026-11-30 / 12-01, slices 1–2 tested; plan → "Localization"):** `Foundation/Localization/`
  `LanguageLibrary` (`Text(key, english)` → `LanguageEntry`, follows the game's language live, `ExportTemplate`),
  `LanguageFiles`, `UI/UIBehaviors/UILanguageText`, `Lang/CoreUITexts` (Core's `core.ui.*`; one class per module and
  area, Mistress). English lives in code (option B). Settings build their keys (`core.ui.settings.<tab>.…`); each key
  row describes its action. Core → Debug → Export Language Template (`Lang/template/core/ui.json`). Slice 3 (tested): every Core
  interface text in `CoreUITexts` (`core.ui.<screen>.…`, placeholders for built-up texts; the game's text still wins
  where it has one), built-in colour preset names translatable (`ColorPreset.DisplayName`), our menu keys use our
  labels; Controls footer legend (`UI/UIComponents/UILegend` + `UI/UIElements/UIMouseIcon`, `SettingsGroup.Legend`;
  full-size icons, Reset's height, 8 inset); `UI/UIComponents/UIToast` (title / description / icon, `UIToastStyle` =
  look + Position + Offset per context, Info / Success / Warning; for later Slimepedia popups and in-game
  notifications); `Foundation/Files/FolderOpener`; Open Language Folder button. 168 texts. Slice 4 (tested):
  players' files `Lang/<language>/**/*.json` (alphabetical, first wins), add-on API `LanguageLibrary.Add` / `AddJson`
  (player wins), Reload Language Files button (toast); every open menu rebuilds in place on a language change
  (`UILayerStack.RebuildAll`, `UIMenuLayer.IsRebuilding`; Settings keeps tab / subtab, picker / dialog / Mods keep
  their state, dragged windows stay). Fonts: the game's `OpenSans SDF` carries Cyrillic / CJK fallbacks, nothing to
  do. Test file `Lang/ru/core/test.json` in Mistress's config. Slice 5 (tested): `game.<bundle>.<key>` entries replace
  the game's own text per language (`Foundation/Localization/GameTextOverrides`: written into the loaded bundle, originals
  restored on reload, visible `XlateText` refreshed; not SRML's TranslationPatcher, it has no language); Export Game
  Texts button (`Lang/template/game/<bundle>.json`, 8 bundles, ~2735 texts, current language). **Localization done.**
- **Fixed 2026-12-01 (tested, quiet):** a Boom slime exploded on the main menu. The game moves the menu's 37 slimes
  out of their (switched-off) group to the scene's top level a frame after we run, so they came back to life.
  `TitleBackground` now also switches off every actor on its own object ("… 37 actors off"). Found with temporary
  probes (scene listing, actor creation, `Identifiable.Awake`), all removed.
- **Title Screen options (2026-12-01, tested, clean log):** section "Title Screen" in Core → General and Main Settings
  → General: **Background** (`TitleBackground`, old key `menuBackground`: Vanilla 3D / Random / Time of Day / one of the
  12 pictures, live on the menu), **Slimecow Signature** (`TitleAddOns`, on / off, live; the entrance closes its gap),
  Hide SR2 advert. Reslimed always shows; bubble buttons / animations have no toggle (Mistress). Button column stays put
  in every mode for now (Mistress: other arrangements later). Fixes on the way: the 3D groups / actors go 2 frames after
  the picture (switched off before their Start, revived slimes threw every frame); one stand-in camera per visit, a
  child of the game's camera, never destroyed (the sea / billboards remember Camera.main). `StringSetting` choice labels
  are translatable (`…option.<value>`).
- **Career profiles (2026-12-01; design: `docs/design.md` → "Core v1 scope" → Career profiles).** Slices (Mistress):
  1 data + save ownership, 2 Continue / Load Game per profile, 3 Career button + profile menu (cards, select /
  create / delete with move-to-Beatrix or hold-delete), 4 first install (Play), 5 achievements per profile (research).
  **Slice 1 (tested):** `SaveData/CareerProfiles/CareerProfile` (fixed id `career-<8 hex>`, profile name free, defaults
  to "First Last" or the first name; last name optional; contact default Casey; icon empty = placeholder) +
  `CareerLibrary` (Beatrix built in, never stored / renamed / deleted; current; `careers.json` in Core's config
  folder). `SaveData/SaveInfo` back from Legacy (only the file; new `profile` field, none = Beatrix; unknown fields kept)
  + `SaveInfoCollector` (SRML save callback; a new game, `AutoSaveDirector.IsNewGame`, goes to the current profile).
  `[TEMPORARY]` test buttons in Core → Debug (Create / Next profile, toast shows the current one), removed with slice 3.
  Icons: placeholders until Mistress's art.
  **Slice 2 (tested):** option C of three (A filter the lists, B move files, C point the folder; pros / cons in the
  session, Mistress picked C): `SaveData/CareerProfiles/CareerSaveFolder`. Beatrix = the game's own save folder,
  untouched; other profiles `SRML/Config/slimecow_core/Careers/<id>/`. Patches on FileStorageProvider: SavePath returns
  the profile's folder only while GetFullFilePath / GetAvailableGames run (ToPath, 13 bytes, may be inlined, so not
  patched; .prf / .cfg stay in the game's folder). Everything follows: Continue, Load Game, New Game, autosaves, SRML's
  .mod, SaveInfo (path built like SRML's). Profiles switch on the main menu only. `RefreshMainMenu` (per visit + per
  switch): the game's Continue is the last played game from the shared .prf, so if it isn't in the profile's folder it
  becomes the newest save there; Load Game hidden with no saves (Mistress).
  **Slice 3a (tested):** `UI/UIComponents/UICareerButton` (top of the column: a menu bubble restyled at 360 × 120;
  icon, "Career Profile" header 18, name 32, stats row icon + number 20 with tooltips; follows CareerLibrary.Changed;
  **open: Mistress is rethinking its texture, the stretched bubble looks poor**), `UI/UIMenus/UICareerMenu` (cards:
  icon, name, "Current", stats; pick + Select), `SaveData/CareerProfiles/CareerStats` (achievements from the game's
  .prf, Beatrix only until slice 5; games per folder). Icons: Beatrix = `Icon_Save_Beatrix`, others the game's Pink
  Slime; stat icons Gold / Pink Plort placeholders. `UILayerStack.Toggle` shared. Fixes: UIBounce's visibility check
  knows stencil Masks (our rounded lists); a restyled bubble copy needs its targetGraphic reset. Play is 1.5× (360 × 84).
  **Slice 3b (2026-12-02, tested):** `UI/UIMenus/UICareerCreate` (Create New in the Career menu): profile name on top
  (empty = "First Last" shown as a faded hint), first name (required, Create greyed without it), last name, Earth
  contact (Casey), icon from the game's save-slot set (`NewGameUI.availIconIds`, stored "game:<id>"). Create makes and
  selects the profile (no New Game yet, Mistress); the Career menu rebuilds with it picked (`UILayerStack.Rebuild`
  public).
  **Slice 3c (2026-12-02, tested):** clicking a card makes it current (no Select); footer Delete (Boom, greyed for
  Beatrix) opens `UI/UIMenus/UICareerDelete`: hold "Delete and Move Saves" (tooltip: to the Beatrix career) / hold
  "Delete Saves Too" (no saves: only "Delete Profile"); toast after. `CareerSaveFolder.MoveToBeatrix` (checks
  everything first, never overwrites; a same-second name clash gets "-<profile id hex>"; SaveInfo owner set to
  Beatrix) / `DeleteSaves`; `GameFolder()` shared with CareerStats. Test buttons removed. Also: Play at 35% below the
  logo; dropdown lists up to 10 rows with UIScrollList's bar when they scroll (all dropdowns).
  **Slice 5 (2026-12-02, tested): Career achievements.** `SaveData/CareerProfiles/CareerGameProfile`: each profile
  has its own game profile (`slimerancher.prf`: achievements + progress, Continue's game, DLC list) in its folder;
  Beatrix keeps the game's. `CareerSaveFolder` redirects only that file (patches on `LoadDataStream` /
  `StoreDataStream`; the .cfg stays shared). Switch: old saved the game's way, new loaded + pushed like at startup; a
  new profile starts empty with the DLC list and gets its file at once; unreadable = `.bak` + empty; deleted profile's
  file goes too (achievements lost, Mistress). Cards / button show every profile's count. Continue per profile follows.
  **Slice 6 (2026-12-02, tested): Ranch achievements.** `SaveData/Achievements/`: `RanchAchievements` (the save's
  earned list + its own copy of the career's counters, JSON in SRML world data; new games / older saves start empty;
  SRML hands a new game the last save's data, so it's reset on IsNewGame), `RanchAchievementTracker` (patches: each
  career counter change runs the game's method again with the ranch's dictionaries swapped in; after the game's
  LateUpdate check, queued achievements the ranch lacks are checked with the game's own trackers; game-mode list =
  exclusions; when the career already had it, the game's popup with a "Ranch Achievement" header),
  `AchievementCounts` (times earned per career, +1 per ranch; `achievement_counts.json` in
  `CareerSaveFolder.DataFolderOf`, Beatrix's in `Careers/beatrix`). An achievement is checked when its counters change.
  Shown later on two Achievements pages (Career menu, expanded later; Slimepedia with Career / Ranch tabs). Future:
  each ranch achievement earns "7Zee Tax Free" profits before cashing out; the popups get restyled.
  **Next:** ask Mistress: slice 4 (first install, Play), Career button texture, the Achievements pages.
- **Game icons in the library (2026-12-02, tested):** `UISpriteLibrary` helpers `VanillaIcon` (game sprite name, all
  by-name entries found in one shared scan, `VanillaSprites.ByNames`; only ours kept), `GameItemIcon` / `GameGadgetIcon`
  / `GameUpgradeIcon` / `GameToyIcon` (the LookupDirector's own lists, no GetIcon error logs). New Game icons (Mistress's
  picks): Story tut_explore2, Rush GOLD_PLORT, Casual iconInstrumentSlimeSing, Adventure HUNTER_SLIME, Vanilla
  iconGordoPink, 7Zee iconPartnerPedia, Health HEALTH_1, Funds iconNewBuck, Slimepedia tut_pedia2, Boots RUN_EFFICIENCY;
  **Vacpack waits for bundled art** (its game icon is in game only). `SaveSlotOption.Icon`, `SaveSlotItem`. Shown:
  option buttons (`UITabButton.SetIcon`), dropdown captions + list rows (`UIDropdown.SetIcons`), entry slots
  (`UINewGamePage.SetSlotIcon`). Icons fill the button face (`UICapsuleButton.FaceHeight`, ~48); entry slots (summary,
  bag, medical) are a face high (`EntryHeight`), text 24. Shared centring `UICapsuleButton.CentreGroup` / `KeepCentred`
  (keycaps, tab icons, captions; re-centres on resize).
- **Export Game Icons (2026-12-02, tested):** Core → Debug button (`Foundation/GameLookups/VanillaIconExport`): every
  loaded sprite as PNG into `Exports/Main Menu/` or `Exports/In Game/` (Mistress's layout; by where it's pressed), in
  Identifiable / Gadgets / Upgrades / Toys (LookupDirector dictionaries, by game id) / Other, plus icons.json and
  index.html. Found: the Secret Styles' icons only exist in game (DLC assets load with a save,
  `DLCDirector.RefreshPackagesAsync`). **Deferred (Mistress, 2026-12-02):** loading them on the menu (test the game's
  own refresh at startup); icons that use them (e.g. game modes) need a fallback anyway for players without the DLC.
- **Background split + Start On Summary (2026-12-02, tested):** Title Screen → **Background Mode** (3D / Static / Random /
  Day Synch, key `titleBackgroundMode`) + **Static Background** (the picture, `titleBackgroundPicture`, greyed unless
  Static via the new `EnableWhen(condition, watched)`: live, a CanvasGroup on the row's control). The retired
  `menuBackground` carries over once (`TitleBackground.CarryOverOldChoice`, `SettingsGroup.TakeRetired`).
  **Start New Game On Summary** (Core → General + Game Settings → Gameplay, default off; `UINewGameMenu.StartOnSummary`).
  `GameplaySettings.Gameplay` = the shared subtab name.
- **Window Back button (2026-12-02, tested):** every `UIWindow` with a footer and a close action has a Boom "Back"
  (200, no cracks) bottom left with the Menu Back keycap (Q; the layer stack reads the key, the button doesn't);
  `back: false` opts out (Confirm dialog: Cancel does it). Keycaps on buttons are shared
  (`UICapsuleButton.AddKeycap` / `AddKey`, centred on the face above the lip; `listen` = the key clicks it while its
  layer is on top): Career menu Delete takes X. Mods folder buttons right-aligned, Create New centred, Settings legend
  after Back, colour picker got a footer (+80 tall), Career Delete hold buttons 260 centred beside Back. Fix:
  `UIBounce.AddIntroOnly` keeps an existing bounce (Manage DLC / About had lost their hover).
- **New Game window (2026-12-02, done; design: `docs/design.md` → "New Game and Load Game" → Layout).**
  Slices (Mistress): 1 shell, 2 Contract, 3 Rancher Information (was Boarding), 4 Bag Check-In + Summary + Start
  (`LoadNewGame` from `Legacy/UI/SaveSetupWindow.cs`, then the Legacy file goes), options remembered per profile
  (`new_game.json` in the profile's data folder; default Story + Adventure + Vanilla). Decisions: page order Contract
  → Boarding → Supplies → Summary; slime look now (Ship theme later); Rush locks difficulty to Adventure for now
  (mode and difficulty decoupled later); Gameplay column has one entry "Vanilla" (= none); start text "Travel To The
  Range". **Slice 1 (tested):** `UI/UIMenus/UINewGameMenu` (+ `UINewGamePage` base) and `UI/UIMenus/NewGame/`
  pages (empty); tabs top, E / Next forward, Q / Back back (closes on the first page; `UIMenuLayer.BackOverride`,
  `UIWindow.Add(onBack:)`), Esc closes; the main menu's New Game opens it (`TitleButtons`). Start greyed
  (`[TEMPORARY]`). `UICapsuleButton.SetInteractable` darkens a keycap with its button (use it for keyed buttons).
  **Slice 2 (tested): Contract** = `UI/UIMenus/NewGame/UINewGameSaveOptions` (Mistress: "Contract" is only the
  player-facing name; internally save slot options): columns 25 / 25 / 50, two equal cells each: Game Mode | Difficulty
  | Description (every pick's description, scrolls), Gameplay | Modifiers (Add Modifier greyed) | Selections (one line
  per pick; room for each line's profit modifier + total later). Entries are tab buttons, text centred (an icon later
  centres with the text as a group). Data: `SaveData/SaveSlot/SaveSlotOptions` (catalogue, stored text ids, texts
  from the game where it has them; Adventure / Vanilla descriptions are placeholders) + `SaveSlotSetup` (picks, rules,
  `ToGameMode`); the window shares one setup with every page. Setting lines (`SaveSlotOption.Breakdown`) not shown
  until mode and difficulty are decoupled. Tabs centred.
  **Slice 3 (tested): Rancher Information** = `UINewGameRancherInfo` (columns 60 / 40; small 18 labels above each
  slot): Trip Sticker (save icon, opens the shared `UI/UIMenus/UIIconPicker`: the game's set as "game:<id>", sources
  change later, the Career window switches to it later) + Trip Name (56 box, 32 text, hover 1.02; 24 max, first free
  "Ranch N"; the game's own errors in Boom red, Next greyed via `UINewGamePage.Problem`) + Rancher Name (from the
  profile; Beatrix's built-in name is now "Beatrix LeBeau"); Emergency Contact (dropdown, 7Zee = a
  `SaveSlotColumn.EmergencyContact` option) + Emergency Contact Perk (None); Medical History: one light slot per entry
  (Health 100, `[TEMPORARY]` fixed; later the max health a new game sets). Taken names read once per open
  (`AvailableGamesByDisplayName`; the game's `DisplayNameAvailable` reads every save per call). `SaveSlotSetup.Changed`,
  `UINewGamePage.Teardown`; `UITextBox.Add` takes height / text size; tabs 240. Open: smaller hover for every text
  box? (yes, 2026-12-02: `UITextBox.HoverScale` 1.02 for all).
  **Slice 4a (tested): Bag Check-In** (was Supplies) = `UINewGameBagCheckIn` (60 / 40): Starting Funds (250,
  `SaveSlotSetup.StartingFunds`, `[TEMPORARY]` fixed) + Equipment (a light slot per item, `SaveSlotOptions.
  StartingEquipment()`: Vacpack, Slimepedia, Standard Issue Boots; icon grid later) | Description (later the
  perks / penalties; placeholder text). New shared `UI/UIComponents/UISlotHeader` (Mistress: the small header above a
  slot, 18 / 22 / gap 4, row with room on its right); the pages' field helpers live on `UINewGamePage`.
  **Slice 4b (tested): Trip Summary** = `UINewGameSummary`: Trip Sticker | Trip Name (centred) | Emergency Contact;
  columns 25 / 25 / 50: Game Mode dropdown + Gameplay buttons | Difficulty dropdown + Modifiers (greyed) | summary
  (scrolls to the bottom): one 40 light slot per pick, a gap, Starting Health / Funds / Equipment ("Standard Issue",
  hover lists the items); hover = description, click does nothing yet (`[TEMPORARY]`; later edits on the spot).
  Tabs: Contract Selection, Rancher Information, Bag Check-In, Trip Summary. `UI/UIMenus/NewGame/UINewGamePage`
  (own file) owns the setup subscription (`OnChange` refresh actions, dropped on close / rebuild) and the shared
  pieces (sticker, trip name, option dropdown / tabs, Add Modifier); edits on any page show on all.
  `SaveSlotSetup.StartingHealth` (100, `[TEMPORARY]`). Shared fixes: `UIBounce.ReleaseHidden` (scroll lists drop the
  hover of lifted parts scrolled out), `UIDropdown` captions centred (arrow room both sides, shrink to fit).
  **Slice 4c (tested):** Travel To The Range (greyed while any page has a problem) remembers the options, closes the
  window (layers outlive scenes) and starts the game the game's way (`GameSession.StartNewGame` →
  `AutoSaveDirector.LoadNewGame`); a refused start reopens the window where it was. Sticker default = the profile's
  career icon when it's a game icon (Mistress), else the game's first. Options remembered per profile:
  `SaveSlotSetup.Recall / Remember`, `new_game.json` in `CareerSaveFolder.DataFolderOf` (picks, contact, sticker; not
  the name). `Legacy/UI/SaveSetupWindow.cs` removed (the Legacy Save Manager still names it). Not applied in game yet:
  starting health / funds (vanilla's anyway), emergency contact, gameplay picks. **The New Game window works.**
  Next (ask Mistress): Edit Save as the Trip Summary, the Career window on `UIIconPicker`, the Ship theme, summary
  slots editing on the spot, first install (Play).
- **Intro skip back (2026-12-02, tested):** `Features/IntroSkip/IntroSkip.cs` (hold any key 0.5 s, or the "Skip New
  Game Intro" setting in Core → General + Game Settings → Gameplay). Details: `status/QoL.md`.
- **Main menu layout (2026-12-01, tested; plan → "Main menu layout"):** `Foundation/TitleScreen/TitleMenuLayout`: at
  game start Play (the menu bubble at double scale, 25% down from the logo) + Quit bottom left; Play pops away
  (`UIBounce.PlayOutro`), the column pops in. Top group (Continue, Load, New Game; Career button next) 24 below the logo
  art, bottom group (Options, Mods, gap, Quit) on the bottom edge; the game's buttons moved into them. Windows on the
  main menu start 24 right of the column (`UIWindow.LeftLimit`); Options / Mods close their window when it's open.
- **Polish (2026-12-03, tested):** Vacpack / Boots icons = Mistress's bundled `Icon_Gear_Vac` / `Icon_Gear_Boots`
  (`Assets/Icons`); Play shows the Menu Proceed keycap E (`UICapsuleButton.AddKey(lip: false)` for bubbles; re-centres
  on a language change via `UILanguageText.Refreshed`); `UIBounce.ReleaseHidden` also drops the selected state and the
  lift at once (Options controls no longer show over the frame after scrolling); Options subtabs 4 per row, width
  worked out from the window; Trip Summary = halves 60 / 40 (sticker + Trip Name over Emergency Contact, then Game
  Mode / Difficulty + Gameplay / Modifiers | the summary list full height); dropdown icon + caption centred between the
  left end and the arrow (`CentreGroup(betweenLimits)`). **Text rule:** every text centres vertically on the font's
  line (`Left` / `Center` / `Right`), never the `Midline` options (they centre on the drawn letters; descenders lifted
  the text).
- **Career stat icons + menu exit (2026-12-03, tested):** Career button / profile cards: achievements `achieveGold`,
  saves `iconSSBlueprints` (`UISpriteLibrary.IconStatAchievements / IconStatSaves`, Mistress's picks). Every menu
  bounces away on close (Mistress, option A of A / B): `UILayerStack.Close` takes the layer off the stack at once, then
  its window (the layer's child with a UIBounce) plays `UIBounce.PlayOutro(bounceFirst: true)`: grow to 1.04 over
  0.08 s, then Play's outro (shrink to 0.9 + fade, 0.15 s); destroyed after. Rebuilds and `Forget` skip it.
- **Sound effects (2026-12-03, tested; Mistress's picks, vanilla clips):** `Foundation/GameLookups/VanillaSounds` (UI
  template cues, cues / clips by name, volume buses; moved from MainSettings) + `VanillaSoundExport` (Core → Debug →
  Export Game Sounds: WAV clips, sounds.json, index.html listening page, the main menu buttons' click setup).
  `Audio/SoundEffectLibrary` (new root folder): each sound = clip names + volume, random (or in order), one runtime
  cue each (a copy of the game's UI Click cue) on our "Slimecow Interface" bus under the click's UI bus; **Interface
  Volume** (Core → General → Audio, shown in Main Settings → Audio). `Audio/SoundEffectTrigger` (hover / press /
  click, `ClickSound(Button)` on the click event so keys click too, `MuteGameClick` turns off the game's
  `UIAudioSource.PlayClick` listener, `QuietPressWhen`). Sounds: Bubble Hover 35% (resource_spawn B01/C01/G01/H01),
  Bubble Press (ranch_upgrade_button_press 01a–c), Button Click (= hover clips, 35%; every other button, checkbox,
  dropdown, list row, slider knob press, Q), Window Close (slime_bounce 01–04; once for CloseAll; a click in the
  same frame is dropped; dropdown lists closed by clicking via TMP's Blocker), Delete Finish (Explode 01/02; every
  hold button), Hold Charge (firestorm_launch 10 / 01, slime_fire_aura_03, random),
  title clicks (logo vo_slime_refreshed 01–09, Slimecow vo_slime_splat, Reslimed awe / fun / jump). Menu toggle
  buttons stay quiet on press while their menu is open (`UILayerStack.QuietPressWhileOpen`). Start-game sound: with the Ship menu theme (Mistress).
- **UI behaviour (2026-12-03, tested):** window cascade order frame (footer + Esc) → tabs → body
  (`UIStagger.MarkGroup`); any click / key during any waiting intro or jiggle (cascades, title entrance) finishes it
  in 0.1 s (`UIBounce.HurrySeconds`, one shared watcher); menu keys press their button like the mouse (down = pressed
  look / hold start, up = click; Q shows Back pressing); Travel To The Range = 0.5 s hold (fill sweep + squish,
  `UICapsuleButton.HoldToConfirm`, only on the Summary); slider knob click + mouse wheel over a slider row steps it
  (`UISlider.WheelOver`); Trip Sticker toggles the icon picker; Esc cancels key rebinding (`UIKeySlot` cancel watch:
  InControl never reports Esc). Career: new profiles start as "Rancher N" (`CareerLibrary.NextRancherName`); delete
  window buttons "Delete and Keep Saves" / "Delete Saves Forever", in the panel.
- **Career Create redone (2026-12-04, tested):** New Game field style: Career Sticker (the new shared
  `UI/UIComponents/UISticker`, which the Trip Sticker uses too: opens / toggles `UIIconPicker`) beside a big Profile Name
  (56 / 32, faded "First Last" hint), First / Last name side by side below; starts on the game's first save icon. **Earth
  contact removed** (Mistress) from the window and the data (`CareerProfile.Contact` gone; old files' "contact" ignored,
  dropped on save). Note: `docs/design.md` (profile creation) still mentions the contact (the theorising session's doc).
- **Window placement + layering (2026-12-04, tested):** `UIWindow.Add` places a new window beside the button that
  opened it (right if it fits, else left; centred on it; the opener = the explicit main menu button, the key-pressed
  selection, or the button under the mouse on the click's frame: the game's input module deselects mouse clicks), else
  as a child (left edge on the parent's centre, top under its header), else centred; kept on screen 24 from the edges
  (`UIWindow.ScreenGap`) and above the language selector (`UIWindow.AvoidBelow`, +8). Parent = the layer the opener is
  in (main / pause menu buttons: none). Closing a parent closes its children (one sound); bringing a window forward
  brings its children along above it. Every window closes at once on a loading screen (`UILayerStack.CloseAllNow`:
  the game's loading screen hook and `TitleTransition.Show`). Career menu: Create New is a card at the top of the list.
  Options header buttons (`UIWindow.AddHeaderButton`): About + Manage DLC (toggle; the General rows are gone; About
  works in game: `VanillaAbout.Remember` keeps the prefab). DLC 960 × 720 ("Included in" in its own wrapping slot),
  About 1000 wide (links in the body, logo padding 24). **Rule (Mistress): every piece of information besides headers
  sits in a slot.**
- **Career edit + button roles (2026-12-04, tested):** Career menu: Create New card (Mistress's `Icon_UI_PlusPink`,
  "Create New" in the header size); Edit (left of Delete, greyed for Beatrix) opens the profile window in edit mode
  ("Edit Career Profile", Save; `CareerLibrary.Edit`, Rename removed); headers First Name / Last Name (Optional) /
  Profile Name. A window's own button closes it again, everywhere (`UILayerStack.CloseIfSameOpener`, in OpenLayer and
  the pickers). New slime presets Tabby / Gold / Rock / Fire / Honey / Rad; capsule buttons by role
  (`UI/UIStyle/UIColorRoles`): Action + Back = Rock, Proceed = Gold (Next / Travel, Create, a dialog's confirm), Edit =
  Rad (Edit, its Save), Danger = Boom. Windows / checkboxes Pink, controls Phosphor, bubbles Bubble Pink unchanged.
- **Reset Achievements (2026-12-04, tested):** back from `Legacy/Deferred` (now empty) as a hold Boom button centred in
  every profile's edit window footer: `CareerGameProfile.ResetAchievements` pushes a fresh `PlayerAchievementsV03`
  into the game and saves it (the current profile, main menu), and deletes its times-earned counts; Continue, DLC list,
  ranch achievements and Steam stay. The window closes, a toast confirms, counts refresh. Beatrix can be edited too:
  names and sticker (her art) greyed, no Save; only the reset works.
  Delete window: "Delete but Keep Saves" / "Delete Saves Forever", a plain note "Kept saves are moved to Beatrix."
  (the red warning dropped, Mistress).
- **Uncommitted at session end:** none (see the last commit).

**Next (path to the title screen):**
0. **Start here next session (2026-12-04):** this session (2026-12-03/04) did polish, sound effects (vanilla clips,
   Interface Volume), UI behaviour (cascade order + hurry, keys press buttons, Travel hold), Career Create / Edit /
   Reset Achievements, window placement + layering, Options header buttons and capsule button roles
   (`UIColorRoles`); all tested and committed. Open from it: a Ship menu theme brings the start-game sound; Fire /
   Honey / Tabby presets have no role yet; the role table could grow to windows / controls (theme setting).
   **Still open: Mistress goes through every use of icons one by one** (send the next instance; add it with `VanillaIcon` /
   `GameItemIcon` / `GameGadgetIcon` / `GameUpgradeIcon` / `GameToyIcon` in `UISpriteLibrary`, or bundled art in
   `Assets/Icons`, named after what it shows when shared). The Starting Equipment summary slot has no icon (Mistress:
   not at this time). Other candidates: Edit Save as the Trip Summary, summary slots editing on the
   spot, first install (Play, Career slice 4), applying the stored-only options in game, Career button texture,
   checking existing windows for information outside slots (Mistress's slot rule; e.g. About's copyright lines).
   **Later: Title Music setting** (Title Screen section): a game music cue loaded on the menu, or Mistress's own .ogg
   (loose file beside the mod, `UnityWebRequestMultimedia` streaming, wrapped in a runtime cue on the Music bus); first
   find what starts the menu's music.
   Older (2026-11-30): more pause menu; **enable / disable
   mods** in the Mods menu (rename the file, on restart; dependants warned, Core can't be disabled); her own
   **loading screens** (e.g. the New Game ship, `docs/design.md`); the **Slimecow side of About** (her title art, our
   credits); or the items below. Slimecow default overrides are added per option as she lists them
   (`WithSlimecowDefault` / `WithSlimecowKeys` / `WithSlimecowPrimary`). Later: `MenuShortcut` / `MenuShortcutKeys`.
1. The elements / behaviors the title buttons need (incl. `UIStateColoring`, `UIOutline`, the colour preset
   library), then the rest of `Foundation/TitleScreen/`. Sprites /
   colours / sizes come back from the leftovers files as each piece needs them.
2. Later: FeatureSystem (with the first feature), `MenuKey` / `MenuKeys` naming (decide when we get there),
   `ColorPresetLibrary` (built-ins → Profiles data; groups + hidden), setting pages, the rest.
Old cleanup findings (dead code, stale comments, the `GameFonts` per-call scan) are handled per file as it comes back.

---

## Before the restructure (still the backlog)

Focus: **SlimecowCore**: the system UI theme (`status/Core.md` → "System UI in slime colours"; roles and colours in
`docs/plan.md` → "UI design") and the Slimepedia (`status/Slimepedia.md`). Architecture: `docs/plan.md`.
**First ask Mistress which is next:**
1. **System UI leftovers:** main "proceed" buttons (white outline idea), Phosphor's role beyond controls, the pause
   menu's layer, other windows' list padding (Save Manager / New Game, like Settings), the unused `UI_UndoArrow.png`;
   later a role-based theme setting (dark mode, slime themes).
2. **Device theme for the Slimepedia:** dark navy screen with cyan / green readouts, green ring = linked (plan).
3. **Slimepedia step 6, extras registry**, built as the general socket pattern (plan → "UI design ... extension
   points").
4. **Game sprites by name** (`UiSprites.Game`, plan → "Asset sources"; planned 2026-11-24), then Mistress's list of
   filter → sprite name (exact / edited). Later: **Career Slimepedia** on the main menu (plan → "Slimepedia: Save
   and Career").
   Missing filter icons (Mistress draws them): Slimes, Caution, Special, Zones, Wild, Ranch, Science, Gadgets,
   Ranch Buildings. Contacts tab later.
5. **Front-end polish:** title in layers (Slime Rancher calm, ReSlimed / Slimecow jiggle) + a real staged menu
   entrance (plan → "Front-end polish"; planned 2026-11-24, waits for Mistress's split title art).
6. **Slimepedia startup** (handheld boot → tablet; plan → "Slimepedia startup"), after the front-end polish.
7. **Save modifiers** registry + first modifier "Pause during menus" (plan → "Save modifiers").
8. Other Core candidates: Copy save, in-game save data (SRML world data), modifier registry + icons on the save card,
   gamepad bindings. Details in `status/Core.md`.
Plan and discuss before each step; commit only when Mistress says so.

Research notes (vac recolour, map zone hover, world building, third person, co-op multiplayer, ambience module):
`status/Core.md` → "Research".

Done 2026-11-23/24: Slimepedia Map inside the device, remembered state, Market (basic); new game intro skip (hold to
skip); plan: UI layers + extension points, theme palettes, slime roles, asset sources; system UI in slime colours
(pink windows with a white outline, Phosphor controls, yellow selected, Boom hold buttons + cracks, slime icons +
Setting Icons, key slots with keycaps / two-layer mouse icons, bounce + lift only when fully visible).

Done 2026-11-22/23 (details in `status/Core.md` and `status/Slimepedia.md`): main menu polish (loading cover,
menu character, static / random / day-sync backgrounds, ReSlimed title, movable column + language selector, menus
visible behind windows, draggable windows, button bounce + staggered intros), Save Manager three-row cards with
per-icon tooltips, Continue save-card tooltip, Slimepedia device (filters, grid, entry pages, Achievements, Map),
KitCascade pop-ins everywhere (Settings pages lazy, no prebuild), KitBounce Lift.

Don't get ahead: discuss and get approval before structural changes.

Rules (details in `status/Core.md`):
- Code lives under `src/`. Area status files live in `src/.aidevs/status/`.
- Debug logging stays on in all mods (`debugLogging` in each `settings.json`) until Mistress decides to ship.
- **In `Experimental/`** (new features start here, debug-only, move to their proper folders once finalized; keep
  this list current): _nothing yet (folder created during the restructure)_.
- **Deferred during the restructure** (in `Legacy/Deferred/`): _empty_ (achievement reset came back 2026-12-04 as the
  Career edit window's Reset Achievements).

## Areas

| Area | State | Status file |
|---|---|---|
| **Core** (hub, shared API, build) | Settings, menus + polish, Save Manager, New Game / Edit Save, Continue tooltip, UI kit motion (bounce, cascade, lift), system UI in slime colours (Pink / Phosphor / Boom) done | `status/Core.md` |
| **Core QoL** (former SlimecowQoL) | FPS Counter, new game intro skip done and tested | `status/QoL.md` |
| **Slimepedia** (Core) | Device rebuilt: filters + grid, entry pages, Achievements, Map inside the device, remembered state, Market (basic) done; next: extras registry | `status/Slimepedia.md` |
| **Ecology / Survival** | **Removed 2026-11-24** (Mistress: finish Core first; modules need a different setup). Code in git history before that date; notes kept in their status files | `status/Ecology.md`, `status/Survival.md` |

## Cross-area decisions

- **SlimecowCore is the hub**: a real DLL with the public shared API; every module depends on it (modinfo
  dependency + load_after). No external dependencies besides SRML. Module division: `docs/plan.md`.
- One Harmony instance per feature so features can be toggled independently.
