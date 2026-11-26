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
  SaveData/                          our per-save info file, save editing (modifiers later)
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
- One namespace, `SlimecowCore`, for everything; the folders (with unique names) do the organising.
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
    behind the part, slightly bigger (the part isn't rebuilt); nothing per frame.
  - Surfaces work the same way: panel and row colours are **derived from the window colour by default**, and a
    theme **can set them explicitly** instead.
  - The old `SlimeColors` struct is **dropped** (duplicated `ColorBlock`, misnamed); `ColorStates` and the
    `Apply…Transition` methods fold into the behavior.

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
7. **Core v1** (scope set by Mistress, 2026-11-25; designs in the sections named):
   - **Upgrades:** bought upgrades listed on the Rancher tab (vanilla + other mods) and a freshened purchase menu
     ("Upgrades: Core's part vs the gear module").
   - **Slimepedia keys + tabs:** Tab opens the last page, per-tab shortcuts, rebindable; player tab layout;
     Contacts tab with the Range Exchange section ("Slimepedia keys", "Tab layout", "Contacts tab").
   - **HUD:** the shared base + Vitals, Effects, Action slots, Devices, Tracker, Status bar, Info, Zone, Pedia,
     Compass, Notifications, Overlay; draw / stow on R; Pedia Rancher (C) and Settings tabs ("HUD").
   - **Ranch interfaces:** Ranch station, Purchase station, Contacts screen, expansion terminals, Home station,
     plots via Pedia linked mode ("Ranch interfaces").
   - **World hologram spots:** map nodes → Pedia Map; journals → information tab, hologram off once collected
     ("World hologram spots").
   - **Map:** more icons, filters, custom icons ("Slimepedia as an overlay + own Map").
   - **Hardcore:** Hardcore Adventure + Hardcore Rush ("Game modes").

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
- **Statuses** show in the **Effects HUD** (see "HUD", 2026-11-25; replaces reusing the vanilla radiation bar):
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
_Roles updated 2026-11-25: see "Ranch interfaces" below._
- Core owns several **upgrade stations**; modules register upgrades to a station by ID.
- A station is **visible and enabled only while at least one module registers an upgrade to it**; otherwise hidden.
- Stations: **Personal / Vacpack** (the existing upgrade spot), **House** (beside the house: home upgrades),
  **Market** (beside the plort market), **Ranch** (per ranch area, see below).
- **Ranch upgrades are per ranch area.** Expansion areas reuse their vanilla **unlock terminals** as that area's
  upgrade station once unlocked (the terminal is otherwise idle). The **main ranch area** gets a new terminal
  **opposite the existing upgrade spot, on the other side of the stairs**. Fits Construction's per-area zones.

### Ranch interfaces (theorising, Mistress, 2026-11-25)
Updates "Core upgrade stations" above. Objects with a screen in their model get a **themed screen**; objects with
only a button open the **Pedia in linked mode**.

| Interface | Becomes | Notes |
|---|---|---|
| **Personal upgrade terminal** (ranch centre) | **Ranch station**: the central ranch interface, a ranch summary + ranch upgrades | Themed screen. Tabs per category, using the Pedia's tab socket system (modules add tabs / sections, e.g. ranch expansions). Summary: slime count (game's ranch tracking), corrals / gardens, expansions bought, maybe profit (vanilla total or our own per-save tracking: investigate when built) |
| **Station beside the market** | **Purchase station**: the universal shop (= the planned "Market" station) | Themed screen. All personal items and upgrades are bought here (personal upgrades move here); modules add tabs |
| **Range Exchange** (ranch front) | **Contacts screen**: contracts, exchanges; most NPC interaction happens here | Themed screen. Core v1: the vanilla exchange **restyled**; contacts come from a module. Remote view: the Pedia **Contacts tab** |
| **Expansion unlock terminals** | Restyled; at first only the **expansion barrier** | Sockets for upgrades from another module; more features as modules add them |
| **Plots** (corrals, gardens, silos …) | Button only → **Pedia, linked mode** | |
| **Ranch house door** (vanilla menu: 3D character scene + Sleep, 7Zee Rewards Club, Secret Styles) | **Home station** (was the planned "House" station) | A new interface; home upgrades plug in here. Keeps the 3D character scene (for now) |

