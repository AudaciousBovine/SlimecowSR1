# Slimepedia (Core) — rebuild in the Slimecow UI kit

## Goal (Mistress, 2026-11-22)
- Rebuild the Slimepedia window with our kit: our look and polish, **yellow like the Slimepedia device**, and it
  should **feel like a tool, not a menu**. Populated the way vanilla does it, plus room for Slimecow extras.
- Lives in **Core** (modules add content through a Core registry). No "use vanilla" fallback setting.
- The "Slimepedia modules" upgrade station (HUD widgets, `docs/plan.md`) comes later.

## How vanilla works (decompiles: `PediaDirector.cs`, `PediaUI.cs`)
- Every opening goes through `PediaDirector.ShowPedia(id)` (key in `PediaDirector.Update`, popups, others):
  instantiates `pediaPanelPrefab`, `PediaUI.SelectEntry(id, true, id)`; `pediaUiObject` marks it open
  (`IsPediaOpen`).
- Tabs and their entry lists: static arrays on `PediaUI` (`TUTORIALS_ENTRIES`, `SLIMES_`, `RESOURCES_`, `RANCH_`,
  `WORLD_`, `SCIENCE_ENTRIES`); Science tab hidden until one of its entries is unlocked. SRML adds modded entries
  to these arrays, so reading them at open time includes other mods.
- `PediaDirector.Get(id)` → `IdEntry` (icon) or `lockedEntry` ("???") when locked; `HIDDEN_ENTRIES` are left out
  until unlocked; `unknownIcon` fallback.
- Text: bundle "pedia". All: `t.<id>`, `m.intro.<id>`. Tutorials: `m.instructions[.gamepad].<id>`, `m.desc.<id>`.
  Slimes: `m.diet`, `m.favorite`, `m.slimeology`, `m.risks`, `m.plortonomics`. Resources: `m.resource_type`,
  `l.favored_by[.<id>]` (else ui `l.favored_by`), `m.favored_by`, `m.how_to_use` (optional), `m.desc`. Ranch:
  `m.desc` + per `LandPlot.Upgrade`: `m.upgrade.name.<id>.<upgrade>` / `m.upgrade.desc...` (if present).
  Others: `m.desc`. (`<id>` = enum name lower-case.)

