# Slimecow — Status overview

The project at a glance. **Read this with CLAUDE.md and the design doc every session.** Details, history and plans
live in each area's own status file (below); read the one for the area being worked on. At the end of each slice (or
session): update that area's file, then the one-liners here. Facts live in one place only: here is a summary and a
pointer, never the details.

_Last updated: 2026-11-23 (Question numbers restart at 1 each session; Q-numbers in the status files are
history)_

---

## Next session — start here

Focus: **SlimecowCore**, currently the **Slimepedia device** (`status/Slimepedia.md`). Architecture: `docs/plan.md`.
**First ask Mistress which is next:**
1. **Slimepedia step 4, MARKET:** today's plort prices (icon, price, trend vs yesterday). Needs the
   `EconomyDirector` decompile (and the game's market board UI class if found). Ask before writing.
2. **Slimepedia step 6, extras registry:** how modules add sections / entries (e.g. Ecology size range).
3. Missing filter icons (Mistress draws them): Slimes, Caution, Special, Zones, Wild, Ranch, Science, Gadgets,
   Ranch Buildings. Contacts tab later.
4. Other Core candidates: Copy save, in-game save data (SRML world data), modifier registry + icons on the save card
   (only changed modifiers, +/− hint icons, "+N" chip), gamepad bindings. Details in `status/Core.md`.
Plan and discuss before each step; commit only when Mistress says so.

Research notes (vac recolour, map zone hover, world building, third person, co-op multiplayer): `status/Core.md` → "Research".

Done 2026-11-22/23 (details in `status/Core.md` and `status/Slimepedia.md`): main menu polish (loading cover,
menu character, static / random / day-sync backgrounds, ReSlimed title, movable column + language selector, menus
visible behind windows, draggable windows, button bounce + staggered intros), Save Manager three-row cards with
per-icon tooltips, Continue save-card tooltip, Slimepedia device (filters, grid, entry pages, Achievements, Map),
KitCascade pop-ins everywhere (Settings pages lazy, no prebuild), KitBounce Lift.

Don't get ahead: discuss and get approval before structural changes.

Rules (details in `status/Core.md`):
- Code lives under `src/`. Area status files live in `src/.aidevs/status/`.
- Debug logging stays on in all mods (`debugLogging` in each `settings.json`) until Mistress decides to ship.

## Areas

| Area | State | Status file |
|---|---|---|
| **Core** (hub, shared API, build) | Settings, menus + polish, Save Manager, New Game / Edit Save, Continue tooltip, UI kit motion (bounce, cascade, lift) done | `status/Core.md` |
| **Core QoL** (former SlimecowQoL) | FPS Counter, new game intro skip done and tested | `status/QoL.md` |
| **Ecology** | Slime Scaling done and tested | `status/Ecology.md` |
| **Slimepedia** (Core) | Device rebuilt: filters + grid, entry pages, Achievements, Map inside the device, remembered state done; next: Market, extras | `status/Slimepedia.md` |
| **Survival** | Crouch done and tested; needs/statuses planned | `status/Survival.md` |

## Cross-area decisions

- **SlimecowCore is the hub**: a real DLL with the public shared API; every module depends on it (modinfo
  dependency + load_after). No external dependencies besides SRML. Module division: `docs/plan.md`.
- One Harmony instance per feature so features can be toggled independently.
