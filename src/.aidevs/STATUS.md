# Slimecow — Status overview

The project at a glance. **Read this with CLAUDE.md and the design doc every session.** Details, history and plans
live in each area's own status file (below); read the one for the area being worked on. At the end of each slice (or
session): update that area's file, then the one-liners here. Facts live in one place only: here is a summary and a
pointer, never the details.

_Last updated: 2026-11-22 (Question numbers restart at 1 each session; Q-numbers in the status files are
history)_

---

## Next session — start here

Focus: **building SlimecowCore**. Architecture decided (`docs/plan.md` → "Vision" → "Architecture direction",
"Module division" (12 modules), "Core upgrade stations"): settings in JSON (Newtonsoft from SRML/Libs), settings
UI from main + pause menu buttons, Survival keeps its name (needs + statuses), Core is built first.
**First ask Mistress which is next:**
1. Done and tested 2026-11-22: unified Settings (cached), main + pause menu look, language selector, Save
   Manager, New Game / Edit Save, per-game save info. Candidates next: Copy save, in-game save data (SRML world
   data), gamepad bindings, Main Menu remake. Feature dependencies: only when the first dependent feature arrives. Event bus: only as needed. Details in `status/Core.md`.
   Plan and discuss before each step.
2. Build order after Core: decided as we go. Front-end remake planned (`docs/plan.md` → "Front-end remake"):
   Settings → Load Game → save data + New Game → Main Menu.
→ `status/Core.md`

Don't get ahead: discuss and get approval before structural changes.

State: **Core step 1 done** (SlimecowQoL → SlimecowCore with the public shared API; Survival and Ecology depend
on it) and **JSON settings sub-steps 1–2 done** (all modules use settings.json; MenuKey for menu-capable keys); all
tested in game. Slime Scaling (Ecology), FPS Counter (Core) and Crouch (Survival) work. Features apply in PostLoad;
PreLoad-only registrations (keybinds) go through `IPreLoadFeature`.

Rules agreed this session (details in `status/Core.md`):
- Code lives under `src/`. Area status files live in `src/.aidevs/status/`.
- Debug logging stays on in all mods (`debugLogging` in each `settings.json`)
  until Mistress decides to ship.

## Areas

| Area | State | Status file |
|---|---|---|
| **Core** (hub, shared API, build) | Settings, menus, Save Manager, New Game / Edit Save, loading cover, menu character, static background done; menu polish in progress | `status/Core.md` |
| **Core QoL** (former SlimecowQoL) | FPS Counter done and tested | `status/QoL.md` |
| **Ecology** | Slime Scaling done and tested | `status/Ecology.md` |
| **Slimepedia** (Core) | Device rebuilt: filters + grid, entry pages, Achievements, Map done; next: Market, extras | `status/Slimepedia.md` |
| **Survival** | Crouch done and tested; needs/statuses planned | `status/Survival.md` |

## Cross-area decisions

- **SlimecowCore is the hub**: a real DLL with the public shared API; every module depends on it (modinfo
  dependency + load_after). No external dependencies besides SRML. Module division: `docs/plan.md`.
- One Harmony instance per feature so features can be toggled independently.
