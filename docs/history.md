# Slimecow — History

Every feature set we worked on, oldest first, one line each. Built from the git log (dates are commit dates; work
can land a day later than it was done). Details live in the commits, `STATUS.md`, the status files and the design
docs; this file only says **what** and **when**.

**Updating it:** at the end of each slice / session, add the new feature sets under the day's heading (new heading
for a new day), together with the status updates. Pure documentation commits fold into the phase they belong to.

---

## Before the restructure

### 2026-11-20: Start
- Scaffolded the Slimecow monorepo; logging fixed.
- Startup load studied (Unity loading the MainMenu scene).
- First features: Slime Scaling (Ecology), FPS counter (QoL).

### 2026-11-21: Vision and Core foundations
- Crouch (Survival).
- Vision sessions: Core hub, economy, skills, base building, ecology lifecycle, reproduction (Gordos vs Tarr
  mitosis), night Tarr / slime sleep, Vacpack and Weather modules, radiation / fatigue / hunger, upgrade stations.
- Module division (11 modules) and the naming rule.
- SlimecowQoL became **SlimecowCore** with a public shared API.
- Core JSON settings + MenuKey; Survival and Ecology moved onto them.
- First Settings UI: UI dump tool, main menu Slimecow button, UI kit, keycaps, tooltips, subtabs, section headers.
- Plans: settings tab contents, gear system, game modes.

### 2026-11-22: The big UI day
- Settings polish: text boxes, font dropdown, sliders, colour presets, colour picker, hold-to-confirm, Menu Back /
  Proceed / Delete keys.
- Unified Settings: Main / Game / Controls tabs, resolution with a keep dialog, key bindings (incl. other mods').
- Main menu: bubble buttons, version text, language selector in every menu, About / DLC moved into Settings, SR2
  advert toggle.
- Pause menu: bubbles, Quit To Menu / Quit To Desktop.
- Save Manager (replaced Load Game); New Game / Edit Save window.
- Save info: per-game `.slimecow.json`.
- Main menu look: loading cover, menu backgrounds (static / random / day sync), ReSlimed title, movable column,
  three-row save cards, Continue tooltip, KitBounce / KitStagger button feel.
- Slimepedia step 1: the rancher's device replaces the game's Slimepedia.

### 2026-11-23: Slimepedia
- Catalogue, filters and grid; Achievements tab.
- KitCascade pop-ins everywhere.
- Map inside the device; Market tab (basic).
- New game intro skip.
- Research notes: vac recolour, world building, third person, co-op, Ambience module.
- Plans: two UI layers, extension points, asset sources, theme palettes.

### 2026-11-24: Slime colours
- Slime roles: Pink = surfaces, Phosphor = actions, Boom = danger.
- System UI restyled in them, incl. key slots and two-layer mouse icons.
- **Survival and Ecology removed** to finish Core first (code in git history).

## The restructure

### 2026-11-25: Start, plus theorising
- Mistress's folder structure; all old code moved to `Legacy/`.
- Back: ModLog, JsonFile, VanillaText, setting types, SettingsGroup / SettingsRegistry / CoreSettings, UIStyle,
  sprite library split, TitleTransition.
- Theorising: upgrades, HUDs (Compass, Notifications), ranch interfaces, hologram spots, Hardcore, Core v1 scope,
  New Game / Load Game with the Ship theme, Sandbox.

### 2026-11-26: Title screen
- UIBounce, TitleLogo, colour preset library, bubble title buttons, title entrance.
- Title add-ons (Mistress's Slimecow and Reslimed art).
- Language selector in the bubble style.
- UI layers: layer stack, draggable windows, window kit (UIWindow, scroll lists, capsule buttons, slot cards).
- **Mods menu**, the first real layer.
- Design: Mini-map.

### 2026-11-27: Loading screens, Settings start
- Title replays on every return to the menu; our own loading screens.
- Mistress's 12 backgrounds.
- Settings window slice 1: tabs, Bool and slider rows.
- Design: Survival (injuries, thirst, clocks, philosophy), game categories.

### 2026-11-29: Settings window finished
- Dropdowns, text boxes, colour rows, colour picker, player presets.
- Main / Gameplay / Display pages, Reset Options, cracks on hold buttons.
- Controls: MenuKey, key slots, ControlSettings.
- Tooltips, About page, Manage DLC window, "Use Slimecow defaults".

### 2026-11-30: Pause menu, localization start
- Pause menu: PauseScreen + UIPauseMenu, bubbles, Quit To Menu / Quit To Desktop.
- Namespaces `Slimecow.Core.<TopFolder>`.
- Localization slice 1.
- Design: Core v1 scope, Career profiles.

### 2026-12-01: Localization finished, Career start
- Localization slices 2–5: English in code, every Core text translatable, players' language files, game text
  overrides.
- Fix: Boom slime exploding on the main menu.
- Title Screen options: background, Slimecow signature.
- Career profiles slices 1–2: profiles, a save folder per profile.
- Main menu layout: Play at game start, top / bottom groups.
- Career slice 3a: Career button and Career menu.
- Design: New Game window, Career options.

### 2026-12-02: Career finished, New Game window
- Career slices 3b, 3c, 5, 6: create, delete, career achievements, ranch achievements.
- Intro skip back from `Legacy/`.
- Window Back button; keycap and text centred together.
- README and Mistress's design log drafts (origin, design philosophy, title screen pet peeves, rethinking saves).
- New Game window slices 1–4c: Contract, Rancher Information, Bag Check-In, Trip Summary, Travel To The Range
  (committed 2026-12-03).

### 2026-12-03: Polish and sound
- Background split: Background Mode + Static Background.
- Export Game Icons; game icons in the New Game window.
- Polish: Vacpack / Boots art, E keycap on Play, scroll fixes, text centring rule.
- Career stat icons; every menu bounces away on close.
- Sound effects: VanillaSounds, Export Game Sounds, SoundEffectLibrary.
