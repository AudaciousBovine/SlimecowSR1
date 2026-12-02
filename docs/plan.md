# Slimecow — Slime Rancher 1 Mod Suite (Plan)

## Confirmed environment
- SRML targets **.NET Framework 4.7.2** (`net472`).
- Harmony **2.2.1** (`<Game>/SRML/Libs/0Harmony.dll`). No `PatchCategory` (that's 2.3+), so features patch their nested classes with `CreateClassProcessor`.
- Unity **2019.4**, Mono.
- `SRML.dll`, `InControl.dll`, `Assembly-CSharp.dll`, `UnityEngine*.dll` are in `<Game>/SlimeRancher_Data/Managed/`.
- Mods are DLLs placed directly in `<Game>/SRML/Mods/`, with modinfo.json embedded.
- `SRML.Console.Console.Log` is obsolete. Use `ModEntryPoint.ConsoleInstance` (wrapped by `Shared/Log`).

## Tech stack
- **Game:** Slime Rancher 1 (Steam), Unity, Mono. Game code is in `SlimeRancher_Data/Managed/Assembly-CSharp.dll`.
- **Loader:** SRML: https://github.com/SlimeRancherModding/SRML
- **Patching:** HarmonyLib (Harmony 2), provided by SRML.
- Assembly-CSharp is publicized at build time.

### Asset sources (decided 2026-11-23)
Art comes from three places: Mistress's own drawings, SR1's own assets (and edits of them), and **edits of Slime
Rancher 2 art** (Mistress's choice, risk accepted: a takedown request is the realistic worst case). To keep that
cheap to answer:
- **SR2-derived art stays separate:** its own folder per module (`Assets/SR2/`), never mixed with Mistress's art.
- **Source list:** `Assets/SR2/SOURCES.md` lists each file and the SR2 original it is based on.
- **Swappable:** a takedown is answered by replacing that known set of files. Embedded sprites are looked up by
  file name only (the csproj flattens each `Assets/*` folder to `SlimecowCore.UI.<name>.png`), so a replacement
  with the same name drops in. The first SR2 file needs one `EmbeddedResource` line for `Assets\SR2\*.png`.
- **Credit:** the mod's description says "contains art adapted from Slime Rancher 2 by Monomi Park".
- **Game sprites by name first** (decided 2026-11-24): an SR1 sprite used unedited is not bundled; it is looked up
  by its sprite name at runtime (Mistress has the names). Only edited or own art is bundled, to keep the DLL small.
  - API: `UiSprites.Game(name)` (public, any module). One `Resources.FindObjectsOfTypeAll<Sprite>()` scan builds a
    name → sprite index on the first miss; the index and remembered misses go stale on each scene load
    (`SceneManager.sceneLoaded`), so sprites loaded later (in a save) are found then. At most one scan per scene,
    only when asked; nothing per frame.
  - Missing sprite: warning once per name, returns a bundled **placeholder image** (Mistress's; name to be decided).
  - Duplicate names: first found wins, noted in the debug log. Destroyed cache entries trigger a rescan.
  - Limit: game sprites can be tinted, re-cropped and re-sliced (`Sprite.Create` on their texture) but not pixel-
    processed (game textures aren't readable); art needing mask / shade layers stays bundled.
  - Slimepedia filters: bundled `Icon_Pedia_Filter_<Icon>` → game sprite by name → placeholder.
  - Main menu: only GameContext exists, so only sprites the menu uses plus `LookupDirector` item icons are loaded.

## Mods
Three independent mods with no shared core DLL and no runtime dependencies between them.

| Mod | Features |
|---|---|
| **SlimecowQoL** | UI scaling, extra vac slots via upgrades, VacBack remake |
| **SlimecowSurvival** | VacPac uses energy to suck, separate stamina bar for sprinting, crouch (re-enabled, with stealth), night Tarr |
| **SlimecowEcology** | Global slime scaling (slimes, largos, plorts), and later persistence / hunger / feral / daily spawns |

Custom upgradeable plots are a "maybe, much later" idea.

## Architecture
- SlimecowCore is a real DLL holding the shared public API. Every module references it and declares it in modinfo
  (`dependencies` + `load_after`). Only Core is built for now (modules removed 2026-11-24 to finish Core first).
- Each tweak is a feature (`IFeature` / `FeatureBase`) with its own Harmony instance, so `Disable()` unpatches only that feature.
- `FeatureRegistry` discovers features and enables them based on their settings, switching them live when a toggle
  changes. Features that can't toggle live are flagged "applies on reload".
- Settings use Core's JSON settings (`CoreSettings.For(modId, log)`), not SRML's `[ConfigFile]` (its ini reader
  throws on a bad value and SRML then refuses the whole mod).
- Keys: Core's `MenuKey` for keys that must work in menus (SRML's BindingRegistry only reports presses in
  gameplay); `KeyBindSetting` for rebindable keys shown in the Controls page.

### Core folder structure (designed by Mistress, 2026-11-25; not applied yet)
Target layout for the SlimecowCore restructure. Raw material: `docs/inventory.md`.

```
SlimecowCore/
  Main.cs, modinfo.json, .csproj     the only files at the root
  Assets/                            images (unchanged)
  Lang/                              built-in language files (embedded)
  Profiles/                          presets as JSON data (embedded; players can drop in / save their own)
    InputProfiles/                   DefaultInput
    TitleScreenProfiles/             StaticDaySynch, StaticSlimeRancher, SceneSlimeRancher, SceneVanilla
    SystemMenuProfiles/              SystemMenuVanilla, SystemMenuPinkSlime, SystemMenuDarkmode, ... (= themes)
  UI/
    UIStyle/                         the look: UiStyle, UiSprites
    UIElements/                      single pieces: button, label, slider, checkbox, ...
    UIComponents/                    built from elements: scroll panel, tab bar, card, language selector, ...
    UIMenus/                         actual menus: Settings, Save Manager, Slimepedia, ...
    UIBehaviors/                     Placement (MenuPlacement + UiAnchor merged), Draggable, Bounce, Tooltip, ...
    HUD/                             FPS counter display, health, energy, vacpack, time, money, resources
  Foundation/
    TitleScreen/                     TitleTransition, TitleImage, TitleScene, TitleBackground, TitleButtons
    PauseScreen/                     PauseScreen (the game's pause: freeze, input lock; the modifier switches it)
    Debug/                           UiDump
    GameLookups/                     what the game already has, by name, Vanilla-prefixed: VanillaText (was
                                     GameText), VanillaFonts (was GameFonts), VanillaSprites (game sprites by name)
    FeatureSystem/                   FeatureBase, IFeature, IPreLoadFeature, FeatureRegistry
    Logging/                         ModLog
    Input/                           MenuKey (template), MenuKeys (Back, Proceed, Delete)
    ProfileLoader/                   reads every profile (built-in + player's)
    Files/                           JsonFile (safe JSON read / write for settings, saves, profiles)
  Experimental/                      features being formulated (debug-only); moved to their proper folders once final
  Features/                          Core features, one subfolder each
    Crouch/                          (moves into Core from the removed Survival module)
    IntroSkip/
    FpsCounter/                      the feature / toggle; its display lives in UI/HUD/
    Localization/                    our own strings + players' drop-in language files
  SettingsData/                      the settings system (types, groups, JSON files, colour presets)
  SaveData/                          our per-save info file, save editing (modifiers later), game session
    CareerProfiles/                  CareerProfile, CareerLibrary, CareerSaveFolder (Career profiles; Mistress,
                                     2026-12-01: each profile its own save folder, Beatrix = the game's own)
```

Rules:
- Every class except the entry class lives in a subfolder.
- Folder and class names carry their prefix (`UIStyle`, `UIBounce`) so they read clearly without the parent folder.
- One job per class. Data and logic live outside `UI/`; their screens live in `UI/UIMenus/`.
- No two names that differ by one character (e.g. `ColorPreset` / `ColorPresetLibrary`, not `ColorPresets`);
  `CoreSettings` is renamed `SettingsRegistry` (too close to `ModSettings`).
- No two folders share a name (e.g. `Profiles/` data vs `Foundation/ProfileLoader/`, `Lang/` vs
  `Features/Localization/`).
- Behaviours are separate helpers, mixed and matched per part (e.g. the Pedia mini-map = Draggable + Placement;
  a window remembers its position only if it adds Placement).
- A key only one feature uses lives with that feature; shared menu keys live in `Foundation/Input/`.
- Localization: missing string → English → the key itself. Players' drop-in language files and profiles go next to
  the settings (`SRML/Config/slimecow_core/`), so they survive mod updates.
- The title-screen positions become a `TitleLayout` (loaded from TitleScreenProfiles); the Continue tooltip folds
  into `TitleButtons`.
- TitleScreen is the intended exception: it only exists at startup and the title display, so it stays isolated in
  `Foundation/TitleScreen/` (logic and screen together) rather than built up from shared parts.
- **Namespaces (Mistress, 2026-11-30): two layers, `Slimecow.<Module>.<TopFolder>`**: `Slimecow.Core` (root: `Main`),
  `Slimecow.Core.UI`, `.Foundation`, `.SettingsData`, `.SaveData`, `.Features`; deeper folders add none. Modules the
  same (`Slimecow.Survival.Features`). Each file has `using` lines for only the sibling namespaces it needs (the
  parent's types, e.g. `Main`, are visible without one). The DLL, mod id and `RootNamespace` stay `SlimecowCore`
  (embedded resource names depend on it). Was: one namespace `SlimecowCore` for everything.
- Features with screens split: logic in `Features/<Name>/`, screens in `UI/UIMenus/` (e.g. Slimepedia →
  PediaStartup, PediaCodex, PediaMap, ...). The pause layer is a menu in `UIMenus/`.
- Settings logic and the setting pages (MainSettings, GameplaySettings, ControlSettings, ModSettings) live in
  `SettingsData/`; settings presets, if any, in `Profiles/`.
- The look (colours, shapes per theme) is profile data in `SystemMenuProfiles/`; `UIStyle` holds the code that
  applies it, reading the active profile once into plain fields (no per-use lookups).
- `Experimental/` code runs only while debug logging is on. STATUS lists what is in there.
- Leftovers like `UiTemplates` are sorted chunk by chunk during the refactor.
- **Colours and state colouring** (Mistress, 2026-11-25):
  - A colour is just a colour in code. "Pink Slime", "Boom Slime", ... are only preset **names** in the colour
    picker (built-in presets = the slime bases, replacing the stale vanilla blues).
  - Control state colours are a behavior, `UIStateColoring` (buttons, sliders, dropdowns, fields), in
    `UI/UIBehaviors/`. Per control:
    **derived** (a base colour; hover / pressed / disabled from the standard lighten / darken) or **explicit**
    (given colours per state; vanilla's grey tints are just an explicit set). It fills Unity's `ColorBlock` once
    at build; Unity switches states itself, nothing per frame. Only controls that colour **several graphics**
    (e.g. the tab's white outline, the keycap inside a hold button) get an attached component, which reacts to
    state changes (never per frame).
  - A control names its **job** (role: surface, control, action, danger, ...), never a colour; the active theme
    maps roles to colours.
  - Derived states use **one fixed set of lighten / darken amounts** for now (may move into themes if dark mode
    needs it).
  - Screen-specific colours (device body / screen, filter modes, market trend, picker channels, intro hint,
    map card, ...) are **built-in colour presets** too; their menus look them up once when they are built.
  - Presets have a **group** (e.g. Slimes, Device, Basic; the picker shows them in sections) and can be **hidden**
    from the picker (screen-only colours like the market trend stay stored but aren't offered).
  - Sizes / timings used by one element or behavior live **with that element** (checkbox size, keycap sizes,
    bounce amounts, tooltip draw order, ...). `UIStyle` keeps only what many share.
  - Outlines are an add-on, `UIOutline` (`UI/UIBehaviors/`), for windows, panels, buttons, tooltips, ...
    Options: colour role, width (window 6, tab 3), when (always / only while selected). One extra image just
    behind the part, slightly bigger (the part isn't rebuilt); nothing per frame. **Flat** (Mistress, 2026-11-26):
    the game's window / panel art keeps its shading, but the outline uses a flat white rounded shape (the bubble
    fill), since a tinted shaded shape reads grey.
  - **Sprite library** (Mistress, 2026-11-25; replaces the UiSprites name list; lives in `UI/UIStyle/`): one
    universal library, like the colour library; starts empty and is rebuilt as pieces come back (old entries in
    `Legacy/UI/UISpriteLeftovers.cs`). Each entry: name, **category** (building blocks, icons, overlays, backgrounds / titles; the
    category gives defaults such as 9-slice for blocks, freed-after-use for backgrounds), cutting info (borders,
    crop, art scale, processing) and **source**: either **our PNG packaged in the DLL** or a **vanilla sprite**,
    which the library has `Foundation/GameLookups/VanillaSprites` find (finding game things stays in GameLookups;
    the library only asks). Screens look images up by name once when built. Three
    classes: `UISpriteLibrary` (entries + lookup), `UISpriteLoader` (decode once, cache, free),
    `UISpriteProcessing` (pixel processing for tinting: Mask / Shade / Brighten; was `SpriteLayers`, renamed so it
    isn't confused with real layered art like overlays). Entries are written in code for now; a data file later
    (like the colour presets). **Vanilla sprites are found by name with one scan** (decided 2026-11-26 from a
    probe: `Resources.FindObjectsOfTypeAll<Sprite>()` saw 784 sprites on the menu / 917 in game in ~0.1 ms; cached
    by the library). None of the game's textures are readable, so vanilla entries are only re-cut (own border /
    scale via `Sprite.Create`), never pixel-processed.
    - **From the game** (loaded on the menu and in game): Window `window_layer00`, Panel `window_layer01`, Slot
      `window_layer02`, Scroll handle `scroll_slider`, Scroll back `scroll_back`, Capsule `button_capsule`.
    - **Bundled** (Mistress's copies): Keycap (`ammo_key` isn't loaded on the menu), Frame_Button / ButtonGlow
      (`rancherselect_*` belong to the MainMenu scene; in game they're only leftovers the game may free).
    - A vanilla sprite that isn't found fails soft: logged, the piece falls back to a plain colour.
  - **Surface roles** (Mistress, 2026-11-26): **Window** = the frame of a window; **Panel** = a section of content
    inside it (a window's content always sits in a panel); **Slot** = one piece of content inside a panel (a card, a
    description, a row). Buttons usually sit outside the panel (e.g. the window's footer). **Slots have no fixed
    height**: a slot grows to fit its content (text, icons) plus its padding. Slots have a **fixed 20 curve**
    (Mistress, 2026-11-26): the panel's 28 minus its 8 padding, so the ring between panel and slot stays even.
  - **Spacing rules** (Mistress, 2026-11-26): the gap between an icon and its text is **4 everywhere**; a window's
    header (title strip) and footer are the same height (72); window content keeps 8 from everything around it.
    Element sizes live with each element (UIWindow, UIKeycap, UIScrollList, UICapsuleButton, UISlotCard,
    UIBubbleButton).
  - Surfaces work the same way: panel and row colours are **derived from the window colour by default**, and a
    theme **can set them explicitly** instead.
  - The old `SlimeColors` struct is **dropped** (duplicated `ColorBlock`, misnamed); `ColorStates` and the
    `Apply…Transition` methods fold into the behavior.

### Localization (decided 2026-11-30, reworked 2026-12-01; answers `docs/design.md` → open point "Translation feature")
Our own text (not the game's) goes through keys, so it can be translated without touching code. The mod ships
**English only**; others translate (design.md → "Language").
- **The English lives in code, next to its key** (Mistress, 2026-12-01, option B): one source, nothing drifts, and a
  key that's missing still shows its English (logged). Texts are **declared in one class per module and area**
  (Mistress: one class per area), e.g. `Lang/CoreUITexts` = every `core.ui.…` text:
  `LanguageLibrary.Text("core.ui.pause.quit_to_menu", "Quit To Menu")` → a `LanguageEntry` (`.Value`, `.Format`).
  Main.PreLoad touches each class, so every text is known at startup. `Lang/` holds these classes (namespace
  `Slimecow.Core.Lang`); there are no embedded English files.
- **Keys = where the text is from** (Mistress, 2026-12-01): `<module>.<area>.<…>`, e.g. `core.ui.pause.quit_to_menu`,
  `core.story.letters.…`, `core.pedia.…`. Module first: each module ships its own texts and translators can work per
  module. **Settings build theirs** from their declarations (English label / description stay there):
  `<module>.ui.settings.<tab>.tab` / `.tab_settings` ("… Settings") / `.category.<name>` / `.section.<name>` /
  `.setting.<key>.label` / `.desc` / `.option.<value>` (tab = the group id without `slimecow_`; the game's own pages
  are Core's: `core.ui.settings.main|game|controls`; `<name>` = the English lower-cased, `_` for spaces). Labels the
  game translates (`WithLabelKey`, `WithOptionKeys`) keep the game's text.
- **Template:** Core → Debug → "Export Language Template" writes every text's English to
  `SRML/Config/slimecow_core/Lang/template/<module>/<area>.json` (sorted by key; settings pages never opened
  included). Translators copy it to `Lang/<code>/…`.
- **Translations come in two ways:** drop-in files from players (`SRML/Config/slimecow_core/Lang/`), and a small
  public API for translation add-on mods (`Add(language, entries)`).
- **Drop-in layout:** `Lang/<code>/<module>/<area>.json` (codes as the game's, e.g. `de`), any number of files.
  Same key in several files: files are read **alphabetically, the first one wins**. A player's file beats an add-on
  mod's entry.
- **Language = the game's own** (`MessageDirector`), switching live with it. Menus built per open pick it up by
  themselves; pieces that stay on screen use `UILanguageText` listening to **our own** language event (never the
  game's `XlateText`, CLAUDE.md).
- **Missing text:** current language → English (from code). A key never declared shows itself (logged).
- **All our text gets keys**, including tab, category and section names.
- **Placeholders** `{0}` (as the game's): wherever a sentence holds something that changes ("Mods ({0})",
  "Reset {0}"), so translators can move it. A broken translation falls back to English.
- **Missing or broken texts** are logged once each, in debug.
- **Override the game's own text too** (Mistress, 2026-11-30): dialogue, mail, ... The module part becomes `game`
  and the area the game's bundle: `game.mail.<key>`, `game.pedia.<key>`, `game.ui.<key>` (bundles: ui, pedia, actor,
  mail, achieve, tutorial, exchange, global). `GameTextOverrides` writes them into the loaded bundle
  (`ResourceBundle.dict`) after every bundle reload / Reload, remembers the game's text to undo removed overrides, and
  refreshes visible `XlateText`. Not SRML's `TranslationPatcher` (no language: it would change every language).
  Core → Debug → Export Game Texts writes the game's texts (current language) as `Lang/template/game/<bundle>.json`.
- **The game's own text** otherwise stays with `VanillaText` / `WithLabelKey` (its translations, by its keys).
- **Names and places (Mistress):** `Foundation/Localization/`: `LanguageLibrary` (`Text`, `Get`, `LanguageChanged`,
  `ExportTemplate`; follows the game from Load), `LanguageEntry`, `LanguageFiles` (template now, drop-ins later);
  `UI/UIBehaviors/UILanguageText`; `Lang/<Module><Area>Texts`. Replaces the plan's `Features/Localization/`.
- [PERFORMANCE] Declaring: one dictionary insert per text (startup; settings on first use). `.Value`: one lookup.
  Refreshes only on a language change; the export only on request. Nothing per frame.
- [SOURCE] General i18n practice (key → string tables with an English fallback); the game's own bundles
  (`MessageDirector`, `bundle.Exists` / `Get`).
- **Live update (Mistress, 2026-12-01):** a language change (or Reload) rebuilds every open menu in place
  (`UILayerStack.RebuildAll`); menus keep their state. Fonts: the game's UI font already falls back to its Cyrillic
  / CJK fonts, so our labels need no per-language font.
- **Slices:** 1. library + the pause menu's quit labels, live switch; 2. English in code, text classes, settings'
  keys, template export; 3. the remaining texts, legend, toast; 4. drop-in files + add-on API, Reload, live
  rebuilding; 5. overriding the game's text, Export Game Texts. **All done (2026-12-01).**

## SRML patterns (from decompiling VacBack/BackpackMod)
- **Entry point:** `ModEntryPoint` with `PreLoad()`, `Load()`, `PostLoad()` and `Update()`.
  - `PreLoad`: registration. This is the only place you can add new enum values, and `GameContext.Instance` isn't set yet.
  - `Load`: `GameContext.Instance` is available.
  - `PostLoad`: everything is registered, so you can modify existing objects.
- **modinfo.json:** `id`, `name`, `author`, `description`, `version`, `dependencies`, `load_after`, `load_before`.
- **Config:**
  ```csharp
  [ConfigFile("settings", "CONFIG")]
  internal static class Config { public static int slotCount = 50; }
  ```
  Unknown: whether SRML has an in-game config editor.
- **Keybinds:**
  ```csharp
  var action = BindingRegistry.RegisterBindedAction("key.myaction");
  action.AddDefaultBinding(Key.B);
  TranslationPatcher.AddUITranslation("key.key.myaction", "My Action");
  // in Update(): if (action.WasPressed) { ... }
  ```
- **Personal upgrades:**
  ```csharp
  LookupRegistry.RegisterUpgradeEntry(Ids.MY_UPGRADE.Define(icon, price));
  PersonalUpgradeRegistry.RegisterDefaultUpgrade(Ids.MY_UPGRADE);
  TranslationPatcher.AddPediaTranslation("m.upgrade.name.personal.<x>", "Name");
  TranslationPatcher.AddPediaTranslation("m.upgrade.desc.personal.<x>", "Description");
  ```
- **Other registries:** AmmoRegistry, SlimeRegistry, PurchasableUIRegistry, PediaRegistry, MailRegistry, GadgetRegistry.
- **Callback:** `SRCallbacks.OnSavedGameLoaded`.
- **Save data:** `SRML.SR.SaveSystem` exists. Unknown: whether it supports general custom save data.
- **AssetsLib** (separate library mod): `UIUtils.CreateSelectionUI` / `CreateInventoryUI`, `TextureUtils.LoadImage`. Using it would add a dependency.

## VacBack remake notes
- Keep the fake `PlayerState.AmmoMode` approach (real `Ammo` inventory, slot limits, emotion data).
- Fix:
  - One inventory screen instead of three menus. Click to move, quickmove key for a whole stack.
  - Replace the save hack (`AmmoDataToSlots` / `AmmoDataFromSlots`, `count = -123`, bit-cast floats) with SRML save data if possible, otherwise a clean, null-safe format.
  - Null `persistl` dereference.
  - Off-by-one in the truncation `RemoveRange`.
  - Never delete items when the slot count drops. Keep extras in an overflow list.
- Tiered upgrades.

## Slime Scaling notes (Ecology)
- Three global scales: slimes, largos, plorts. No per-type, random or Gordo scaling.
- Applied when a slime spawns. No per-slime state, so nothing to save.
- Scale Rigidbody mass with size. Clamp sizes to a min/max in config.
- Keybinds (if any) go through BindingRegistry.

## Roadmap
1. ~~Scaffold monorepo~~ (done; empty mods load in SRML)
2. ~~Slime Scaling in SlimecowEcology~~ (done)
3. ~~FPS counter in SlimecowQoL~~ (done)
4. ~~Crouch in SlimecowSurvival~~ (done)
5. ~~Core step 1: SlimecowQoL → SlimecowCore with the public shared API; modules depend on it~~ (done)
6. **Core restructure** (in progress; comes first): `STATUS.md` → "start here".
7. **Core v1** (scope set by Mistress, 2026-11-25): `docs/design.md` → "Core v1 scope".

## Vision (theorising, 2026-11-21; nothing decided for implementation yet)
Mistress's focus: **gameplay and progression**, more ways to earn, spend and specialise. Few or no external
dependencies: anything other mods normally pull in (UpgradeTabs, AssetsLib) is built into Core instead.

### Architecture direction
- **Core** = quality of life + interface + module communication hub (like Mistress's other projects).
  All modules plug into Core and use its shared helpers. Absorbed SlimecowQoL (Core step 1, 2026-11-21).
- Core provides: event bus, settings system with **its own settings UI**, reworked and more customisable game UI
  with easier navigation, the shop and upgrade framework (incl. a "requirement" hook other modules answer),
  save data, icon loading. XP/levels/perks live in Leveling, not Core.
- Modules publish events and register content through Core, never call each other. Removing any module breaks
  nothing; its events just go unheard and its requirements stop applying.
- Settings: **JSON** via Newtonsoft.Json (already shipped in `SRML/Libs`, no new dependency). Settings UI opens
  from a button in the **main menu and pause menu**. Build order: **Core first**.

### Module division (decided 2026-11-21)
| Module | Owns |
|---|---|
| **SlimecowCore** | Hub (event bus, settings + settings UI, save data, UI kit, icons), shop + upgrade framework, QoL + UI: FPS counter, HUD scale/colour/position (incl. new stamina / shield / status bars), popup control, UI hierarchy dump. Absorbs SlimecowQoL. |
| **SlimecowSurvival** | The rancher's body: **organic stats** (stamina, health), **needs** (hunger, fatigue, eating at home), statuses (heat, cold, wetness, radiation), movement (crouch, crouch-jump). Reports crouching / moving quietly via Core. |
| **SlimecowVacpack** | The suit: **vacpack stats** (energy, shield), the **gear system** (equipment, modules, budget; see "Gear"), VacBack remake (hotbars), vacpack energy use, jetpack launch. |
| **SlimecowEcology** | The wild: zone populations, persistence, emergence limit, species behaviour, sleep, **stealth detection** (reads the player's crouch / quiet state), wild Gordos, Tarr (origin, dormancy, mitosis, night strength), scarcity cycle, Slime Scaling. |
| **SlimecowWeather** | Environment: per-zone weather (re-enable vanilla rain / storms), fog, moon phases and night darkness. Others read it via Core (Ecology for Tarr / slimes, Production for rain-watered gardens, Survival for statuses). |
| **SlimecowRanching** | Ranch slimes: **taming (all of it; Ecology reads it for wild slimes)**, corral Gordo breeding, Gordo Snare tiers, new slime emotions (extend vanilla; check how emotions are saved). |
| **SlimecowConstruction** | Grid building zones, placing buildings on plots, merging, expansions unlocking zones (new games only). |
| **SlimecowFacilities** | Plot upgrade tiers and new branches (garden, coop, corral, silo), late-game resources in upgrades, swapping receptacle sides (Management tab). |
| **SlimecowMaintenance** | Upkeep and running costs. |
| **SlimecowAutomation** | Plot linking (adjacent, instant) and automation (the way out of chores). |
| **SlimecowProduction** | Quality tiers for crops and chickens, feed processor, coops consuming feed. |
| **SlimecowEconomy** | What can be sold (plort market + category button), market fluctuation / saturation, temporary price locks, contracts, licences; can ask Leveling for level gates via Core. |
| **SlimecowLeveling** | Skills (Ranching, Cultivation, Exploration, Mercantile), XP from everyone's events, levels, perks, prestige, overall level, level gating. |
| **SlimecowAmbience** (planned 2026-11-23; name TBD, or SlimecowVisuals) | Look and feel: ambient particles (zone / time / weather aware), glow (emission + bloom), time-of-day lighting and colour grading, cloud shadows, ambient sound layers; later (needs the Unity 2019.4 editor) a custom post stack replacing ReShade, foliage wind, better AO. Reads weather / time via Core; fog and night darkness stay with SlimecowWeather. |

### Player stats: body vs suit (decided 2026-11-21)
| | Organic (Survival module) | Vacpack (Vacpack module) |
|---|---|---|
| Stat 1 | **Stamina**: sprinting, jumping | **Energy**: vacuum, jetpack, pulse |
| Stat 2 | **Health** | **Shield**: absorbs damage before health; **recharges by drawing energy** |
| Improved by | Leveling perks, consumables (getting fitter) | Purchases (better gear) |

- Vanilla energy currently pays for sprint and jetpack; stamina takes over movement so energy is purely suit power.
- **Statuses** show in the **Effects HUD** (see `docs/design.md` → "HUD", 2026-11-25; replaces reusing the vanilla radiation bar):
  radiation, heat, cold, wetness.
  - **Heat / cold:** slow stamina regeneration; at maximum, regeneration stops and the player takes damage.
    Neither drains stamina directly.
  - **Wetness:** speeds up cold and cools heat.
  - **Radiation** (0–200%), decays **very slowly**:
    - 0–100%: max health shrinks **gradually**, reaching −75% at 100%.
    - 100–200%: nothing visible happens (a false sense of security); the build-up past 100% is **hidden**.
    - 200%: **instant death**.
    - Cures: **sleeping** reduces it; **bathing in Ancient Water** removes 50%, once per day.

- **Fatigue** (0–200%, like hunger): based on **hours you can stay up** (e.g. 32); fatigue % = hours awake ÷
  allowed hours. 0–100%: no effect; 100–200%: max stamina shrinks **gradually to 25%**. Sleeping
  resets it. Leveling perks and Vacpack upgrades extend the allowed hours (frame those as
  the suit helping the body, e.g. a stimulant injector).
- **Hunger** (0–200%): 0–100% builds up with no penalty (100% = hungry); 100–200% **reduces max health
  gradually, up to −75% at 200%**.
  - **Max-health reductions apply in sequence:** hunger first, then radiation. Example: 100 health, hunger 200%
    (−75%) → 25, radiation 100% (−75%) → 6.25 → **6**. Worst case ≈ 6% max health (natural floor).
- **Eating at home** (no consumable items needed):
  - A **pantry receptacle** near the house, filled with food.
  - House menu **Cook** button: uses supplies, fills hunger, **buffs scale with ingredient diversity** (quality
    tiers could strengthen them).
  - House menu **Takeout** button: spend newbucks instead (convenience + money sink).
- **Ranch home upgrades** (ideas): pantry capacity, kitchen (buff strength / duration), bed (stronger sleep
  recovery: fatigue, radiation), bath with Ancient Water (radiation cure at home).

### Core upgrade stations (decided 2026-11-21)
_Roles updated 2026-11-25: see `docs/design.md` → "Ranch interfaces"._
- Core owns several **upgrade stations**; modules register upgrades to a station by ID.
- A station is **visible and enabled only while at least one module registers an upgrade to it**; otherwise hidden.
- Stations: **Personal / Vacpack** (the existing upgrade spot), **House** (beside the house: home upgrades),
  **Market** (beside the plort market), **Ranch** (per ranch area, see below).
- **Ranch upgrades are per ranch area.** Expansion areas reuse their vanilla **unlock terminals** as that area's
  upgrade station once unlocked (the terminal is otherwise idle). The **main ranch area** gets a new terminal
  **opposite the existing upgrade spot, on the other side of the stairs**. Fits Construction's per-area zones.

### Ranch interfaces (2026-11-25)
_Moved to `docs/design.md` → "Ranch interfaces"._

### World hologram spots (2026-11-25)
_Moved to `docs/design.md` → "World hologram spots"._

### Gear: equipment and modules (theorising, 2026-11-21)
_Core's part vs the gear module: see `docs/design.md` → "Upgrades" (2026-11-25)._
**Replaces vanilla personal upgrades entirely.** Upgrades are bought as **module items** and fitted into equipment.

**Equipment pieces** (physical gear the rancher carries; models don't change). Each piece has **native stats** and
a number of **module slots** set by its tier; better pieces are separate items you equip.

| Piece | Holds |
|---|---|
| **Vac gun** | Suction speed, suction energy drain, pulse, quick move, liquid vac, velocity, Minimizer, Tarr compatibility, Gold/Lucky compatibility |
| **Core** | **Generators** and **Processors** as items; several of each stack. They share the Core's slots (power vs processing is the Core's trade-off) |
| **Pack** | **Bay modules**, which create slots for **tanks** (item tank, liquid tank, secure tank); auto loader, extended loader |
| **Boots** | Jump boost, stamina cost reduction, sprint speed, movement speed |
| **Jetpack** | Acceleration, energy cost reduction, speed, height, jetpack jump, jetpack sprint |
| **Body** | Not settled. Likely Health (max, regen) and Stamina (max, regen) |
| **Clothing** | Resistances (radiation, heat, cold) for Survival, damage reduction, stamina regen ("airy"), attract / scare slimes. Shield possibly here (not settled) |
| **Slimepedia** | Cheap **interface modules**: turn on / customise HUD elements |

**Modules**
- A module can give one effect or several. Only some come in Mk tiers. The same module **can stack**.
- Cost mostly rises linearly with Mk; specialised variants have different trade-offs.
- Module details:
  - **Generators:** Solar, Lunar, Aqua and Kinetic affect **regen only, never max energy**. Liquid cooling uses tank
    water to cool heat and slow energy use.
  - **Quick move:** moves a tank's contents into or out of receptacles instantly.
  - **Velocity:** fires things faster and harder.
  - **Minimizer:** lets you vac largos.
  - **Auto loader:** refills tanks from the pack as they empty.
  - **Secure tank:** escape-prone slimes (feral, mischievous, Lucky, Gold, Tarr) can't escape it. This needs a new
    **escape mechanic**.
  - **Extended loader:** more hotbar slots (name may change).
- Vanilla equivalents to reuse: pulse = `AIR_BURST`, liquid tank = `LIQUID_SLOT`, Gold/Lucky = Golden Sureshot.

**Budget** (the generator limits your loadout)
- **Slots are free.** Every fitted module costs **processing**, a hard cap that is the sum of the Processors, and a
  **flat cut to max energy**.
- **One shared energy pool** for the vac, jetpack and shield.
- **Emergency power:** if max energy reaches 0 or below, **all modules go offline**. You keep weak suction and
  firing, and you can't switch slots.
- Storage and power compete **only through the budget** (decided for now). If storage turns out too cheap, raise
  the bay costs.

**Swapping**
- **Modules:** only at a **station**. Reuse existing stations, e.g. the personal upgrade terminal (see Core upgrade
  stations), or place one on the ranch.
- **Tanks** (in the Pack's bays) and **Slimepedia modules:** anywhere.
- **Hotbars:** a hotkey swaps between them (could map to custom ammo modes, as in the VacBack fake-AmmoMode idea).
- **Equipment screen:** opened with a key (e.g. B). A paper doll with the pieces around a silhouette; selecting a
  piece shows its slots. Drag and drop to rearrange.

**Architecture and performance**
- The budget and stats are recalculated **only when equipment or tanks change**, never per frame.
- Generators that depend on a condition (time of day, water, movement) update on events or a slow timer (about 1 s).
- Escape checks run on a timer every few seconds, only while an escape-prone slime is in the pack.
- Cross-module links go through Core:
  - Liquid cooling → Survival's heat.
  - Attract / scare → a player "presence" value that Ecology's slime AI reads.
  - Slimepedia modules unlock HUD widgets that other modules register.

**Open**
- What exactly goes in Body vs Clothing; where the Shield lives.
- Do equipment pieces themselves cost energy or processing?
- dnSpy: `FleeThreats`, `SlimeEmotions` (slime reactions to the player); the personal upgrade terminal's class.

**Design principle (all modules):** never slow the player down or make them wait around. Use cooldowns or
"pass the day" (sleep) instead.

### Upgrades: Core's part vs the gear module (2026-11-25)
_Moved to `docs/design.md` → "Upgrades"._

### Weather (theorising, 2026-11-21)
- **Vanilla already has weather, disabled:** rain exists and already hurts Tarr; it just never rains. Names in
  Assembly-CSharp: `SetWeather`, `RandomWeather`, `currWeather`, `WeatherEntry`, `min/maxWeatherCycleHours`,
  `nextStormTime` / `endStormTime`, `WeatherBlockingTrigger` (likely blocks rain under roofs),
  `WeatherEffectAttachment` (likely rain attached to the camera), per-zone and day/night fog (`zoneFogEntries`,
  `dayFogDensity` / `nightFogDensity`, `StylizedFog`). Re-enable and extend rather than build from scratch.
  - dnSpy to do: class containing `SetWeather` / `RandomWeather`; types `WeatherEntry`, `WeatherBlockingTrigger`.
- **Weather types:** rain (waters gardens, hurts Tarr → rainy nights safer, dry nights dangerous; wets the player;
  Puddle slimes like it, Fire slimes don't), fog (scarier ambushes; Moss Blanket sea mists from the lore), storms.
- **Per zone** if the engine allows (vanilla fog already is). Zone flavour: Glass Desert heat / firestorms,
  Moss Blanket mist, Dry Reef wind.
- **Moon phases** set night darkness: full moon bright, new moon very dark → the flashlight matters, Tarr
  ambushes are scariest; new moon could raise outbreak risk. Phosphor slimes become living light sources.

**Naming:** internal names (assembly, folder, mod ID, config folder, save keys) stay **plain and stable**, since
changing them later breaks configs and saves. **Display names** (modinfo `name`, settings UI, mod pages) may be
themed later, e.g. from Slimepedia vocabulary (Plortonomics, Slimeology, Rancher Risks); they can change any time.

**Distribution:** separate modules **plus an all-in-one bundle**.

### UI
- Scale, colour and position individual **HUD** elements (full design: `docs/design.md` → "HUD", 2026-11-25).
- Tame **notification popups** (they take up too much screen and are annoying every new game): per-category
  on/off, size, position, duration, grouping. Needs a look at the game's popup code. (Designed 2026-11-25: the
  Notifications HUD in `docs/design.md` → "HUD".)
- Debug tool to dump the UI hierarchy for finding element names.
- Colour caveat: tinting multiplies the sprite colour; white/grey sprites recolour cleanly.

### UI design: layers and extension points (decided 2026-11-23)
**Core alone = an improved vanilla. Core + modules = almost a sequel.** Core ships complete interfaces; each has
**extension points (sockets)** that modules fill. Without modules the sockets are invisible; with them the same
screens grow.

**Two UI layers** (a clear line between out-of-game menus and gameplay interfaces):
- **System menus** (main menu, settings, Save Manager, new game, pause menu): the menu is "made of slime":
  soft, rounded, jiggly (bounce, squash / stretch, wobble). All slime jiggle and rounded effects belong here.
- **Interfaces** (part of gameplay): feel like the object being used; crisp, no jiggle.
  - **Objects with their own screen** in the world: a UI themed after that object (you "step into" its screen).
  - **Objects with only a button** (no screen in the mesh): you interface **through your Slimepedia**, opened in a
    **linked** mode (e.g. "Linked: Corral Plot") on the relevant tab, with actions on its entries. Ranch buildings
    come from what you know, and what you know is in your Pedia. Examples: plots (corrals, gardens, silos …:
    build, upgrade). (Corrected 2026-11-25: the ranch terminals, Range Exchange and the station beside the market
    have their own screens; see `docs/design.md` → "Ranch interfaces".)
- The kit is shared; its look is split into a **System theme** and a **Device theme** (today's `UiStyle` to be
  split), so a new screen picks a side.

**Extension point principles:**
1. **Core uses its own sockets.** Core's own tabs, sections and buttons register through the same API as
   modules, so module content is first-class and the API is proven by Core itself.
2. **Modules give data, Core draws it** with the kit and the right theme (e.g. "a section titled Nutrition with
   these stat rows"). Custom drawing only as an escape hatch.
3. **Empty sockets leave no holes:** layouts close up (tab rows re-centre, no empty cards or chips). Same idea as
   the upgrade stations, which only appear while a module registers something.
4. **Each item knows when it shows:** visibility / unlock check, order, stable ID (remembered state keeps working).
5. **Built on demand:** providers are asked when a screen builds, never per frame; a refresh event for live changes.

**Sockets per interface** (examples, not commitments):

| Interface | Sockets | Example fills |
|---|---|---|
| Slimepedia | tabs, filters, entry types, page sections, entry actions, header status | Leveling: "Rancher" tab; Ecology: size range on slime pages; Facilities: "Upgrade" on plot entries |
| Map | marker layers, overlays, zone-hover sections, info card lines | Weather: storm overlay; Ecology: populations; Ranching: tamed wild slimes |
| Market | columns / rows, sub-views, card badges | Economy: contracts, saturation, price history |
| Linked object screens | actions and panels per object type | Construction: build options on plots |
| HUD | elements per HUD (see `docs/design.md` → "HUD"): vitals, effects, devices, trackers, info lines, overlays | Survival: stamina, hunger / fatigue; Weather: forecast |
| Main menu / Save Manager | save card chips, new game options, menu buttons | modifier icons on save cards, module game options |
| Pause menu | buttons, status panels | Survival: current statuses |
| Settings | pages per module | already works this way |

**First piece:** Slimepedia step 6 (the "extras registry") is built as this general socket pattern: the Pedia's
own tabs, filters and sections move onto it; the other interfaces follow one at a time as modules need them.

### UI layers: menus stack like windows (decided 2026-11-26)
Mistress: a menu never replaces or hides the one below it; each menu is a **layer** placed on top of what's already
open, so menus can stack. Most are draggable.
- **One menu = one layer** (its own canvas, kept across scene loads, the game's scaling copied). Dragging is the
  shared Draggable behavior, added only by menus that move.
- **Layer stack** (`UILayerStack`, later): keeps open layers in order and sets their draw order. Opening puts a layer
  on top; **clicking a lower layer brings it to the front** (desktop windows); closing removes it. Opening a menu that
  is already open **brings it to the front** (never a second copy). **Esc closes the top layer.**
- **Bands** (fixed draw-order ranges, one named constant each, above the game's own canvases): background → layer
  stack → **pinned** (always-there pieces such as the language selector; not part of the stack) → popups / tooltips →
  transition.
- **The game's menus are replaced by our own** (Load Game, Options, ...), built as layers; the vanilla ones are not
  wrapped.
- **One system for the main menu and in game**: in game the stack lives on the pause layer (see "Pause layer").
- [PERFORMANCE] Draw orders change only when a layer opens, closes or comes to the front; nothing per frame. Each
  open layer is one canvas (its own draw batch): fine for a handful.
- [SOURCE] General desktop window-manager practice; our old `SettingsWindow` / `LanguageCorner` canvases.
- **Order of work:** first the pinned band with the language selector on it; the stack when the first window
  returns.

**Theme palettes and motifs** (from SR1's own device / gadget icons, 2026-11-23; colours approximate, sample the
exact values from the icons when the themes are built):
- **Device theme:**
  - Casings: amber / orange (~#F2A23A, ~#EE8A2B), warm grey (~#6E7074), cream / beige (~#D8C29A).
  - **Screens dark** (near-black ~#1E1E24) with **cyan** (~#3FD0FF, energy / displays) and **neon green**
    (~#7CFC2E, active tech) readouts. Decided: the Slimepedia's screen moves from blue glow to this (Mistress).
  - **Green concentric ring "eye"** (upgrade station, drone, extractor) = the **linked / active** signal (decided).
  - Chunky rounded shapes, flat colour, one **white highlight dot** for shine, dark inner shapes for depth; no
    gradients. Screens: black glass with green line art (refinery hologram) or cyan with pixel art (Slimepedia).
  - Each object's screen picks its casing colours from this palette (e.g. upgrade station: beige + green ring;
    refinery: orange + grey + green hologram).
  - Slimepedia ideas: round / d-pad-style hardware buttons for tabs, a darker casing edge for depth, a small face
    or pixel-art slime detail (SR1's Slimepedia icon has both).
- **Interface colours** (Mistress, 2026-11-23): mostly **white, yellow, blue-grey and black**; cyan and green only
  as readout / signal accents (green ring = linked).
- **System theme = the Pink Slime** (Mistress, 2026-11-23; replaces the earlier indigo-plate idea): pinks from light
  to deep, the slime's glossy white highlights and bubble dots, rounded jiggly forms, maybe its smile as a motif.
  Covers the **main menu, settings and mods**. **New Game and Load Game: open**; they may become more immersive
  (ideas: Load Game as a ranch album of postcards; New Game as an arrival letter / deed / rancher's licence; or
  pink-slime screens whose cards are physical objects).
- **System themes are role-based palettes** (Mistress, 2026-11-23; dark mode and slime themes later): every
  system-UI colour is a **role** (background, surface, panel, accent, accent text, text, highlight, shadow, …);
  a theme fills the roles; **Pink Slime** is the default. **Dark mode** = a darker variant of a theme. Later
  **slime themes** (e.g. Rock, Tabby, Honey, Puddle, Rad, Boom, Quantum; natural dark ones: Phosphor, Quicksilver,
  Tarr). Themes as data (JSON) so modules / players can add one; switching applies live; white sprites tint cleanly.
  Build the System side of the `UiStyle` split as roles from the start, even with Pink as the only theme. The device
  layer stays fixed (an object looks the same in every theme).
- **Slime roles** (Mistress, 2026-11-23):

  | Role | Look |
  |---|---|
  | Base / surface (window bodies, main menu buttons) | **Pink**, white highlight dot |
  | Controls you press: tabs, dropdowns, slider / scrollbar handles | **Phosphor** (base #8685CB, derived states) |
  | Action buttons (Apply, DLC, About, dialog buttons, Save) | **Pink** |
  | Checkbox | **Pink** box (48 px); on = Pink slime icon (or a tick, Setting Icons = Icons) |
  | Selected (tab, current dropdown item) | **Phosphor core yellow** #FCFD86 fill, dark text; tabs also a **white outline** (own layer, so the tint can't dye it). Tried before: layered core, glow textures. |
  | Info, tooltips, hints | **Pink with a white outline / accent** |
  | Primary "proceed" (Continue, Start Game, Apply) | **Pink with a white outline** (bigger shape than tooltips; thicker outline if they read alike) |
  | Disabled | A **very dark version** of the element's own colour |
  | Danger (close window, delete save, revert defaults) | **Boom** (base #D80100, derived); hold buttons spread cracks + shake + pop; Esc / revert crack on hover; revert = Boom slime icon (or arrow-into-box in Icons mode, no cracks) |
  | Surfaces | window #FF7391 with a **6 px solid white outline**; panel and rows / cards / text fields / tracks derived from it (below) |
  | Text (Mistress, 2026-11-26; replaces "plum") | **White**; **black** on light backgrounds (panels, rows, cards, Phosphor Core yellow) |

  **Colours (Mistress's exact values):**

  | Slime | Regular | Highlighted | Pressed | Disabled | Extra |
  |---|---|---|---|---|---|
  | Pink | #FF7391 | derived | derived | derived | Panel, Row derived from Regular (Mistress 2026-11-24 / 26) |
  | Phosphor | #8685CB (derived states) | | | | Glow middle #FCFD86 (selected), Glow outer #B2B2A1 |
  | Boom | #D80100 (derived states) | | | | Cracks #FFFF00 |

  **Derived colours** (Mistress, 2026-11-26; rounded from the old 27 / 12 / 58 / 56 / 78): hover = base **25 %**
  toward white, pressed **15 %** darker, disabled **60 %** darker; panel **50 %** and rows / cards / tracks **75 %**
  toward white. One fixed set for every colour (the old `ColorStates` / `SlimeColors.FromBase` are dropped).
  The Mods window (the first window) uses these roles with the window in Pink Slime #FF7391.

  - Shared slime anatomy on every element: lighter rim, white highlight dot near the top, rounded jiggly shapes.
  - Each slime's own states: Regular / Highlighted (hover) / Pressed / Disabled from the colour table; selected
    Phosphor elements show the core.
  - **Danger actions are hold-to-confirm** (decided): while held, an orange-to-yellow fill rises and the button
    shakes harder, and the cracks spread from the centre; release calms it, a full hold "pops" it (scale burst +
    fade). Cracks: **`Assets/UI/UI_Overlay_BoomCracks.png`** (SR1's crack mask, converted by Mistress to white with
    alpha, 512×512), tinted Boom yellow with a thicker orange copy behind, revealed by a circle mask growing from the
    centre (standard UI Mask, no shader). Same hold mechanism as the intro skip.
- **Icons:** "sticker" frame: thick white outline + soft glow behind, glow colour per category (teal vac, purple
  upgrades, red-brown gadgets, green robots).

### HUD (2026-11-25)
_Moved to `docs/design.md` → "HUD"._

### Slimepedia: Save and Career (planned 2026-11-24)
Vanilla keeps Slimepedia unlocks **per save** and achievements **per profile (career)**. Slimecow adds the other half
of each:
- **Save Slimepedia:** the in-game device as today (vanilla unlocks).
- **Career Slimepedia:** opens **only on the main menu**; lifetime unlocks across all saves. Tabs: Codex, Tutorials,
  Gadgets, Achievements (no Market, no Map). Tab layout likely rearranged again (Mistress).
- **Achievements:** **Career** = vanilla's (open on the menu and in-game); **Save** = a new per-save tracker (shown
  in-game).
- **Career record:** our own Core JSON of unlocked entry ids, added to whenever an entry unlocks in-game. Counts
  only what was unlocked with the mod installed (no import from older saves, no sync of an old save's existing
  unlocks on load; automatic unlocks such as starting tutorials count; Mistress). Chosen over reading every save at
  the menu (slow, grows with save count).
- **Main menu limits:** no `PediaDirector` (SceneContext) there, so no entry list or entry icons; names and texts
  come from the translation bundles, Codex item icons from `LookupDirector`, the rest via game sprites by name or
  bundled art / placeholder (see "Asset sources").
- Open: where `AchievementsDirector` lives (GameContext would make career achievements on the menu nearly free);
  how the entry list is built without `PediaDirector`; the save tracker's storage (SRML world data or own file).

### Slimepedia startup: handheld to tablet (planned 2026-11-24; after the front-end polish)
- **First open in each save** plays a deliberately slow boot: a **tall handheld** modelled on the Slimepedia icon,
  small screen, physical buttons on the body. Pressing **any** of its buttons boots it.
- Then it **transforms into the tablet** (today's device interface). Build in steps: **B first** (stretches wider,
  screen grows to fill the body, buttons hide), then **A's rotation** as an extra first stage (rotates
  counterclockwise to landscape, then stretches) if wanted.
- During the transform the screen shows only boot art (device theme: dark navy, cyan / green); the real interface
  cascades in once the tablet is in place. Reasons: `RectMask2D` (scroll lists) doesn't clip correctly while
  rotated, and no layout rebuilds while things stretch.
- **Later opens in that save:** straight to the tablet. **Each opening path** (Slimepedia key, map key, "new entry"
  popups) gets its own sequence variant.
- Esc during startup closes the device; the boot isn't marked done, so it plays again next time.
- **Setting:** Interface → "Skip Slimepedia startup".
- **Stored:** "booted" flag in the per-game save info file (`<game>.slimecow.json`), not SRML world data.
- **Art (Mistress):** existing interface frames plus extras: handheld body (9-slice, so it stretches without
  warping corners), separate buttons, screen bezel, and **glass overlays** (layered images with alpha over the
  screen; no shader). Overlays don't take clicks (`raycastTarget` off).
- [PERFORMANCE] Casing size / rotation animated for about 1 s, per frame only then; the interface is built once
  afterwards. Overlays add a little overdraw only.

### Spending: more upgrades
- Personal: ~~deeper tiers of vanilla upgrades~~ **superseded by Gear: equipment and modules** (crouch jump,
  jetpack launch etc. become modules).
- Plots: deeper tiers **and** new branches. Garden (growth, yield, auto-harvest), coop (capacity, breeding,
  auto-collect), corral (capacity, collection, feeding), silo (slots, stack size).
- Late-game gadget resources feed into plot upgrades.
- Core's own upgrade shop with tabs/pages replaces the UpgradeTabs dependency; reads the game's upgrade list so
  other mods' upgrades show too. Back off if UpgradeTabs is installed.

### Earning: sell everything (economy)
- Sell plorts, **live slimes**, food and resources at the **existing plort market**; a button switches the display
  between categories.
- Each category has its own price saturation so no single path dominates.
- Paths: **ranching**, **cultivation**, **exploration** (+ mercantile for selling itself).
- Specialisation is **both** emergent (prices) and chosen (licences / perks).
- Possible contracts/orders, extending the vanilla Range Exchange.

### Levels and skills (option B or C)
- Skills, uncapped, each with its own XP:
  - **Ranching:** feeding slimes (diminishing returns per slime per day), slime interactions (hopping, ramming).
  - **Cultivation:** watering (vanilla already speeds growth) and harvesting; chickens (ideas: chick grows up in
    your coop, collecting from coops, breeding milestones).
  - **Exploration:** popping Gordos, breaking crates (vanilla respawns them), map nodes, slime doors; repeatable
    extras could be night Tarr, rare finds, wild/feral slime encounters.
  - **Mercantile:** selling anything; XP scales with sale value so saturation also limits XP.
- Option C adds an overall level (sum of skills + prestiges) to gate big unlocks.
- **Perks:** choose-one-of-two at some levels, permanent.
- **Prestige** per skill: level resets, +1 prestige point = one more perk choice. Each run is **slower**.
- Levels gate *what* you can buy (shop tiers, licences); money decides *whether* you can afford it.
- Cross-module links: night Tarr → Exploration XP, feral slimes → Ranching/Exploration, sales → Mercantile.

### Management depth (theorising, 2026-11-21)
Goal: turn the chaotic collect-and-sell loop into ranch management with recurring costs and production chains.

- **Maintenance / recurring costs:** upgrades and plots get upkeep (running costs, soil fertility, wall wear,
  feeder refills). **Automation upgrades are the way out of chores**, at a running cost, so automation is itself
  progression.
- **Plot linking** (direction: adjacent/nearby plots only, instant and unlimited): connect plots so output flows automatically, e.g. a garden linked to a coop refills it with feed
  as crops grow; chains like garden → feed processor → coop → corral. Should feel distinct from vanilla drones
  (which already move items between plots): e.g. simpler, adjacent/range-limited, tiered throughput, with upkeep.
- **Chicken feed chain:** a feed processor turns plants into chicken feed; coops consume feed daily (unfed coops
  stop breeding, fed coops breed faster / better). **Feed tier depends on the inputs.** Fixes meat slimes being
  worse than veggie/fruit slimes: crops → feed → chickens → meat slimes → plorts.
- **Quality tiers (2–3 max)** for crops and chickens, from plot upgrades, watering, fertiliser, feed tier. Higher
  quality sells for more and gives more plorts when eaten → quantity vs quality split.
  - Implementation: **separate item IDs per quality tier** (registered via SRML), so vacpack, silos, saving and
    selling work unchanged. Each needs a look (tint/glow) and pedia text.
- **Slime taming level** (per slime): low = rowdy (rams walls, escapes → needs strong corral upgrades), high =
  calm and possibly more productive. Raised by favourite food, interactions (Ranching XP), time in your corral.
  **Base taming depends on the slime species.** Builds on vanilla emotions (agitation).
  - Needs per-slime data that persists in saves → Core save-data system (shared with Ecology persistence/hunger).

### Base building (theorising, 2026-11-21)
Goal: design your own base instead of the fixed vanilla plot spots.

- **New games only:** a Slimecow ranch option at new game (stored in that save). Vanilla plot spots are removed;
  ranch areas become **grid building zones**. House stays.
- **Expansions unlock new building zones** (Grotto, Overgrowth, …) instead of fixed plots.
- **Grid placement (approach B):** snap-to-grid plots with a placement tool (ghost preview, rotation,
  valid/invalid colour, cost). Check whether vanilla gadget placement can be reused. Placed plots need our own
  save data (position, rotation, type, upgrades).
- **Fixed plot sizes.** Two adjacent plots of the same type can **merge** into one 1×2 plot: combined capacity,
  upgrades **paid once** for the merged plot, one set of receptacles. Unmerging must never delete contents.
- **Receptacles:** vanilla puts each receptacle on a different corner (hard to remember which side takes food and
  which gives plorts). Plots get a consistent layout, and the plot's **upgrade menu gains a Management tab** to
  swap which side each receptacle is on.
- Links: plot linking = grid adjacency; merged plots could cost less upkeep than two separate ones.
- Performance: zone size caps plot count, which keeps slime physics in check.
- Research needed: LandPlot / plot-spot code, plot save format, gadget placement, plot upgrade UI.

### Ecology: populations and lifecycle (theorising, 2026-11-21)
Lore source: Slimepedia entries in `docs/Slimepedia/` (gitignored).

- **Population per zone:** each zone records how many of each species live there; default mixes from the
  Slimepedia habitats (Dry Reef: Pink, Tabby, Rock, Phosphor at night; Indigo Quarry: Rock, Rad; Moss Blanket:
  Tabby, Boom, Honey; The Wilds: feral Saber largos).
- **Persistence:** slimes materialise from the record when the player arrives and are written back when the zone
  unloads. Off-screen: remembered as they were, maybe light simulation later. Records live in Core save data.
- **Stricter spawning:** a **daily emergence limit** per zone (lore: the Slime Sea is where slimes emerge).
  Capturing depletes a zone; it refills only through daily emergence. No sea pool tracking.
- Lore notes: slimes are believed to travel via the sea and resurface anywhere (possible migration flavour);
  Tarr in the sea are destroyed; "descendants" of Saber slimes = the pure Sabers behind the Wilds' largos.
- **Gordos (breeding route, if chosen):**
  - Lore: same-type slimes congregate and merge; eat until they burst; release the slimes and the object that
    attracted them; "the slimes they produce" after bursting.
  - Wild: form dynamically from dense populations around hidden objects (exploration reward).
  - Snares (vanilla Gordo Snare, 3 tiers, bait + sleep): **spawn Gordos from nowhere** (their cost balances it);
    tiers are a progression hook.
  - **Corrals:** 10+ slimes of one species (not largos) have a chance to merge into a Gordo. Stops plort
    production; bursting yields more slimes, which **start partly tamed** (no item drop). Higher taming makes
    merging **more** likely; corral upgrades can prevent / encourage it.
  - Open: bonus slimes per burst (food quality? taming? upgrades?).
- **Per-species behaviour:** herding (Pink), territorial (Rock), nocturnal (Phosphor), thieves (Tabby targeting
  plots), habitat drift.
- **Tarr** reduce populations (eat slimes, chickens; rot crops). Vanilla already makes them tougher at night and
  despawns them after ~1 in-game hour → relevant to night Tarr in Survival.

### Reproduction: two natures (theorising, 2026-11-21)
- **Healthy slimes reproduce communally via Gordos** (slow, needs food and care). No simple per-slime mitosis:
  it would blur the contrast below.
- **Tarr reproduce by mitosis** (individual, consuming, exponential): a perversion of the natural cycle, fitting
  "heavily mutated by plorts".
  - Replaces vanilla's one-slime-eaten = one-new-Tarr: a Tarr **fills up** by eating slimes, **chickens and
    crops**, **grows larger and gains health**, then splits once full. Slower start, visible warning, bigger threat.
  - Night: Tarr fill faster / split sooner (ties into night Tarr in Survival).
  - Outbreaks drain zone population records; a wild outbreak left alone can empty a zone until emergence refills it.
- **Plorts have no quality tiers**, only quantity. (Quality tiers stay for crops and chickens.)

### Night Tarr and the ecological cycle (theorising, 2026-11-21)
- **Wild Tarr origin:** wild Largos (e.g. feral ones) eat stray foreign plorts and become Tarr, exactly as on the
  ranch. Dense, mixed zones carry the highest Tarr risk.
- **Why slimes eat foreign plorts: scarcity.** A plort is concentrated essence; a hungry slime with no food nearby
  eats one. Plenty of food → Largos/Tarr rare. Overcrowding → food runs out → plort eating → Largos → Tarr →
  Tarr eat slimes → population falls → food recovers. A self-regulating predator-prey cycle, no forced caps.
  - Plort eating happens when **hungry with no food nearby**, plus a **small random chance** any time (keeps
    Largos/Tarr possible in balanced zones).
  - Ranch: well-fed corrals almost never Largo/Tarr by accident; underfed or overcrowded corrals risk it.
  - Research: how vanilla decides when slimes eat plorts (maybe already hunger-based).
- **Why Tarr are stronger at night (reason C):** sunlight destabilises their mutation, so they lie **dormant by
  day**; at night they hunt **sleeping prey**. Explains vanilla's two-splashes-at-night.
- **Dormant Tarr:** by day they sink into camouflaged sludge puddles (faint rainbow sheen up close) and ambush
  with the vanilla tentacle grab when something comes near. Replaces vanilla's ~1-hour despawn (they go dormant
  rather than vanish). Crouch/stealth lets the player sneak past.
- **Slime sleep logic** (new): slimes sleep at night (Phosphors are awake): slower, less aware, easy prey. Plorts
  stay event-based (only when eating), so sleeping slimes simply produce nothing. Ranch:
  sleeping slimes less agitated. Stealth can approach sleeping wild slimes.
- Slimes do **not** flee to water at night.

### Front-end remake (decided 2026-11-21; specifics settled per screen as we go)
Remake the main menu, settings, new game and load game screens with the Slimecow UI kit, with some differences
from vanilla.

- **Approach:** our own windows; vanilla buttons open ours, which call the game's own systems (AutoSaveDirector,
  options directors, …). A Core setting **"Use Slimecow menus"** keeps vanilla's windows available as a fallback.
- **Order:** 1. Settings (unified window) → 2. Load Game → 3. Core save data, then New Game (per-save choices) →
  4. Main Menu.
- **Main menu:** centre column **Continue, Load Game, New Game, Settings, Mods, Quit**. Language selection
  **bottom left**, credits (vanilla "About") **bottom right**. The separate Slimecow button goes away (Slimecow
  settings live in Settings). Mods stays where SRML puts it.
  - **Manage DLC** and the **forum / support links** move into the **Help** tab in Settings.
  - **Slime Rancher 2 announcement box: shown by default.** A General setting (e.g. "Hide Slime Rancher 2
    announcement", default off) lets players remove it only if they specifically choose to; not removed by default
    out of respect for Monomi Park's new game.
- **As built (2026-11-22)** (supersedes the tab plan below where they differ):
  - Main menu: column Continue, Load, New Game, Settings, Mods, Quit, lowered so Quit sits 40 px above the bottom.
    About and Manage DLC open from Settings → Main Settings → General. Optional pink **bubble buttons** (default on),
    **Title** choice (Slime Rancher / Slimecow logo), hide SR2 advert / links. Version text in the bottom-right corner.
  - **Language:** one shared selector (bottom left) in **all menus**: main menu, Load / New Game, Settings, pause menu
    and its windows. Not in Settings.
  - Settings main tabs: **Main Settings** (General, Video, Audio), **Game Settings** (Interface, Camera),
    **Controls** (General, Gameplay, Menu, Movement, Vacpack, Other; keyboard / mouse rebinding with keycaps and
    mouse icons; other mods' keys under Other → Other Mods), then the module tabs. Footer: Reset Options (hold).
  - Pause menu: bubble buttons, Settings in place of Options, Report / Screenshot hidden, Quit To Menu / Quit To
    Desktop.
  - **Save Manager** (replaces Load Game) with save cards; **New Game / Edit Save** share one window (name, icon,
    mode in categories; Edit writes the save, mode changes limited). Save info file per game (created, play time, ranch level, zones, corral slimes, discoveries). Next: in-game
    save data via SRML world data when a feature needs it; Copy and gamepad
    bindings later.
- **Settings main tabs (decided):** **Game settings**, **Input**, **Help**, then a small gap, then the **mod settings**
  (Core, Ecology, Survival, …). Within a module, the **Debug** subtab is last (done: debug settings declared last).
  - **Game settings** subtabs: Video, Audio, Other, General (General holds the SR2 announcement opt-out).
  - **Input** subtabs: Keyboard & Mouse, Gamepad. **Mod keybinds mixed in** with the game's (e.g. Crouch with movement).
  - **Help:** DLC management, forum / support links, maybe guides later.
  - **Core** stays a mod tab (FPS counter, later HUD / popup options).
- **Settings:** one window for everything: game tabs (subtabs e.g. Video, Audio, …) plus one
  main tab per Slimecow module. Key rebinding shows keycaps / mouse icons.
- **Load Game:** richer save cards (day, money, play time, last played; later Slimecow info such as skill levels,
  base mode, active modules), sorting, proper delete confirmation.
- **New Game:** per-save choices (e.g. base building, which is new-games-only; later survival / ecology options).
  Needs Core save data first.
- Research (dnSpy): NewGameUI, LoadGameUI, OptionsUI (have it), AutoSaveDirector (list / start / load / delete saves).
- **Load Game details:** layout, rename the slot and change its icon, show money and day, show the game mode and
  game settings.
- **Core save data (decided 2026-11-22):** main-menu info in our own `<game>.slimecow.json` (written from SRML's save
  callback); in-game Slimecow state in SRML's world data (`SaveRegistry` delegates), which travels with each save.
- **Settings controls:** mostly sliders. The settings UI is rebuilt to support more element types.
- **Popups:** smaller, or re-anchored, or a compact notification style instead of the big info panel.

#### Front-end polish: title in parts + menu entrance (planned 2026-11-24)
- **Title layers:** **"Slime Rancher"** = the game's own TitleImage (`logoTitle`), left in place (no swap any more);
  **"ReSlimed" header** and **"Slimecow" signature** = bundled add-ons (Mistress's art, separate trimmed images)
  laid over it as children. Positions are **tuned live** (temporary debug settings: offset x / y and scale per
  add-on, applied on change), then saved as named constants and the tuning settings removed. The old whole-title
  images (`UI_Title_Slimecow`, `UI_Title_Reslimed`) are deleted then.
- **As built (2026-12-01):** one toggle only, **Slimecow Signature**; Reslimed always shows (Mistress). Plus
  **Background** (Vanilla 3D / Random / Time of Day / one picture) and the SR2 advert, in a "Title Screen" section.
  Profiles (TitleScreenProfiles) later, with layout files.
- **Settings (planned 2026-11-24, superseded above):** two toggles, **Slimecow signature** and **ReSlimed header** (on / off), replacing the Title choice.
  Old `title` values map once (Slimecow → signature on, ReSlimed → header on), so existing settings keep their look.
- **Motion:** Slime Rancher: **menu bounce on hover** (`KitBounce`), no intro (the game shows it). ReSlimed /
  Slimecow **spawn in jiggly** and **jiggle on hover**: squash and stretch (x / y out of phase, settling), a squash
  mode added to `KitBounce` rather than a new component. Hover area = image rect (alpha hit tests need readable
  textures). Per frame only while a part animates.
- **Menu entrance** (Mistress's sequence):
  1. *Game (can't change):* loading image, Slime Rancher title pops in a few seconds later.
  2. Our cover takes over with the identical image (logo stays above it, as today).
  3. Wait ~1 s extra for things to initialise (today `MinSeconds` 0.5).
  4. The cover fades out into the menu scene: the animated 3D menu or the chosen static image (today 0.25 s, too
     short to read as a fade; start at **0.75 s**, tune live).
  5. Slimecow jiggles in, **then** ReSlimed (one at a time), then the menu buttons cascade (and the language
     selector). A disabled add-on is skipped without leaving a gap in the timing.
  - Static background = the loading image itself: the fade has nothing to show, by design.
- **Button placement per background** (decided 2026-11-24, option B): Animated (Beatrix on the left, as today) and
  Static images each have their **own placement set** (anchor, scale, offset X / Y). Animated keeps the existing
  `menuButtons*` keys, so stored settings are unchanged; Static gets new `menuButtonsStatic*` keys. Two
  `PlacementSettings` (already reusable); the column's `MenuPlacement` follows whichever set matches the current
  background and re-applies when the background changes. Settings sections "Menu Buttons (Animated)" / "Menu
  Buttons (Static)". Rejected: one set with a background-dependent anchor (a nudge tuned for one layout would carry
  to the other).
- **Layout files (Mistress, 2026-11-24; direction, details later):** each menu layout (Animated, Static) as a data
  file of positions (reference px at 1920×1080) tuned live, instead of positions computed in code; picking a
  background swaps the layout. Saving own presets belongs to themes. Open: where the files live, whether the
  placement settings stay as nudges, the tuning workflow. If adopted, the title-relative maths below is not needed.
- **Title-relative layout** (Mistress, 2026-11-24; may be replaced by layout files):
  - Animated: column centred horizontally on the screen, vertically centred between the title's bottom and the
    screen's bottom (default anchor Center).
  - Static: column's left edge on the title's left edge, same vertical centring. New anchor choice **Auto** (the
    Static default) = this rule; Left / Center / Right stay as choices.
  - Offsets and scale stay as nudges on top of the rule.
  - `MenuPlacement` gains an optional **reference area** given by the owner (here: title bottom → screen bottom,
    left side = title's left edge), instead of bottom-only placement. Recomputed on menu load, setting change and
    resize (`OnRectTransformDimensionsChange` on the menu canvas: an event, nothing per frame).
  - **Title edge:** the game's logo has transparent margins and its pixels can't be read, so the visible lettering's
    edges are a tuned inset: temporary debug settings plus a `[TEMPORARY]` outline drawn on the computed edge, tuned
    live, then saved as constants.
- **Main menu layout (Mistress, 2026-12-01; replaces the centred column):**
  - **At game start:** the logo, a big **Play** (Pink bubble 480 × 112, text 48) centred under the logo, **Quit** bottom
    left in normal size (in line with the language selector bottom right). Play pops away and the column pops in, top to
    bottom. Play shows **only when the game starts**; back from a save the column is out at once.
  - **Column (left side):** **top group** anchored 24 below the logo art, growing down: **Career button** (comes with
    Career slice 3a), Continue, Load, New Game. **Bottom group** anchored bottom left, growing up: Options, Mods, a
    one-button gap, Quit. The gap between the groups comes from their separate anchors.
  - **Career button:** icon on the left spanning both rows; row 1 a small "Career Profile" header above the profile
    name; row 2 achievements done, save count (more later). Column width, two rows tall. Opens the Career Profile menu.
  - **Windows** on the main menu open centred in the space **right of the column** (dragging can still move them
    over it). Main menu only; the pause menu stays centred.
  - Built in `Foundation/TitleScreen/TitleMenuLayout` (the game's buttons moved into our groups; the game keeps its
    references).
- **Language selector:** the **same spot in every menu and mode**: bottom right, just above the version text
  (other menus keep that same spot even without the version text). Replaces its anchor default (Left).
- **Forum / support links** (the game's `ContactPanel`, bottom right; Mistress, 2026-11-26): hidden on the main
  menu, and offered in a separate menu of their own instead (they sat under the language selector).

### Slimepedia as an overlay + own Map (planned 2026-11-24)
- **Overlay, not a menu:** the device becomes our own canvas (no `BaseUI`, no `UIInputLocker`), with our own rules:
  modifier "Pause during menus" on = it pauses time and blocks input itself (vanilla feel); off = movement, jump
  and jetpack work, camera look / vacpack / gadgets off, cursor free for the UI (see "Save modifiers").
- **Own Map, rebuilt** (replaces borrowing `MapUI`, which is a vanilla menu and has no room for the extras):
  - **Zone hover** (Mistress): each zone's **fog overlay** (shown until the zone is discovered) is kept, invisible
    when discovered but still hoverable, so it identifies the zone under the mouse. The fog textures aren't readable,
    so a rectangle test would mix up overlapping zones: once at build, each fog sprite is read back into a small
    readable mask (GPU copy), and hover becomes one pixel lookup per mouse move. Alternatives (Core research):
    invert MapUI's world→map maths and ask the game's zone system, or a painted zone mask.
  - **Minimise to a mini-map** (Mistress): the device shrinks into a HUD widget that the player places in any
    corner / spot; it shows the map around the player while playing normally (not a menu, normal input). Uses the
    HUD socket idea. [PERFORMANCE] per frame while shown: player marker and map scroll (a few rect writes, no
    allocations); map images static.
  - Placement: **dragged into place** (Mistress).
- **Alt = swap mouse focus while held** (Mistress), one rule for both modes:
  - **HUD mode** (playing, device minimised or closed): holding Alt shows the cursor, lets you interact with HUD
    widgets (e.g. drag the mini-map) and stops the camera.
  - **Device mode** (device open): holding Alt hides the cursor and enables camera look and gadget controls.
  - Release restores the mode's normal state. Focus loss (Alt+Tab) must reset it (`OnApplicationFocus`), or the
    release is never seen and the state sticks.
  - Alt is a **rebindable key** in our controls page (the game doesn't use Alt). In device mode it also enables the
    **vacpack**.
  - **Modifier "Pause during menus" on:** all input is locked, as in the regular pause (Alt does nothing); the
    device opens on the pause layer (below).
- **Pause layer** (Mistress, decided 2026-11-24): the game's pause screen becomes one shared **pause layer**
  that freezes the game, locks gameplay input and allows menu input; what's drawn on it depends on the context:
  - **PauseScreen vs PauseMenu** (Mistress, 2026-11-30): the **PauseScreen** (`Foundation/PauseScreen/`) is the
    freeze + input lock, what the modifier "Pause When Menu Open" switches; the **PauseMenu** (`UI/UIMenus/
    UIPauseMenu`) is the button column drawn on it on Esc. PauseScreen for now wraps the game's own pause: `Paused` /
    `PausedChanged`, `Ready` per game scene, the game's Esc off while our layers are open, unpausing closes all layers.
  - **Esc:** our pause menu buttons. The vanilla button column is **kept and only hidden** in other contexts, so
    buttons other SRML mods add to the pause menu still show.
  - **Paused interface** ("Pause during menus" on): the interface that was opened (e.g. the Slimepedia overlay).
  - **Esc closes the top window first** (Settings, Save Manager, … as now); Esc on the layer's base content
    unpauses and closes everything. From the paused Slimepedia, a second Esc opens the pause menu.
  - **Core API:** modules open their own paused interfaces on the layer (socket principle). The only pause owner
    is the game's own pause, reused.
  - Modifier off: the Slimepedia doesn't use the layer (overlay with walking). Other vanilla interfaces (market,
    plots) pause through their own code and need their own skip when the modifier is off.
- **Slimepedia keys, tab layout, Contacts tab** (2026-11-25): `docs/design.md` → "Slimepedia additions".
- The mini-map is one view of the **Pedia HUD** (see `docs/design.md` → "HUD", 2026-11-25), which answers "what else can minimise":
  any tab with a mini view.
- **Map icons, filters, custom icons** (2026-11-25): `docs/design.md` → "Slimepedia additions".
- Open: mini-map orientation (north-up or turning with the camera), zoom and size.

### Save modifiers (planned 2026-11-24)
- **Registry in Core:** id, label, description, icon, default, editable after creation. Core's own modifiers
  register through it like modules' (socket principle). New Game shows them as a section, Edit Save shows the
  editable ones, save cards show an icon per modifier that differs from its default.
- **Stored** in the per-game save info file (`<game>.slimecow.json`, readable on the main menu); a missing field
  = the default (old saves load).
- **First modifier: "Pause during menus"** (bool, default true = vanilla; editable in Edit Save). Vanilla pauses at
  every menu. Off: **non-system menus** (the interfaces: Slimepedia device, map, object UIs such as market, plots,
  upgrades, refinery) no longer pause, so the world keeps running. **System menus** (pause menu and its windows)
  always pause. Hook: where vanilla pauses on UI open (likely `BaseUI` → `TimeDirector`; check the DLL first), a
  prefix that skips it when the modifier is off. One bool check per menu open, nothing per frame.
  - **Walking with the Slimepedia open** (Mistress; only the Slimepedia device, which includes its Map tab): with
    the modifier off, movement keys and jump work while it's open. The **camera stays still** (the mouse belongs to
    the UI); **vacpack and gadgets are disabled** while it's open. The device keeps covering the screen: not seeing
    where you go is the trade-off. Other non-system menus don't pause but still block movement.
- Open: the save-card icon (Mistress's art?).

### Game modes (decided 2026-11-21)
- Vanilla: **Casual**, **Adventure**, **Rush**. New: **Survival** (Adventure + survival mechanics),
  **Hardcore Survival**, **Hardcore Adventure** (hardcore without survival mechanics).
- **Hardcore:** dying **locks the save** until its mode is lowered.
- **Lowering is permanent**, never raised:
  - Hardcore Survival → Survival → Adventure → Casual
  - Hardcore Adventure → Adventure → Casual
- Recommendation: the game's own mode stays **Adventure** for the new modes; the Slimecow mode lives in Core save
  data.
- Shown on the Load Game cards; chosen in New Game.
- **Hardcore moves into Core** (Mistress, 2026-11-25). A locked save's card shows it's locked but can't be played;
  the mode is lowered only through the card's **Edit** button (Edit Save), not by clicking the card.
  - Core modes: **Hardcore Adventure** and **Hardcore Rush** (no Hardcore Casual). Hardcore Survival comes from
    the Survival module through a hook.
  - Hardcore Rush lowers to **Rush** only (Rush keeps its own time limit).
  - Lowering in Edit Save is a **hold-to-confirm Boom** button (permanent).