### World hologram spots (theorising, Mistress, 2026-11-25)
Two vanilla kinds: a flat emitter on the ground plus a hologram you interact with.
- **Map nodes** (give a zone's map): **Core:** interacting opens the Pedia on the **Map tab** showing the zone
  being downloaded. **Later, a module:** disables map nodes and reveals the map by travel (**fog of war**); Core
  lets a module turn the nodes off.
- **Journal spots** (a previous rancher's entries): vanilla leaves the hologram up after reading, so you can't tell
  what you've collected. **Core:** collected entries go to the Pedia's **information tab** (re-readable), and the
  hologram is **disabled once collected**, copying what map nodes already do. Collected journals **join zone
  progress** (Zone HUD).
- Old saves: use vanilla's read records if they exist, else track per save. Not a priority: Mistress expects
  players to start a **new game** to get all features from the start.

### Gear: equipment and modules (theorising, 2026-11-21)
_Core's part vs the gear module: see "Upgrades: Core's part vs the gear module" below (2026-11-25)._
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

### Upgrades: Core's part vs the gear module (theorising, 2026-11-25; method 2 picked)
How much of the gear system above Core carries. Two methods were weighed.

**Method 2 (picked):** Core stays "improved vanilla".
- Core **lists the upgrades you've bought** (on the Pedia's Rancher tab): vanilla upgrades plus upgrades added by
  other mods, so other people's mods keep working.
- Core **freshens up the vanilla upgrade purchase menu**.
- The whole equipment / module system belongs to the **gear module** that enables it. Core only provides the
  extension point: modules can add Slimepedia tabs and hide Core's upgrade tab (the extras registry, Slimepedia
  step 6).
- If another module ever needs to add gear, it depends on the **gear module's** public API, not Core's.
- Why: simplest first; nothing built before it has a user; other mods' upgrades show up on their own (method 1
  would need an "Other" slot for them); Core holds no gear concepts.

**Method 1 (not picked, kept for reference):** the equipment base lives in Core.
- Core builds the equipment screen and module screen (a Slimepedia tab) and ships a built-in **Vanilla equipment**
  with locked module slots showing the vanilla upgrades you own. Within a line, the newest upgrade overwrites the
  previous one (one slot shows the highest level); upgrades not owned show as empty module slots.
- Eight pieces, every piece shows its sprite (Mistress draws them), a description and a module menu:

  | Piece | Vanilla upgrades |
  |---|---|
  | VacGun | Pulse Wave, Golden Sureshot |
  | VacPack | Tank Booster levels, Water Tank |
  | VacCore | Energy |
  | VacBody | Health |
  | Boots | Boot upgrades |
  | Jetpack | Jetpack upgrades |
  | Pedia | Treasure Cracker |
  | Clothes | none (shows its sprite, description and an empty module menu) |

- When the gear module is installed, the vanilla equipment is hidden and replaced by real, swappable gear.
- **Conversion** (also applies to method 2): the gear module, not Core, converts already-bought vanilla upgrades
  into modules on load, **only for saves created without the module** (a per-save mark, e.g. SRML world data).

The eight-piece layout and the conversion rule carry over to the gear module. The equipment screen is a
page of the Pedia's **Rancher** tab (shortcut **C**; see "Slimepedia keys"; replaces the 2026-11-21 "key, e.g.
B" note).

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
- Scale, colour and position individual **HUD** elements (full design: "HUD", 2026-11-25).
- Tame **notification popups** (they take up too much screen and are annoying every new game): per-category
  on/off, size, position, duration, grouping. Needs a look at the game's popup code. (Designed 2026-11-25: the
  Notifications HUD in "HUD".)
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
    have their own screens; see "Ranch interfaces".)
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
| HUD | elements per HUD (see "HUD"): vitals, effects, devices, trackers, info lines, overlays | Survival: stamina, hunger / fatigue; Weather: forecast |
| Main menu / Save Manager | save card chips, new game options, menu buttons | modifier icons on save cards, module game options |
| Pause menu | buttons, status panels | Survival: current statuses |
| Settings | pages per module | already works this way |

