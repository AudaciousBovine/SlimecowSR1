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
- Layout: first draft proposed 2026-11-22, Mistress works from it.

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
  - **MAP**: closes the device and opens the game's map.
- **Layout:** categories on top; left = filter row above the entry grid; right = info panel.
- **Filters are multi-select** (any combination), plus a **"No filters"** button that clears them and shows
  everything.
- **Look:** window frame `UI_Frame_Boxy` tinted **yellow**; inner panels `UI_Frame_BoxyGlow` tinted **light blue**
  (the glow of an interface screen). Both are white 123×143 art (borders to be measured).