## Decisions
- Hook: Harmony prefix on `PediaDirector.ShowPedia` (no event / API exists; it's the single entry point): open
  ours, set `pediaUiObject`, return its GameObject. Approved by Mistress.
- Data read from the game at open time (lists, unlocks, icons, text keys); extras via a Core registry.

## State
- Steps 1–5 (Market basic, Map inside the device), Achievements and remembered state done and tested (2026-11-23).
  Next: step 6 extras registry; Market extras later.

## Design (Mistress, 2026-11-22)
- Concept: the **rancher's interface device**: what a rancher uses to look things up and interface with things.
- **Categories across the top:**
  - **CODEX**: Slimes (vanilla Slimes tab), Resources (Resources tab), Zones (World tab minus Keys, plus the ranch
    expansions Overgrowth / Grotto / Docks / Lab).
  - **GADGETS**: Gadgets (vanilla Science tab + Keys), Ranch buildings (Corral, Coop, Garden, Silo, Incinerator,
    Pond). "Tools" filter hidden for now: later equipment and module info entries.
  - **INFO**: Tutorials (Tutorials tab), Ranch (Plort Market, Ogden Retreat, Mochi Manor, Viktor Lab, Partner,
    Chroma).
  - **MARKET**: today's plort prices (icon, price, trend vs yesterday) from the game's economy; maybe locked by an
    upgrade later, open for now.
  - **MAP**: the game's map inside the device; the map key opens the device here.
- **Layout:** categories on top; left = filter row above the entry grid; right = info panel.
- **Filters are multi-select** (any combination), plus a **"No filters"** button that clears them and shows
  everything.
- **Look:** window frame `UI_Frame_Boxy` tinted **yellow**; inner panels `UI_Frame_BoxyGlow` tinted **light blue**
  (the glow of an interface screen). Both are white 123×143 art (borders to be measured).

## As built (steps 1–3, tested 2026-11-23)
- **Files** (`src/SlimecowCore/Pedia/`): `SlimepediaFeature` (Harmony prefix on ShowPedia), `PediaWindow` (device,
  tabs, header, hints), `PediaCatalog` (categories, filters, tag tables, entries from the game), `PediaGrid` (filter
  chips + entry grid), `PediaPage` (entry page). Kit: `KitFrameButton` (frame sprite + colour per state, left /
  middle / right clicks, bounce, tooltip).
- **Device:** 1600×1000, yellow `UI_Frame_Boxy`; the game's `slimepedia_logo` (from its pedia prefab) as header;
  blue `BoxyGlow` screen with blue panels; icon tabs along the bottom (orange; hover green glow; open / pressed dark
  green), tight spacing; filter hints bottom left (mouse icon + Mistress's hint symbol; Shift keycap + double plus).
  Esc pulled in by the Boxy art edge (`KeyCap.CloseKey` offset). UIInputLocker; Esc / Menu Back / Slimepedia key
  close it (`MenuKey(..., ignoreHeld: true)`). Plain key (BASICS) reopens the last category of the session.
- **Filters:** 6 per row in their own frame (grows with rows). Main filters (CODEX: Slimes, Food, Resources, Zones,
  Other; INFO: People, Tutorials, Other; GADGETS: Science, Gadgets, Ranch Buildings, Other); a selected main opens
  its subfilters in row 2 (Slimes: Veggie / Meat / Fruit Eater, Dangerous / Caution / Harmless / Special; Food: Meat
  / Fruit / Veggie; Zones: Ranch / Wild); Undiscovered is an always-shown subfilter (last). Left = Contains (green),
  middle = Include (yellow), replacing the same level's selection; Shift adds; same click again deselects; right =
  toggle Hidden (red, stays). Off = blue Boxy, modes = BoxyGlow. Undiscovered entries ignore detail subfilters (they
  only carry their group tag: no spoilers) and always show unless excluded.
- **Danger table:** Dangerous = Saber, Tarr, Feral; Caution = Rock, Crystal, Hunter, Dervish, Tangle, Rad, Boom,
  Fire; rest Harmless. Special = Quicksilver, Glitch, Gold, Lucky, Largo, Gordo, Party Gordo, Echo Note Gordo.
  People = Ogden, Mochi, Viktor, Partner. Science = Refinery, Fabricator, Blueprints, Extractors, Drones.
- **Grid:** 5 per row, no backing; hover green glow; selected dark blue; name tooltip.
- **Page:** portrait, title (wraps, shrinks to 26), intro; vanilla sections as cards (labels from the "ui" bundle:
  l.diet, l.favorite, l.biology, l.risks, l.plorts, l.resource_type, l.favored_by, l.how_to_use, l.instructions,
  l.about; ranch plot upgrades).
- **Icons:** filter art `Icon_Pedia_Filter_<Icon>` (per-filter name in the table; game icon placeholder until drawn).
  Missing: Slimes, Caution, Special, Zones, Wild, Ranch, Science, Gadgets, Ranch Buildings.
- Lessons: KitScroll viewport pivot top-left (auto-hide bar shrank it from both sides); a Unity pivot change alone
  moves a stretched rect (re-apply offsets).

## Achievements + Map (2026-11-23, tested)
- **Tabs:** Codex, Gadgets, Info, Market, Achievements centred; Map anchored right. Pause menu Achievements and
  Slimepedia buttons hidden (`PauseMenu.achievementsButton` / `pediaButton`; Awake only shows them once).
- **Achievements** (`Pedia/PediaAchievements.cs`): one whole-screen panel; overall progress (ui
  m.achieve_overall_progress); cards 3 per row in vanilla order, rebuilt in the kit (icon greyed until earned, check
  mark, name, requirement, progress bar + m.achieve_progress for counted unearned ones). Cards cascade in one per
  frame on the first visit per device open, replay the pop-in on later visits. Hidden by alpha, not by deactivation
  (TMP re-sizes texts on re-enable).
- **Map:** superseded by "Map in the device" below.

## Map in the device + remembered state (2026-11-23, tested)
- **Map tab** (`Pedia/PediaMap.cs`): borrows the live `MapUI`: switched on with its own Canvas disabled (hides frame,
  title, counts, close button, MapControls); only its `Scroll View` is moved into the device screen (whole screen).
  Leaving the tab / closing the device puts it back and calls `MapUI.Close()`. Disruption lives inside the scroll
  content (UI dump), so it comes along. Centring on the player + kept zoom are vanilla (`RefreshMap`).
- **Info card** top-left over the map: zone name, keys / treasure pods with the game's `map_counter_*` icons (only when
  the game shows its line); dark sea blue `UiStyle.MapCard`, ~70 % opaque, white text (Mistress).
- **Hooks** (SlimepediaFeature): prefix `Map.OpenMap` (map key + map data nodes; queues the zone reveal) opens the
  device on the Map tab, vanilla map if that fails; prefix `Map.CloseMap` closes the device while it shows the map.
  Esc can't close MapUI meanwhile (`BaseUI.Closeable` = !IsPediaOpen). Old MapWatcher removed.
- **Map controls:** mouse wheel + drag (and gamepad, vanilla `MapUI.Update`) are enough for now; Mistress may want
  buttons later (ours or the game's `MapControls`).
- **Remembered (this game launch):** last tab (any, incl. Market / Achievements / Map); per category: filter modes,
  selected entry, grid scroll (restored after the tile cascade, as its last queued step; not saved mid-cascade).

## Market, basic (2026-11-23, tested)
- `Pedia/PediaMarket.cs`: whole-screen panel like Achievements. Title (pedia `t.plort_market`), "Market closed" in
  the daily shutdown, **every plort** (an exchange lists them all, Mistress) in the board's order, 4 cards per row
  (cascade, replay on later visits): icon, name (actor `l.<id>`), today's price + coin, change vs yesterday (board
  arrows + amount, `UiStyle.TrendUp` / `TrendDown`); no arrows when the mode's market isn't dynamic.
- Data: `EconomyDirector.GetCurrValue` / `GetChangeInValue` (prices update once a day at hour 0, so prev =
  yesterday), `IsMarketShutdown`. Order, arrows, coin from the loaded `MarketUI` (world or prefab); fallback: the
  economy's `baseValueMap`, signed text, no coin.
- `GameText.Get(bundle, key, fallback)` added (any game bundle).
- Later ideas: sorting, best / worst highlight, price history (own save data), upgrade-locked tab.
