# Slimecow — Status overview

The project at a glance. **Read this with CLAUDE.md and the design doc every session.** Details, history and plans
live in each area's own status file (below); read the one for the area being worked on. At the end of each slice (or
session): update that area's file, then the one-liners here. Facts live in one place only: here is a summary and a
pointer, never the details.

_Last updated: 2026-11-20, end of session (Question numbers restart at 1 each session; Q-numbers in the status files are
history)_

---

## Next session — start here

Focus: **confirm the scaffold loads, then Slime Scaling**. **First ask Mistress which is next:**
1. Fix anything from the in-game load test of the three empty mods.
2. Design Slime Scaling (SlimecowEcology): discuss approach and options before code.
→ `status/Core.md`

State: scaffold committed and builds clean. It hasn't been deployed or tested in-game yet.

Rules agreed this session (details in `status/Core.md`):
- Code lives under `src/`. Area status files live in `src/.aidevs/status/`.

Later:
1. SlimecowSurvival and SlimecowQoL features (see `docs/plan.md`).

## Areas

| Area | State | Status file |
|---|---|---|
| **Core** (build, Shared, scaffold) | Builds clean; awaiting in-game load test | `status/Core.md` |

## Cross-area decisions

- Three independent mods. Shared code is compiled in from `src/Shared/`; no shared DLL, no runtime dependencies.
- One Harmony instance per feature so features can be toggled independently.