**First piece:** Slimepedia step 6 (the "extras registry") is built as this general socket pattern: the Pedia's
own tabs, filters and sections move onto it; the other interfaces follow one at a time as modules need them.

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
  | Surfaces | window #FF7391 with a **6 px solid white outline**; panel #FFC2CF; rows / cards / text fields / tracks #FFE0E7; plum text |

  **Colours (Mistress's exact values):**

  | Slime | Regular | Highlighted | Pressed | Disabled | Extra |
  |---|---|---|---|---|---|
  | Pink | #FF7391 | #FF99AF | #E06580 | #6B303D | Panel #FFC2CF, Row #FFE0E7 (all derived from Regular, Mistress 2026-11-24) |
  | Phosphor | #8685CB (derived states) | | | | Glow middle #FCFD86 (selected), Glow outer #B2B2A1 |
  | Boom | #D80100 (derived states) | | | | Cracks #FFFF00 |

  **Derived states** (`ColorStates`): hover = base blended 27 % to white, pressed 12 % darker, disabled 58 % darker; panel 56 % and row 78 % toward white. `SlimeColors.FromBase`.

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

### HUD (theorising, Mistress, 2026-11-25)
**Core hides vanilla's HUD and draws its own** (only one other mod touches the HUD, and we replace it). Every
vanilla piece becomes a separate, movable element. Vanilla today: slime keys, money, health, energy (bottom left);
vac slots (bottom middle); hover info (top right); day, time, mail (top left).

**Shared base (one in Core, every HUD reuses it):**
- **Element:** one independent piece (health, energy, money, one device …).
- **HUD = a group** of elements in a **frame** (its own screen). Elements move together or are pulled apart:
  - **Alt + drag** the frame = move the group; drag an element = pull it out into **its own frame**; drop it on
    another frame = join that group. Any element can start a group. While dragging, elements **light up / show
    their order** so you see what you're moving.
  - **Alt + click / right-click** = element actions (e.g. cycle the display, lock). A movement threshold tells
    click from drag.
  - A frame exists only while it holds an element. Each HUD's **first frame** is the default home for new
    elements and **always keeps its last element**; frames you create disappear when emptied. A frame whose
    elements are all hidden / disabled hides too and keeps its position.
- **Two switches per element:** **enable / disable** (owned by modules: e.g. Survival makes the HUD a Pedia
  upgrade, "start with nothing") and **show / hide** (the player's choice).
- **Edit HUD mode** (a button on the Pedia **Rancher** tab): shows **every element at full size with preview
  values** (each element gives its own, e.g. radiation 0) so hidden ones can be placed; then back to normal.
  Holding Alt alone never shows hidden elements (Alt is normal gameplay).
- **Hook per HUD:** modules add elements (id, icon, colour, order, value, when it shows, preview value).
- **Updates on change, never polled:** vanilla values update when vanilla's would (hook where they change);
  module values are **pushed** by the module that owns the logic.
- **Look:** one theme for the whole HUD, the **device theme** (as if a device shows the information). Setting:
  **frame on / off** (whole HUD; off = just the screen, less chunky). No opacity slider.
- **Layouts:** saved as groups + positions; old layouts still load (new elements go to their first frame).
  Setting: **save globally or per save**. **Reset HUD layout** button in Settings.

**The HUDs:**

| HUD | Shows | Notes |
|---|---|---|
| **Vitals** | Health, energy; hook for more (Survival's stamina) | Money and slime keys move to the Tracker |
| **Effects** | Status effects you're under: radiation; later heat, cold, wetness | Only shows while an effect is active (replaces the 2026-11-21 "reuse the radiation bar" idea) |
| **Action slots** | The vac slots, redrawn with our own keycaps | Scale; orientation (vertical left / right, horizontal top / bottom), draggable; tucks away to the **tips**, with a setting to **hide fully while the gun is stowed**; yellow like the equipment, highlighted selected slot; any slot count. Slides out only when actions are available (that logic comes from another mod) |
| **Devices** | Each device you have with a hotkey, with its keycap: vac gun (R), Pedia (Tab), gadget mode, build mode … | Equipped / selected indication; hook for module devices |
| **Tracker** | Icon + value from a source: money, slime keys, player-chosen trackers (pink slimes on the ranch / in the inventory, a plort's price, contracts, progress) | **One tracker type**; contract / progress / inventory are categories only. Sources register icon + value + changed signal. A button / key on Pedia and inventory entries starts tracking. Ranch counts use the game's own ranch tracking; inventory reads the vac slots |
| **Status bar** | Day, time, weather, mail | Like a phone's top strip |
| **Info** | What you're aiming at (crate; slime kind + diet) | Reuses vanilla's target check, redraws when the target changes; hook for module lines; Survival: a Pedia scanner upgrade (later) |
| **Zone** | The current zone (no made-up areas); **zone progress**: Gordos, treasure pods, slime keys, slime doors; a second display (Alt + click): slimes / food / resources seen there | Updates only on a zone change. Alt + click cycles the display. "Seen in this zone" is our own per-save tracking. Pedia upgrade or standard, per game mode |
| **Pedia** | A mini Slimepedia that stays on the HUD after closing: status, **mini-map**, whole market … | Opens on the last tab; Alt + click changes it; **Alt + right-click locks** it to a tab (also in Pedia Settings). Each tab offers an optional mini view (hook). Turned on in Pedia Settings |
| **Compass** | A strip showing your facing, with the map icons you've unlocked and tracked on it (the common open-world compass, e.g. Skyrim) | Same marker layers as our Map (Map socket); tracking from the Map or the Tracker; a **home** marker replaces the radar. Settings: distance under tracked markers, above / below arrow. **Per frame while shown** (cheap: strip scroll + marker rects, no allocations; skipped when you didn't turn or move; far markers capped). Survival: a Pedia upgrade |
| **Notifications** | Replaces **all** vanilla popups (unlocks, tutorials, …). Small, like a Pedia notification: icon, title, short description ("Pink Slime added to Pedia") + "press Tab to view" | While one shows, **Tab opens its page**. Stack up to a limit, then **queue**; each has a display timer (keeps running while the Pedia or a menu is open). Tutorials open their tutorial page the same way. Hook: modules send their own (icon, title, text, target page). Settings in **Pedia Settings**: stack limit, display time, category on / off. Pedia **history**: unlocks in order with a **"new" symbol** that clears when the page is opened |
| **Overlay** | Full-screen effects: vignette, blindness, heat wobble, ice creeping in when cold, red edges when injured | Not movable; show / hide. Modules register an overlay and set its strength (0–1). Edge images are cheap (fade on change); wobble / blur needs a shader (GPU cost per frame while active; may need the Unity editor). Vanilla's own effects: decided per effect |

**Draw / stow the vac gun:** key **R** (removed from vanilla's radar binding, radar entry hidden in controls; our
map replaces the radar). Stowed: gun model hidden, gun controls off, vac / shoot do nothing, Action slots tucked to the tips (or
fully hidden, by setting).
State remembered per save. Later (not early): an **action bar** for gunless interactions (petting, picking up a
slime).

**Pedia pages this adds:** a **Rancher** tab (shortcut **C**; one general character menu in v1: equipment,
health and energy, max stats such as movement speed, current radiation / effects, money, slime keys, current
upgrades, module stats; the way to see vitals with the HUD off; holds the Edit HUD button. It **splits into
several pages** once modules add content, e.g. inventory) and a **Settings** tab (the device's own immersive
settings, its own SettingsData group "Device", separate from the system settings). "Effects" = the status effects
on you now. (2026-11-25: the earlier "Status tab" and the upgrades list tab merged into the Rancher tab.)

**Performance:** nothing per frame except the mini-map (player marker, scroll), the compass and shader overlays
while active;
everything else redraws on change.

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
- **Settings:** two toggles, **Slimecow signature** and **ReSlimed header** (on / off), replacing the Title choice.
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
- **Language selector:** the **same spot in every menu and mode**: bottom right, just above the version text
  (other menus keep that same spot even without the version text). Replaces its anchor default (Left).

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
  - **Esc:** our pause menu buttons. The vanilla button column is **kept and only hidden** in other contexts, so
    buttons other SRML mods add to the pause menu still show.
  - **Paused interface** ("Pause during menus" on): the interface that was opened (e.g. the Slimepedia overlay).
  - **Esc closes the top window first** (Settings, Save Manager, … as now); Esc on the layer's base content
    unpauses and closes everything. From the paused Slimepedia, a second Esc opens the pause menu.
  - **Core API:** modules open their own paused interfaces on the layer (socket principle). The only pause owner
    is the game's own pause, reused.
  - Modifier off: the Slimepedia doesn't use the layer (overlay with walking). Other vanilla interfaces (market,
    plots) pause through their own code and need their own skip when the modifier is off.
- **Slimepedia keys** (Mistress, 2026-11-25):
  - **Tab** (default) opens the Slimepedia on the **last page you had open**.
  - Each tab can have its **own shortcut** that opens the Slimepedia straight on that tab: **M** Map, **C** Rancher
    (character menu; the gear module's equipment screen lands here), **B** Inventory (later, once a module adds
    items), etc. Module tabs register their shortcut with the tab
    (extras registry).
  - A tab's shortcut **closes** the Slimepedia if it's already open on that tab.
  - **Tab is ignored while Alt is held** (Alt + Tab is Windows' window switch).
  - All keys are **rebindable** (our controls page); module tabs bring their own default key.
  - Crouch (Survival) is **Ctrl**, so C stays free.
- **Tab layout** (Mistress, 2026-11-25): the player picks the **side** (left, right, top, bottom) and puts each
  tab in one of **three alignment groups** (start, centre, end). Arranged by **dragging tabs** in an **edit mode**
  turned on from the Pedia **Settings** tab. Tabs can be **hidden**, except **Settings**.
- **Contacts tab** (Core v1): a **Range Exchange section** shows each request **read-only** with its **timer** and
  **requested items** (delivering still happens at the Range Exchange). **Track** adds it to the Tracker HUD
  (timer, items, amounts). More contact features (more contacts, an Economy-type module) slot in as sections.
- The mini-map is one view of the **Pedia HUD** (see "HUD", 2026-11-25), which answers "what else can minimise":
  any tab with a mini view.
- **Icons, filters, custom icons** (Mistress, 2026-11-25):
  - **More map icons** (which ones and their art: Mistress decides later).
  - **Filters:** each icon kind is a **marker layer** (Map socket); a filter turns a layer on / off, so module
    layers get filters for free. The filter row reuses the Pedia's filter buttons.
  - **Custom icons:** right-click the map → pick an icon (maybe colour / label); edit or delete the same way;
    saved **per save**.
  - **Compass:** shows **tracked** icons only (custom ones included), so the strip doesn't clutter.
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
