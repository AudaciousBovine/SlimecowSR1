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

## Mods
Three independent mods with no shared core DLL and no runtime dependencies between them.

| Mod | Features |
|---|---|
| **SlimecowQoL** | UI scaling, extra vac slots via upgrades, VacBack remake |
| **SlimecowSurvival** | VacPac uses energy to suck, separate stamina bar for sprinting, crouch (re-enabled, with stealth), night Tarr |
| **SlimecowEcology** | Global slime scaling (slimes, largos, plorts), and later persistence / hunger / feral / daily spawns |

Custom upgradeable plots are a "maybe, much later" idea.

## Architecture
- Shared source folder `src/Shared/`, compiled into each mod. Not a separate DLL.
- Each tweak is a feature (`IFeature` / `FeatureBase`) with its own Harmony instance, so `Disable()` unpatches only that feature.
- `FeatureRegistry` discovers features and enables them based on config. Features that can't toggle live are flagged "applies on reload".
- Config uses SRML's system. Keybinds use SRML's BindingRegistry.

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
1. ~~Scaffold monorepo~~ (done; confirm each empty mod loads in SRML)
2. Slime Scaling in SlimecowEcology. Proves the IFeature pattern end to end.
