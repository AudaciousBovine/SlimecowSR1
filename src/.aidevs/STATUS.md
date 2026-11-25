# Slimecow — Status overview

The project at a glance. **Read this with CLAUDE.md and the design doc every session.** Details, history and plans
live in each area's own status file (below); read the one for the area being worked on. At the end of each slice (or
session): update that area's file, then the one-liners here. Facts live in one place only: here is a summary and a
pointer, never the details.

_Last updated: 2026-11-24 (Question numbers restart at 1 each session; Q-numbers in the status files are
history)_

---

## Next session — start here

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
- **Deferred during the restructure** (in `Legacy/Deferred/`): achievement reset, to come back as a feature (not in
  settings).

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
