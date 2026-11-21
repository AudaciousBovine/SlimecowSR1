# Slimecow — Status overview

The project at a glance. **Read this with CLAUDE.md and the design doc every session.** Details, history and plans
live in each area's own status file (below); read the one for the area being worked on. At the end of each slice (or
session): update that area's file, then the one-liners here. Facts live in one place only: here is a summary and a
pointer, never the details.

_Last updated: 2026-11-21, end of session (Question numbers restart at 1 each session; Q-numbers in the status files are
history)_

---

## Next session — start here

Focus: **turning the vision into a build order**. Module division decided (see `docs/plan.md` →
"Module division"; now 12 incl. Vacpack and Weather, Player module name TBD). The full vision is in
`docs/plan.md` → "Vision" (Core hub, UI, economy + skills, management depth, base building, ecology, reproduction,
night Tarr). **First ask Mistress which is next:**
1. Remaining architecture calls: settings storage (JSON vs ini); how the settings UI opens; Player module name;

   build order of the modules.
2. Then the first Core step (proposed: rename QoL → Core, move `Shared/` into it as a public API, modules
   reference Core, verify everything still loads).
→ `status/Core.md`

Don't get ahead: discuss and get approval before structural changes.

State: Slime Scaling (Ecology), FPS Counter (QoL) and Crouch (Survival) done, tested and committed. Features apply in PostLoad;
PreLoad-only registrations (keybinds) go through `IPreLoadFeature`.

Rules agreed this session (details in `status/Core.md`):
- Code lives under `src/`. Area status files live in `src/.aidevs/status/`.
- Debug logging stays on in all three mods (each `settings.ini`) until Mistress decides to ship.

Later:
1. SlimecowSurvival and SlimecowQoL features (see `docs/plan.md`).

## Areas

| Area | State | Status file |
|---|---|---|
| **Core** (build, Shared, scaffold) | Done; loads cleanly in SRML | `status/Core.md` |
| **Ecology** | Slime Scaling done and tested | `status/Ecology.md` |
| **QoL** | FPS Counter done and tested | `status/QoL.md` |
| **Survival** | Crouch done and tested; upgrades planned | `status/Survival.md` |

## Cross-area decisions

- Three independent mods. Shared code is compiled in from `src/Shared/`; no shared DLL, no runtime dependencies.
  **Under review:** the vision points to a SlimecowCore hub that modules depend on (event bus, settings UI, save
  data, shop, progression), with no external dependencies besides SRML.
- One Harmony instance per feature so features can be toggled independently.
