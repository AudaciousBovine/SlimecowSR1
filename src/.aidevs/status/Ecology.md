# Ecology — SlimecowEcology

## Slime Scaling
**State:** done and tested in-game 2026-11-20. 129 prefabs scaled, all checklist items passed, no errors.

**How:** `Features/SlimeScaling.cs` scales slime / largo / plort prefabs once at PostLoad via
`LookupDirector.GetPrefab`, storing originals so Disable restores them. Mass = original × scale^`massExponent`.
Zero per-spawn and per-frame cost.

**Decisions**
- Prefab approach (as in ResizeableSlimes), not the `OnActorSpawn` event or a Harmony patch.
- Types come from the game's `Identifiable.SLIME_CLASS` / `LARGO_CLASS` / `PLORT_CLASS`. Gold and Lucky are scaled.
  Tarr (`IsTarr`) and Gordos (`IsGordo`) are excluded.
- `massExponent` default 1 (linear).
- `plortMatchesSlimeScale` makes plorts follow `slimeScale`.
- All scales clamped to `minScale`/`maxScale` (0.25 / 4). If min > max they are swapped.
- Actors already in the world keep their size. Changes need a restart (no config-changed hook known).

**Test checklist**
1. Slimes, largos and plorts scaled (tested at 2× / 1.5× / 0.5×). Defaults now 0.9 / 0.75 / 0.9.
2. Tarr and Gordos unchanged.
3. Vacuuming and shooting a slime keeps its size.
4. Largo formation spawns a scaled largo.
5. Saved slimes come back scaled after reloading.
6. Vac pull speed on heavy slimes (does mass affect it?).

**Open questions**
1. Do SRML-registered modded slimes end up in `SLIME_CLASS`? (Matters once other slime mods are on.)
2. Does mass affect vac pull speed? Untested (2026-11-21). Check in dnSpy (`WeaponVacuum` / `Vacuumable`: force vs fixed speed) or by testing massExponent = 3 with 2× slimes.
