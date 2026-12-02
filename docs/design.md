# Slimecow — Design (theorising)

Theorising sessions write here; `docs/plan.md` holds the architecture and older notes (with pointers to this
file). Moved out of the plan on 2026-11-25 so two sessions don't write to the same file.

## Theorising status (start here)
_Last updated: 2026-12-02. Theorising sessions read this instead of `STATUS.md` (which is for building) and
update it at the end of each session._

**How we work:** Mistress designs, I listen: short notes ("Noted"), small numbered suggestions and questions,
answer her questions first. Write decisions here as they land (Core / game-wide here, modules in `docs/modules.md`);
commit only when she says, and only these files (`git commit -- docs/design.md docs/modules.md`; another session
may be working in the same repo). Game code questions:
reflection scripts (CLAUDE.md → "Getting a type's real API").

**Designed (2026-11-25/26):** Core v1 scope; Upgrades (method 2); Slimepedia keys, tab layout, Contacts tab;
HUD (shared base + 12 HUDs, draw / stow on R, Rancher and Settings tabs); Ranch interfaces + the Ranch station
Overview; World hologram spots; Map icons / filters / custom icons; Mini-map; New Game (Ship theme, game mode /
difficulty split, Hardcore checkbox, names) and Load Game (Save Manager, device look); Sandbox (research +
targeted removal + vault unlock); Hardcore (`docs/plan.md` → "Game modes", now superseded by the split here).

**Designed (2026-11-27):** game categories (Game mode / Difficulty Casual-Adventure-Expedition-Nightmare /
Gameplay Survival + Hardcore); Tarrmageddon (idea); Career (variety, not power); multiplayer (co-op + visiting);
lore start (7Zee, arrivals). All under "New Game and Load Game".

**Designed (2026-11-30):** Core v1 scope updated (three selections; Hardcore; Casual / Adventure stay vanilla;
Expedition / Nightmare later; Story + Rush + Sandbox; Career profiles). Column picking + Edit Save rules; Hardcore
death (knockout screen, lock at knockout); save slot contents (icons + values, level slot reserved for Leveling);
save slot icon pop-up; Career profiles (Career button at the top of the main menu,
Beatrix = the vanilla profile, profile menu + cards, per-profile achievements and icons, deleting / moving saves,
profile selector on New Game / Load Game); the later Career story (7Zee debt, transfer share, Pack up and leave,
Retired saves, starting perks, Career journal; tone: never punishing, almost absurd). All under "Core v1 scope"
and "New Game and Load Game" → Career.

**Designed (2026-12-01):** the New Game window (one window, page tabs + Back / Next; Boarding / Contract / Supplies
/ Summary; Ship-theme body with device-theme screens; start only from the Summary; last options per profile, else
Story + Adventure; "Ranch 1, 2 …"); the Contract page (three columns, Add modifier, description window, contract
summary with the profit margin, hidden in v1); modifiers (overrides of difficulty values, green / red + / − against
the chosen difficulty); Edit Save = the Summary window (only easier); profile creation = the trip from Earth (names,
Earth contact Casey renameable, used in Story too; 7Zee's orbital station); first install (Play → new profile or
Beatrix); the emergency contact (per save, default 7Zee Emergency Contact Services, knockout perks + itemised
bill later); rule: build page slots now, fill them later; unbuilt tiers / modes hidden. Career options (later):
Hardcore profile tick box, Iron Rancher (+ Survival and Messy, needs those modules). v1 principle: the working
foundation first. Save slot: shows the slot name (not the character name) and the emergency contact icon; three
rows (name + setup, time, progress). All under "New Game and Load Game" → "Layout" / "Save slot" and → Career.

**Open (pick up here):**
1. New Game: page names (Boarding, Contract, … still working names), the special loading screen, the Save
   Manager's device look, the profile creation screen's look. Career: the profile menu's layout, the starter icon
   set, what the Hobson teleporter option does to a Career. Modifiers: the full list (one item forgotten).
2. Translation feature (English only; add-ons translate): its own design.
3. Mini-map: ranch area images on the ranch (maybe).
4. Map: which new icons and their art (Mistress decides).
5. Action slots: when they slide out (comes from another mod).
6. Upgrades: the purchase menu facelift (not theorised yet).
7. Runtime checks when built: Sandbox journal progress values, the Glass Desert teleporter's progress, whether
   SR1 unloads far ranch areas, which vanilla modes set `suppressStory`, vanilla profit total, how the game stores
   saves (save slot numbering, saves under profiles).
8. Lore: Mistress brings wiki pages; decide what Slime Rancher is lore-wise (plort buyers, companies).

**Focus (Mistress, 2026-11-27): Story mode first.** Refine Story based on Slime Rancher's own vision: you play
Beatrix, it's her journey. **Not more story**, but polish what exists and make **progression more interesting**.
Survival (richer interactions with the world) and Hardcore are gameplay, so they fit Story too. Other game modes
(Sandbox, Rush, Tarrmageddon, Crash Landing) come after Story is properly fleshed out.

**Next session starts here:** the rest of open item 1 (loading screen, Save Manager look, Career profile menu),
or lore (open item 8; Mistress runs lore in
another session) and then Story progression:
where vanilla progression feels flat, whether "more interesting" means pacing, goals or rewards, and which moments
feel most "Slime Rancher". Module ideas from 2026-11-27 (World scale, World generation): `docs/modules.md`.

## Core v1 scope
Scope set by Mistress, 2026-11-25. **Principle (Mistress, 2026-12-01): v1 is about building the working
foundation**; extras (Career options, debt, perks) come after. Comes **after the Core restructure** (`STATUS.md` → "start here"). Designs in the sections named (all in this file unless noted):
- **Upgrades:** bought upgrades listed on the Rancher tab (vanilla + other mods) and a freshened purchase menu
  ("Upgrades: Core's part vs the gear module").
- **Slimepedia keys + tabs:** Tab opens the last page, per-tab shortcuts, rebindable; player tab layout;
  Contacts tab with the Range Exchange section ("Slimepedia keys", "Tab layout", "Contacts tab").
- **HUD:** the shared base + Vitals, Effects, Action slots, Devices, Tracker, Status bar, Info, Zone, Pedia,
  Compass, Notifications, Overlay; draw / stow on R; Pedia Rancher (C) and Settings tabs ("HUD").
- **Ranch interfaces:** Ranch station, Purchase station, Contacts screen, expansion terminals, Home station,
  plots via Pedia linked mode ("Ranch interfaces").
- **World hologram spots:** map nodes → Pedia Map; journals → information tab, hologram off once collected
  ("World hologram spots").
- **Map:** more icons, filters, custom icons ("Slimepedia additions").
- **Difficulty + New Game (Mistress, 2026-11-30):** a save has **three selections**, on New Game and in Edit
  Save: **Game mode**, **Difficulty**, **Gameplay**. Core v1 adds **Hardcore** (a Gameplay selection, any tier),
  keeps **Casual and Adventure exactly vanilla** (only our own tiers change things), and gets a **new save slot design** and a **new New Game menu** ("New Game and
  Load Game"). **Core holds all four tiers**, but **Expedition and Nightmare come in a later update** (not in Core
  v1; **hidden** in the difficulty column until built). **Game modes in v1:** Story and Rush (vanilla) + **Sandbox** (ours).
- **Career profiles** are in **Core v1** (Mistress, 2026-11-30): persistent data that saves are **stored under**
  and **contribute to** ("New Game and Load Game" → Career). **v1 is only the profile itself**: it holds the
  profile data (saves stored under it), **no features yet**; features are added as we go. **Later:** Pack up and
  leave (confirm → transfer share → a **summary screen** breaking it all down), newbucks score, the debt,
  spending (perks, supplies), the Career journal.
  - **v1 profile card:** icon, name, **achievement completion**. Not Slimepedia completion: the Pedia is **per
    save** (a lifetime Pedia comes later).
  - **Achievements per Career (Mistress, 2026-11-30):** vanilla's are lifetime (game profile-wide) with a reset
    button; ours are **held separately in each Career profile** instead. (The deferred "achievement reset"
    feature in `Legacy/Deferred/` meets this.)
  - **First install:** the default **Beatrix** profile **is the vanilla profile**: it takes over the current
    progress (vanilla achievements, existing saves). It's **always there and can't be edited** (no rename, no
    delete).
  - **Saves per profile:** **Continue** loads the current profile's latest save; **Load Game** lists only the
    current profile's saves. **Load Game and New Game also have a profile selector**, so you can switch without
    going back through the menus.
  - **Hardcore profile (Career tick box, Mistress, 2026-12-01; later, not v1):** a **death disables the whole
    Career** (Hardcore at the Career level). Ticked **only at profile creation**, fixed for good; **every save in
    that Career is Hardcore**, and **Casual is greyed out**.
    - **A fallen Career** stays in the profile list as a record, marked e.g. **"Hardcore - Fallen"**.
    - **Unlocking:** **untick Hardcore profile**; it becomes a **regular Career**. Its saves **stay Hardcore**:
      untick Hardcore **on each save** in Edit Save. While the profile is Hardcore, a save's Hardcore can't be
      unticked.
  - **Iron Rancher (Career option, Mistress, 2026-12-01; later):** the Hardcore profile's rules **plus Survival and
    Messy (coatings) always on** and **Adventure or harder**. **Only exists when those modules are installed.**
    The name comes from vanilla's shelved Iron Rancher Mode ("Lore" → unused content); **"Steel Rancher"** was
    considered. As modules are added, more Career options like this can follow.
  - **Profile icons** unlock **like save slot icons**, probably **the same set**. A **small starter set** is
    always unlocked; other unlocks are **per profile**.
  - **Moving saves:** a save can only be moved **into the Beatrix profile** (never between your own profiles).
  - **Deleting a profile:** the delete dialog offers both: **"Move saves to Beatrix"** (the normal button) and
    **"Delete saves too"** (a hold-to-confirm Boom button with a **big warning**). Losing saves always takes a
    deliberate extra step. A fresh start = **create a new profile**.
  - **Where you pick it (open, Mistress thinking):** (a) a new main menu button **Career profile** showing the
    current profile's name (a big button, two buttons, or a button with a label); or (b) a **Play** button in
    place of Continue / New Game / Load Game that opens a **card with your current profile**.
  - **Leaning (a)** (Mistress: it must be **self-explanatory**): a **Career button** with the profile's **icon +
    name**, a bit like a title; **different from the other menu buttons** (bigger or longer). Clicking it opens
    the **Career profile menu**.
  - **Placement:** the Career button is at the **top of the button column**, with **Continue / New Game / Load
    Game** underneath.
  - A Career profile has an **icon** and a **name**. The **default profile is "Beatrix"** (with a Beatrix icon).
  - **Career profile menu:** **Create new profile**, **Delete profile**, **Select profile**. Profiles are
    **cards** showing **Slimepedia completion**, **achievement completion**, **current newbucks** and **current
    debt**.
  - **The 7Zee debt (lore idea, Mistress, 2026-11-30), for a grander story:** becoming a slime rancher cost
    **about a billion newbucks or more**. **7Zee Corporation sponsored it**, so they more or less **own you until
    you pay off** the exorbitant debt. The Career carries the debt.
    - **The Career's main goal:** every adventure (save) contributes to paying it off; an overarching story that
      makes sense of the career.
    - **Pay it twice:** you can't go back until the debt is paid, and **going home costs the same again**. So:
      pay off the debt, then you finally **make money of your own**, ideally enough to go home **with a profit**
      (it's a job, after all).
    - **Tone: no real gravity.** A silly reminder of how expensive the career change was, **just for fun, just
      for narrative**.
    - **Freedom from 7Zee:** a little story step of **buying your own vessel**, and maybe **other equipment
      models** (ties to Miles Tech as the rival brand, "Lore" below).
    - **Told through menus and values** tied to the Career, not through cutscenes.
    - **How money reaches the Career (Mistress, 2026-11-30):** 7Zee takes a cut **more than once** ("true
      capitalism"): a cut **from every sale** (flavour only: **vanilla prices are already after the cut**), and
      again when you **end the save by leaving** the ranch. You leave
      with your current newbucks and transfer **only a share** to the Career.
    - **Transfer share** (working values): **base 25%**; each **difficulty** tier above adds about **+10%**; each
      **harder modifier / gameplay option** about **+5%**. **Crashland** and **Tarrmageddon** add a lot, so with
      other options the share can **pass 100%** (e.g. 120%): that's fine, 7Zee **compensates you for the
      ordeal**. **Why:** an incentive to play with harder options.
    - **Leaving (Mistress, 2026-11-30):** possible **any time**, through a new **"Pack up and leave"** button,
      maybe at the **ranch house** (Home station). **Leaving costs money** (7Zee has to send a ship to pick you
      up), the amount depending on difficulty and the rest. So you must earn enough to even **qualify** for a
      transfer. **Doesn't affect gameplay**: a second, tongue-in-cheek layer about capitalism.
    - **After leaving:** the save gets a **Retired** tag and is **paused**. You can **always go back**, any time,
      but **returning costs money** too, and you arrive with **0 newbucks** (what you earned left with you).
      Maybe **some time passes** while you're away. The return trip is paid from the **Career's newbucks**, or,
      as an option, **added to the debt**.
    - **Debt payments:** **half of every transfer always goes to the debt** automatically; the other half is the
      Career's newbucks. A **very slow build-up** on purpose: casual players may **never pay it off**, and that's
      fine (it's an extra).
    - **Debt paid off:** a special **notification** ("Congratulations, you've paid off all your debt; you're free
      from 7Zee's grip"), then the option showing **what it costs to go back to Earth**. Later a **hidden option**
      appears: **buy your own vessel** (maybe also **build** one).
    - **Going back to Earth** doesn't end the Career. Start another save afterwards and you're **in debt again**
      (you had to be flown out once more): it can **repeat forever**, which is the joke. (The new save is still
      free to start; the debt is Career flavour.)
    - **Secret option:** use **Hobson's space-and-time teleporter** (unlocked at the very end of the Glass
      Desert) instead. Just for fun: what state the Career goes into is open.
    - **What the Career is:** it **tracks your progression, journey, gaming habits and decisions**, in a silly
      capitalist way.
    - **Career journal (idea, Mistress liked it):** a journal section that retells your Career as a story, e.g.
      "You left Earth to become a slime rancher on a 1 billion newbuck loan … went home … came back and were in
      debt again … went to the Glass Desert and rewound time to before you went home, debt free". The teleporter
      can do exactly that: **rewind the Career** to a debt-free point.
    - **Tone rule (Mistress): never punishing, almost absurd.**
    - **Why the Career matters (Mistress):** it's **permanent outside the save slots**, so there's a lot to do
      with it, narratively and just for fun.
    - **Save slot icons** unlock through **achievements** and the like (not bought).
    - **Spending Career newbucks (Mistress, 2026-11-30): starting perks**, bought per new save to **expedite the
      start**: **more starting money**, **starting upgrades** (e.g. upgraded health, the jetpack already), and
      **starting supplies** on a **supply screen** (e.g. a stack of food). Supplies are limited to the **default
      four inventory slots** until another module adds more. **Permanent buffs** come later, from other modules.
      (Loosens the earlier "variety, not power" rule: perks are bought with Career money, per save.)
      **Perks never change the transfer share**: only game mode, difficulty, gameplay options and modifiers do.
    - **New saves are free.** Rule (Mistress): **no penalty for playing the game**; costs belong only to the new
      Career features (leaving, returning).
    - **Later versions (advanced):** the ranch changes while you're away: **decay**, **slimes escaping**, and so
      on.

## Upgrades
### Core's part vs the gear module (theorising, 2026-11-25; method 2 picked)
How much of the gear system above Core carries. Two methods were weighed.

**Method 2 (picked):** Core stays "improved vanilla".
- Core **lists the upgrades you've bought** (on the Pedia's Rancher tab): vanilla upgrades plus upgrades added by
  other mods, so other people's mods keep working.
- Core **freshens up the vanilla upgrade purchase menu**.
- The whole equipment / module system belongs to the **gear module** that enables it. Core only provides the
  extension point: modules can add Slimepedia tabs and hide Core's upgrade tab (the extras registry, Slimepedia
  step 6).
- If another module ever needs to add gear, it depends on the **gear module's** public API, not Core's.
- Why: simplest first; nothing built before it has a user; other mods' upgrades show up on their own (method 1
  would need an "Other" slot for them); Core holds no gear concepts.

**Method 1 (not picked, kept for reference):** the equipment base lives in Core.
- Core builds the equipment screen and module screen (a Slimepedia tab) and ships a built-in **Vanilla equipment**
  with locked module slots showing the vanilla upgrades you own. Within a line, the newest upgrade overwrites the
  previous one (one slot shows the highest level); upgrades not owned show as empty module slots.
- Eight pieces, every piece shows its sprite (Mistress draws them), a description and a module menu:

  | Piece | Vanilla upgrades |
  |---|---|
  | VacGun | Pulse Wave, Golden Sureshot |
  | VacPack | Tank Booster levels, Water Tank |
  | VacCore | Energy |
  | VacBody | Health |
  | Boots | Boot upgrades |
  | Jetpack | Jetpack upgrades |
  | Pedia | Treasure Cracker |
  | Clothes | none (shows its sprite, description and an empty module menu) |

- When the gear module is installed, the vanilla equipment is hidden and replaced by real, swappable gear.
- **Conversion** (also applies to method 2): the gear module, not Core, converts already-bought vanilla upgrades
  into modules on load, **only for saves created without the module** (a per-save mark, e.g. SRML world data).

The eight-piece layout and the conversion rule carry over to the gear module. The equipment screen is a
page of the Pedia's **Rancher** tab (shortcut **C**; see "Slimepedia keys"; replaces the 2026-11-21 "key, e.g.
B" note).

## Ranch interfaces
_Theorising, Mistress, 2026-11-25._
Updates `docs/plan.md` → "Core upgrade stations". Objects with a screen in their model get a **themed screen**; objects with
only a button open the **Pedia in linked mode**.

| Interface | Becomes | Notes |
|---|---|---|
| **Personal upgrade terminal** (ranch centre) | **Ranch station**: the central ranch interface, a ranch summary + ranch upgrades | Themed screen. Tabs per category, using the Pedia's tab socket system (modules add tabs / sections, e.g. ranch expansions). Summary: slime count (game's ranch tracking), corrals / gardens, expansions bought, maybe profit (vanilla total or our own per-save tracking: investigate when built). **Core v1: only an Overview tab** (see "Ranch station Overview" below) |
| **Station beside the market** | **Purchase station**: the universal shop (= the planned "Market" station) | Themed screen. All personal items and upgrades are bought here (personal upgrades move here); modules add tabs. **Core v1: a Devices tab** (personal upgrades). Later, an Economy module: resources, modules, foods, slimes |
| **Range Exchange** (ranch front) | **Contacts screen**: contracts, exchanges; most NPC interaction happens here | Themed screen. Core v1: the vanilla exchange **restyled**; contacts come from a module. Remote view: the Pedia **Contacts tab** |
| **Expansion unlock terminals** | Restyled; at first only the **expansion barrier** | Sockets for upgrades from another module; more features as modules add them |
| **Plots** (corrals, gardens, silos …) | Button only → **Pedia, linked mode** | |
| **Ranch house door** (vanilla menu: 3D character scene + Sleep, 7Zee Rewards Club, Secret Styles) | **Home station** (was the planned "House" station) | A new interface; home upgrades plug in here. Keeps the 3D character scene (for now) |

## World hologram spots
_Theorising, Mistress, 2026-11-25._
Two vanilla kinds: a flat emitter on the ground plus a hologram you interact with.
- **Map nodes** (give a zone's map): **Core:** interacting opens the Pedia on the **Map tab** showing the zone
  being downloaded. **Later, a module:** disables map nodes and reveals the map by travel (**fog of war**); Core
  lets a module turn the nodes off.
- **Journal spots** (a previous rancher's entries): vanilla leaves the hologram up after reading, so you can't tell
  what you've collected. **Core:** collected entries go to the Pedia's **information tab** (re-readable), and the
  hologram is **disabled once collected**, copying what map nodes already do. Collected journals **join zone
  progress** (Zone HUD).
- Old saves: use vanilla's read records if they exist, else track per save. Not a priority: Mistress expects
  players to start a **new game** to get all features from the start.

## HUD
_Theorising, Mistress, 2026-11-25._
**Core hides vanilla's HUD and draws its own** (only one other mod touches the HUD, and we replace it). Every
vanilla piece becomes a separate, movable element. Vanilla today: slime keys, money, health, energy (bottom left);
vac slots (bottom middle); hover info (top right); day, time, mail (top left).

**Shared base (one in Core, every HUD reuses it):**
- **Element:** one independent piece (health, energy, money, one device …).
- **HUD = a group** of elements in a **frame** (its own screen). Elements move together or are pulled apart:
  - **Alt + drag** the frame = move the group; drag an element = pull it out into **its own frame**; drop it on
    another frame = join that group. Any element can start a group. While dragging, elements **light up / show
    their order** so you see what you're moving.
  - **Alt + click / right-click** = element actions (e.g. cycle the display, lock). A movement threshold tells
    click from drag.
  - A frame exists only while it holds an element. Each HUD's **first frame** is the default home for new
    elements and **always keeps its last element**; frames you create disappear when emptied. A frame whose
    elements are all hidden / disabled hides too and keeps its position.
- **Two switches per element:** **enable / disable** (owned by modules: e.g. Survival makes the HUD a Pedia
  upgrade, "start with nothing") and **show / hide** (the player's choice).
- **Edit HUD mode** (a button on the Pedia **Rancher** tab): shows **every element at full size with preview
  values** (each element gives its own, e.g. radiation 0) so hidden ones can be placed; then back to normal.
  Holding Alt alone never shows hidden elements (Alt is normal gameplay).
- **Hook per HUD:** modules add elements (id, icon, colour, order, value, when it shows, preview value).
- **Updates on change, never polled:** vanilla values update when vanilla's would (hook where they change);
  module values are **pushed** by the module that owns the logic.
- **Look:** one theme for the whole HUD, the **device theme** (as if a device shows the information). Setting:
  **frame on / off** (whole HUD; off = just the screen, less chunky). No opacity slider.
- **Layouts:** saved as groups + positions; old layouts still load (new elements go to their first frame).
  Setting: **save globally or per save**. **Reset HUD layout** button in Settings.

**The HUDs:**

| HUD | Shows | Notes |
|---|---|---|
| **Vitals** | Health, energy; hook for more (Survival's stamina) | Money and slime keys move to the Tracker |
| **Effects** | Status effects you're under: radiation; later heat, cold, wetness | Only shows while an effect is active (replaces the 2026-11-21 "reuse the radiation bar" idea) |
| **Action slots** | The vac slots, redrawn with our own keycaps | Scale; orientation (vertical left / right, horizontal top / bottom), draggable; tucks away to the **tips**, with a setting to **hide fully while the gun is stowed**; yellow like the equipment, highlighted selected slot; any slot count. Slides out only when actions are available (that logic comes from another mod) |
| **Devices** | Each device you have with a hotkey, with its keycap: vac gun (R), Pedia (Tab), gadget mode, build mode … | Equipped / selected indication; hook for module devices |
| **Tracker** | Icon + value from a source: money, slime keys, player-chosen trackers (pink slimes on the ranch / in the inventory, a plort's price, contracts, progress) | **One tracker type**; contract / progress / inventory are categories only. Sources register icon + value + changed signal. A button / key on Pedia and inventory entries starts tracking. Ranch counts use the game's own ranch tracking; inventory reads the vac slots |
| **Status bar** | Day, time, weather, mail | Like a phone's top strip |
| **Info** | What you're aiming at (crate; slime kind + diet) | Reuses vanilla's target check, redraws when the target changes; hook for module lines; Survival: a Pedia scanner upgrade (later) |
| **Zone** | The current zone (no made-up areas); **zone progress**: Gordos, treasure pods, slime keys, slime doors; a second display (Alt + click): slimes / food / resources seen there | Updates only on a zone change. Alt + click cycles the display. "Seen in this zone" is our own per-save tracking. Pedia upgrade or standard, per game mode |
| **Pedia** | A mini Slimepedia that stays on the HUD after closing: status, **mini-map**, whole market … | Opens on the last tab; Alt + click changes it; **Alt + right-click locks** it to a tab (also in Pedia Settings). Each tab offers an optional mini view (hook). Turned on in Pedia Settings |
| **Compass** | A strip showing your facing, with the map icons you've unlocked and tracked on it (the common open-world compass, e.g. Skyrim) | Same marker layers as our Map (Map socket); tracking from the Map or the Tracker; a **home** marker replaces the radar. Settings: distance under tracked markers, above / below arrow. **Per frame while shown** (cheap: strip scroll + marker rects, no allocations; skipped when you didn't turn or move; far markers capped). Survival: a Pedia upgrade |
| **Notifications** | Replaces **all** vanilla popups (unlocks, tutorials, …). Small, like a Pedia notification: icon, title, short description ("Pink Slime added to Pedia") + "press Tab to view" | While one shows, **Tab opens its page**. Stack up to a limit, then **queue**; each has a display timer (keeps running while the Pedia or a menu is open). Tutorials open their tutorial page the same way. Hook: modules send their own (icon, title, text, target page). Settings in **Pedia Settings**: stack limit, display time, category on / off. Pedia **history**: unlocks in order with a **"new" symbol** that clears when the page is opened |
| **Overlay** | Full-screen effects: vignette, blindness, heat wobble, ice creeping in when cold, red edges when injured | Not movable; show / hide. Modules register an overlay and set its strength (0–1). Edge images are cheap (fade on change); wobble / blur needs a shader (GPU cost per frame while active; may need the Unity editor). Vanilla's own effects: decided per effect |

**Draw / stow the vac gun:** key **R** (removed from vanilla's radar binding, radar entry hidden in controls; our
map replaces the radar). Stowed: gun model hidden, gun controls off, vac / shoot do nothing, Action slots tucked to the tips (or
fully hidden, by setting).
State remembered per save. Later (not early): an **action bar** for gunless interactions (petting, picking up a
slime).

**Pedia pages this adds:** a **Rancher** tab (shortcut **C**; one general character menu in v1: equipment,
health and energy, max stats such as movement speed, current radiation / effects, money, slime keys, current
upgrades, module stats; the way to see vitals with the HUD off; holds the Edit HUD button. It **splits into
several pages** once modules add content, e.g. inventory) and a **Settings** tab (the device's own immersive
settings, its own SettingsData group "Device", separate from the system settings). "Effects" = the status effects
on you now. (2026-11-25: the earlier "Status tab" and the upgrades list tab merged into the Rancher tab.)

**Performance:** nothing per frame except the mini-map (player marker, scroll), the compass and shader overlays
while active;
everything else redraws on change.

## Slimepedia additions
Additions to `docs/plan.md` → "Slimepedia as an overlay + own Map" (Mistress, 2026-11-25).

- **Slimepedia keys** (Mistress, 2026-11-25):
  - **Tab** (default) opens the Slimepedia on the **last page you had open**.
  - Each tab can have its **own shortcut** that opens the Slimepedia straight on that tab: **M** Map, **C** Rancher
    (character menu; the gear module's equipment screen lands here), **B** Inventory (later, once a module adds
    items), etc. Module tabs register their shortcut with the tab
    (extras registry).
  - A tab's shortcut **closes** the Slimepedia if it's already open on that tab.
  - **Tab is ignored while Alt is held** (Alt + Tab is Windows' window switch).
  - All keys are **rebindable** (our controls page); module tabs bring their own default key.
  - Crouch (Survival) is **Ctrl**, so C stays free.
- **Tab layout** (Mistress, 2026-11-25): the player picks the **side** (left, right, top, bottom) and puts each
  tab in one of **three alignment groups** (start, centre, end). Arranged by **dragging tabs** in an **edit mode**
  turned on from the Pedia **Settings** tab. Tabs can be **hidden**, except **Settings**.
- **Contacts tab** (Core v1): a **Range Exchange section** shows each request **read-only** with its **timer** and
  **requested items** (delivering still happens at the Range Exchange). **Track** adds it to the Tracker HUD
  (timer, items, amounts). More contact features (more contacts, an Economy-type module) slot in as sections.
- **Icons, filters, custom icons** (Mistress, 2026-11-25):
  - **More map icons** (which ones and their art: Mistress decides later).
  - **Filters:** each icon kind is a **marker layer** (Map socket); a filter turns a layer on / off, so module
    layers get filters for free. The filter row reuses the Pedia's filter buttons.
  - **Custom icons:** right-click the map → pick an icon (maybe colour / label); edit or delete the same way;
    saved **per save**.
  - **Compass:** shows **tracked** icons only (custom ones included), so the strip doesn't clutter.

## New Game and Load Game
_Theorising, Mistress, 2026-11-25 (in progress). Answers the plan's open "New Game and Load Game" point._
- **New Game = the ship:** you live on Earth and fly to the slime planet to start your career. Its own
  **Ship theme** (a role-based palette beside Pink Slime), from two game ship images Mistress found. Approximate
  colours (sample exact values when built): hull lavender white ~#E6E4F3 (shade ~#C7C3E0), navy band ~#2B2E5C,
  caramel trim ~#D9A267 (dark ~#B9824A), cyan-teal thrust ~#39D6C4 (deep ~#1FA9A6); details: panel lines,
  rivets, glass dome, the 7Z badge.
- Ideas (not decided): options on the ship's **console / flight plan**, hull panels as sections, navy bands as
  headers, caramel buttons, cyan for proceed.
- **Start button:** playful text. **"Start career"** on the **first save of a Career profile**; after that
  something like **"Travel to the Far, Far Range"** or **"To the ranch"** (Mistress, 2026-11-30).
- **Layout (Mistress, 2026-11-30 / 12-01):** **one window that goes through pages**, filled out **like a travel
  document / passport**, each page dressed up as part of the trip; Core builds the pages, **modules add to them**
  later. Page names still to figure out.
  - **Page 1, "Boarding":** **save slot name**, **save slot icon**, the **character name** (from the profile,
    shown only), the **emergency contact**: a **dropdown** of NPCs you've **befriended** (maybe a relationship
    carrying over). **Default: "7Zee Emergency Contact Services"**, the stand-in when you have nobody (corporate
    humour; Mistress, 2026-12-01). **Separate from the Earth contact** (Casey, profile).
    - **v1:** the emergency contact **slot is on the page but does nothing** (no perks, no bill), so the page
      needn't be rearranged later. Perks and the bill come **later, with the debt**.
    - **Emergency contact perks (idea, Mistress):** each contact gives a different perk, mainly about **what
      happens when you're knocked out**: one might **save you**, **help you**, or let you **keep / transfer more**
      of what you carried.
    - **7Zee Emergency Contact Services** does **absolutely nothing**, except **send you a bill** when you're
      knocked out. **Casual / Adventure:** the bill is shown, then waived as a joke ("your bill would be this,
      but a malfunction in our system lost the authorization key that attaches it to your employee ID").
      **Harder difficulties** (Expedition, Nightmare): the bill is **really charged**, and it **adds to the
      Career debt** (the debt climbs with everything that happens to you).
    - **The bill is itemised** by **how you were knocked out** (which services were needed); more line items once
      **injuries** exist (Survival). Shown in **every game mode**; only **Story** uses it in game (Casey's
    letters). Editable any time.
  - **Contract:** the **game mode is the contract you accept with 7Zee** (Story, Sandbox, Rush, …), with
    **difficulty**, **gameplay** and **modifiers** on the same page. Layout (Mistress, 2026-12-01):
    - **three columns** (game mode, difficulty, gameplay) with an **"Add modifier" button underneath** (opens the
      modifiers pop-up);
    - **Modifiers (Mistress, 2026-12-01):** the pop-up offers **every value our difficulties control**, as
      single modifiers: e.g. **profit margin**, **damage rate**, the **pause setting** ("Pause when menu open"),
      **slime hunger rate** (list grows with the difficulty rules). Each chosen modifier shows as an **icon with
      + or −** (raised / lowered), coloured by **what it means for you**: **green** when it helps (e.g. a green −
      on damage), **red** when it hurts (e.g. a red + on damage). Outside the modifier window the icons have
      **hover tooltips**. A modifier is an **override**: it **replaces** the difficulty's value (not added on
      top); the + / − compares it with the difficulty's value.
    - a **description window** for the **last selected** entry; **hovering** an entry shows its **tooltip**;
    - a **contract summary**: each pick adds **its line** with **its profit-margin modifier** (e.g. a game mode
      and its %), so the **profit margin lives here**, built up line by line.
  - **Supplies:** what you take with you (buying supplies with Career money: later). **Built in v1**, never
    empty: it shows the **gear you start with**, e.g. the **Vacpack** and the **Slimepedia** (Mistress,
    2026-12-01). The foundation for **per-mode starting gear**: e.g. **Crashland** shows "a malfunction in
    logging your equipment", and all that's listed is **your clothes**.
  - **Look (Mistress, 2026-12-01):** the **window body is the Ship theme**; the **information slots** (fields,
    selections, summary) are **blue screens**, since you fill everything out **digitally**. **One screen style**
    for everything digital: the screens use the **device theme** (the Slimepedia's dark navy screen with cyan /
    green readouts; `docs/plan.md`).
  - **Navigation:** **page tabs at the top** (jump to any page) and **Back / Next in the footer**. You can **only
    start from the Summary**.
  - **Preselected:** your **last selected options** (per profile); otherwise **Story + Adventure**.
  - **Default save slot name:** **"Ranch 1"**, **"Ranch 2"**, and so on. Numbering (per profile, skipping
    numbers in use) **depends on how the game stores saves**: decide when built.
  - **Summary:** everything on one screen, then Start; the Start button is **"Travel to the Range"** ("Start career" on a
    profile's first save, "Start button" above). **Edit Save is just this Summary window** (Mistress,
    2026-12-01), with the Edit Save rules (game mode fixed, difficulty only easier, gameplay only removed);
    **save slot name, icon and emergency contact** can be changed freely there.
  - **Profit margin** (the transfer share for when you return): shown in the **Contract page's summary** (above).
    In v1 the **contract summary is hidden**; it appears once the profit margin works (later version).
  - **Rule (Mistress, 2026-12-01): build the page slots now, fill them later**, so pages never need rearranging.
  - (Earlier idea, before the Contract page: difficulty framed as **departure date** or **travel provisions**.)
- **Profile creation = the trip from Earth (Mistress, 2026-11-30):** **creating a Career profile = starting the
  career** = boarding the ship on Earth for the **one-year cryosleep** (~1000 light years; Beatrix slept about a
  year in a 7Zee pod, "Lore") to the Far, Far Range's orbit. The profile holds your **first and last name**,
  entered there. After creating a profile you go **straight into the New Game screen** (seamless).
  - **Earth contact (Mistress, 2026-12-01):** **Casey** belongs to the **Career profile**, **renameable** (a
    friend of yours, any name). Letters come under the chosen name. **Story mode uses your chosen names too**
    (yours and the contact's); considered and dropped: Story always using the vanilla Beatrix / Casey.
  - **Lore: 7Zee's orbital station / mothership** in permanent orbit over the Range (how else would they move
    all the plorts). New saves start **from orbit**, down to a ranch.
- **First install (Mistress, 2026-11-30):** the main menu has **no Continue / Load Game, just Play**. Play leads to
  the choice: **create a new profile** or **continue as Beatrix**. A notice explains: **Beatrix keeps all your
  achievements and saves; a new profile is like starting over.** After that the menu is the normal layout (Career
  button, Continue / New Game / Load Game).
  - **A new profile** goes through profile creation again, and while it has **no saves yet** the menu shows just
    **Play** (into New Game) instead of Continue / Load Game.
- **No launch animation**; instead maybe a **special loading screen** for starting a new game.
- **Load Game** stays the **Save Manager** (saves are saves, no themed name; "Career" keeps its plan meaning:
  the profile-wide side). Only the **menu style** is themed: more of a **device look**, possibly in the ship's
  colours.
- **Save slot (Mistress, 2026-11-30):** **icons and values only, no text**; every icon is hoverable (a backdrop /
  highlight on hover) with a tooltip explaining it. Shows:
  - the **save slot icon** and the **save slot name** (the one text on the card; **not** the character name,
    Mistress, 2026-12-01); the **emergency contact as an icon**; **game mode**, **difficulty**, **gameplay** selections and **modifiers**;
  - **date created**, **last played**, **playtime**, **in-game day**;
  - **money**, **7Zee rank**, **discoveries**, **zones unlocked**, **ranch upgrades unlocked**, **slimes on the
    ranch**;
  - **level**: a slot kept **empty** until the Leveling module adds it. **Reserved for Leveling only**; other
    modules don't add values to the card.
  (The pre-restructure Save Manager already had three-row cards with per-icon tooltips; `status/Core.md`.)
  - **Layout: three rows** (Mistress, 2026-12-01): **1.** name + slot icon + setup (game mode, difficulty,
    gameplay, modifiers, emergency contact); **2.** time (created, last played, playtime, in-game day);
    **3.** progress (money, 7Zee rank, discoveries, zones, ranch upgrades, slimes, level).
- **Save slot icon (Mistress, 2026-11-30):** picked in a **pop-up** from the New Game menu. The icons on offer
  maybe come from **Career unlocks** (Career is its own design, below).
- Our own text (playful labels) goes through **our own translation feature** (its own design later).
- **Special loading screen:** e.g. the ship flying toward the planet (Mistress's ship images), building on the
  existing loading cover.
- **Game mode and difficulty are split** (replaces the single mode list in `docs/plan.md` → "Game modes"):

  | Game mode | | Difficulty | |
  |---|---|---|---|
  | **Story** | vanilla | **Casual** | vanilla |
  | **Sandbox** | story disabled | **Adventure** | vanilla |
  | **Rush** | vanilla | **Survival** | from the Survival module |

  A **Hardcore checkbox** switches the difficulty icons to their hardcore versions. **Allowed on Casual too**
  (Mistress, 2026-11-27; was disabled): "Hardcore Casual" is a funny contradiction, and dying in Casual is silly
  on purpose.
  - Any game mode combines with any difficulty (e.g. Survival Rush).
  - **Casual vs Adventure** (vanilla): in Casual, largos don't eat plorts, so Tarr can't spawn.
  - **Casual Survival** (Mistress, 2026-11-27, wish): all the Survival values and status effects, for the *feel*
    of survival, not the difficulty. Survival values never knock you out (Survival philosophy, `docs/modules.md`);
    slime hazards (Boom, Rock, Crystal, Fire) still can, as in vanilla. In effect: Casual's rules (no Tarr) + the
    Survival systems.
  - **Three categories, in progress** (Mistress, 2026-11-27; replaces the table above once settled):
    **Game mode** = the game's story or challenges (Story / Sandbox / Rush). **Difficulty** = easy / medium / hard
    (tiers below). **Gameplay** = how you play, toggles
    such as **Survival** and **Hardcore**. Survival stops being a difficulty, which makes Casual Survival a plain
    combination.
  - **Difficulty philosophy** (Mistress): **Casual**: consequences are very small. **Adventure**: some actions have
    consequences. **Hard tier**: you have to pay attention; everything has consequences if you're not prepared.
  - **Four tiers** (Mistress, 2026-11-27): **Casual** (no care in the world) / **Adventure** (stroll about,
    exploring) / **Expedition** (hard: an expedition needs preparation) / **Nightmare** (very hard). Casual keeps
    the vanilla name. **Nightmare**: even being prepared isn't always enough.
  - **What each category does** (Mistress): **Difficulty** scales numbers *and* adds or removes features (each
    module decides what its tiers change; Core holds the tier). **Gameplay** adds new mechanics (Survival,
    Hardcore). Save modifiers stay their own thing (plan → "Save modifiers").
  - **How each column picks (Mistress, 2026-11-30):** Game mode and Difficulty: **pick one**. Gameplay: **pick
    any** (a collection of big, modifier-like options). **Save modifiers** are separate and open in a **pop-up
    menu** from the New Game menu.
  - **Edit Save rules (Mistress, 2026-11-30):** **Game mode** can't change. **Difficulty** can only go **easier**.
    **Gameplay** options can only be **removed**, never added (e.g. unticking Hardcore, below). **Modifiers** can
    only change **toward easier** (remove a red one, add a green one). **Why:** otherwise you could raise the
    difficulty just before cashing out to inflate the profit margin.
  - **Game mode idea: Tarrmageddon** (Mistress, 2026-11-27; Tarr + Armageddon). Feels like a game mode, not a
    difficulty. Ideas (Mistress likes all three, to combine): **Tarr spreads** over time and the range slowly
    corrupts while you hold the ranch; **waves**, Tarr outbreaks every few days that grow each time; **last ranch
    standing**, reach a goal before the Tarr takes everything. Details later.
  - **Mistress's mock-up (2026-11-28):** New Game columns **Game modes** (Story, Sandbox, Crashland, Rush,
    Tarrmageddon), **Difficulty** (Casual, Adventure, Expedition, Nightmare), **Gameplay** (Hardcore, Survival,
    Messy = coatings, `docs/modules.md`). Per entry:

    | Game mode | Rules |
    |---|---|
    | **Story** | follows Beatrix's story; Hobson's journals; Casey's mail |
    | **Sandbox** | open world; Hobson's journals removed; Casey's mail off; Vaults unlock with an upgrade |
    | **Crashland** | crash-land on the planet; no equipment and no ranch buildings at start; needs crafting / exploration |
    | **Rush** | a 7Zee contract: make as many newbucks as you can in 5 days; no story; gold Gordos around; the ranch ends after 5 days |
    | **Tarrmageddon** | Tarr-infested world, defend the ranch as long as you can; can't leave the ranch; slimes flee to the ranch every day; Tarr attack at night; play until no slimes are left |

    | Difficulty | Damage | Passive regen | Other |
    |---|---|---|---|
    | **Casual** | ×1 | +10 / 5 s (vanilla) | Tarr can't spawn; no health damage from needs, exposure, coatings, injuries |
    | **Adventure** | ×1 | +1 / 5 s | Tarr die after a time; no health damage from needs, temperature |
    | **Expedition** | ×1.5 | +0.2 / 5 s | ×0.5 starting stats; Tarr don't die after a time; wild carnivores feral when hungry; darker nights |
    | **Nightmare** | ×2 | none | ×0.5 starting stats and gain; Tarr spawn at night; wild carnivores feral when hungry; even darker nights |

    - **Update (Mistress, 2026-11-30): Casual and Adventure stay exactly vanilla**; only Expedition and Nightmare
      change things. The Casual / Adventure rows above (Adventure's regen, Tarr dying) are dropped; the cells
      about needs / exposure damage are module rules (Survival), not the tier's.
    - **Starting stats** = max health / energy at the start; **gain** = how much each upgrade adds.
    - **Regen:** rates are placeholders (Mistress tunes them): Casual and Adventure have passive regen,
      Expedition and Nightmare only active healing (Ancient Water, sleep). The difficulty sets the base rate; with Survival on, the **hunger state scales it** (Stuffed up,
      Starving off). Open (Mistress deciding): what Hardcore does to regen now that Nightmare has none.
    - **"Only hazards knock you out"** holds on **Casual and Adventure**; **Expedition and Nightmare are less
      forgiving** (needs and the rest can damage you).
  - **Sandbox** turns off **Casey's mail** and the **story ending**; the story triggers get a deeper look when
    built, to see what else to alter or skip so it feels polished.
  - **Hardcore death (Mistress, 2026-11-30):** the **knockout screen** says your Hardcore run is over, maybe with a
    **summary** (profit made, slimes wrangled, discoveries), and a **Return to main menu** button. The save is
    marked **Hardcore - Locked**: it stays in the list but can't be loaded. The lock is set **the moment you're
    knocked out**, before the screen shows (quitting from the screen can't dodge it).
  - A locked Hardcore save is unlocked by **unticking Hardcore** in Edit Save (hold to confirm); lowering the
    difficulty is separate.
- **Career (meta-progression idea, Mistress, 2026-11-27):** a Career is a profile; **every save always belongs to
  one** (no standalone saves). Builds on the plan's Career side (`docs/plan.md` → "Slimepedia: Save and Career").
  - Achievements (and the lifetime Slimepedia) belong to the Career, not the save.
  - **Finishing a save** (e.g. leaving the ranch) **cashes out** money / a score to the Career; a new save spends it
    on a different start (configuration, some supplies).
  - **Why:** a reason to play every game mode, not just a favourite: each mode gives something the others can't.
  - **Variety, not power:** Career rewards are new *ways to start* (zone, starting slime, challenge starts,
    titles, cosmetics), not a stronger start. Keeps the "start with nothing" philosophy and the difficulty tiers
    intact.
  - **Mistress wants it regardless** (for herself). Carry-over ideas: **unlockable save-slot icons** (start with
    few, unlock more by playing); **very small power bonuses** (e.g. +5 starting health on 100) that feel rewarding
    but break nothing; **starting blueprints / crafting recipes** for variety (e.g. an explore-first start with no
    ranching; could also be a game mode or modifier). Multiplayer: see below.
  - Open (Mistress said yes to all, details later): several Careers per player; what ends a save (story ending,
    retiring any time, both) and whether it can be played on; what carries over; start options; each game mode
    cashing out its own way (Story ending, Rush timer, Tarrmageddon overrun). Idea source: roguelite
    meta-progression (Rogue Legacy, Hades).
- **Multiplayer is a real goal** (Mistress, 2026-11-27): co-op, **designed for up to 4**, but **no hard cap**; a
  note warns that more than 4 may cause issues. Since every feature would need to work with several players, new
  designs should keep it in mind (per player or shared?). Theory so far (host-authoritative, separate money /
  upgrades, the Core **player registry** rule): `src/.aidevs/status/Core.md` → "Research" → "Co-op multiplayer".
  Two kinds (Mistress):
  - **Co-op:** one shared ranch (the host's); you just play together. **Sleep: everyone has to sleep** to skip time.
  - **Visiting** (not co-op): each player keeps **their own world**, and players visit each other's ranches and
    worlds, a bit like Dark Souls. A visitor can help, just have fun, or **hinder**. Sleeping only skips time in
    your own world. Could become a **competitive game mode** (e.g. who makes more money).
    - **Your world keeps going while you visit**, like an unloaded area: it still runs, it just isn't drawn.
    - **Everything travels:** you can bring anything back, no limits.
    - **What a visitor can't do:** use the owner's ranch interfaces (plots, corrals, silos, …), so nothing can be
      deleted and **silo contents are safe**. General interfaces still work.
    - **What a visitor can do:** take anything **loose in the world**: steal slimes and garden crops, empty a
      corral and release the slimes everywhere, or start a **Tarr outbreak** by shooting a plort at a largo.
    - **Opt-in:** you choose to open your world to visitors, and being open gives **bonuses** (for the excitement).
    - Open: catch-up on return (the home world works out the time that passed; Mistress to confirm how vanilla
      unloaded areas behave), whether home time passes while you visit, which bonuses.
- **Lore (to theorise next, Mistress, 2026-11-27):** the lore decides what fits the game. Starting point: **who
  buys the plorts**, i.e. what makes slime ranching viable. The **7Zee Rewards Club** (vanilla) reads as an eccentric
  metropolitan mega-company and the expeditions' main investor. Look into the game's companies and **make up
  more**; a buyer can be a **villain or an eccentric ally**.
  - **7Zee** (vanilla): the extravagant company. You raise your rank just by giving them more money, and they give
    more extravagant upgrades and rewards. Seems to be the main player.
  - **How you got there** (from Mistress's two ship images, a general ship and a 7Zee ship): you travel on **your
    own ship** or **sponsored by 7Zee**, who bring you. Ties into the New Game ship theme and its loading screen.
  - **Rush = a 7Zee contract:** they ship you there, and you must make as much money as you can during your visit
    to make it worth it for them.
  - **Crash landing (game mode idea):** the starting version of Survival, name open. You came on purpose or not,
    but the landing failed: you spawn somewhere in the world, maybe injured, with no equipment, and find your way.
    Needs the **world grid building** system (a ranch can be built anywhere), so it's an advanced topic.
  - Ideas (Mistress: "something like that"): **each game mode has its own arrival story** (Story: own ship, taking
    over the ranch; Rush: 7Zee ship; Crash Landing: failed landing; Sandbox / Tarrmageddon: to find). The arrival
    ship could be a Career cosmetic unlock.
  - **Next:** the game's lore is deliberately vague, so Mistress decides what Slime Rancher is, lore-wise. She'll
    share wiki pages to build from.
  - **Sources (2026-11-27):** **SR1 and SR2 lore both count** (Mistress). Pages read so far: 7Zee Rewards Club
    (mails + rank table), Plort Market, Plortonomics (SR1 + SR2), ProntoMart (SR2).
  - **7Zee as vanilla shows it:** a comedy luxury brand, vain and self-aware; sells status, never buys plorts; its
    drones install machines at your ranch uninvited; out of ranks it donates your money to otter awareness.
    Rewards go cosmetic first, real gear (Ultra modules, Titan Drill, Gold Teleporter) in the top ranks. Ranks are
    nature titles (Pioneer … Golden Owl). Other ranchers exist but rarely meet ("geographic separation").
    Open: tone (comic only, or a darker "siphon" side); top ranks sell power vs Career's "variety, not power".
  - **7Zee Corporation (wiki, corrects the line above):** a giant company **on Earth** that **sends people to the
    Range to become ranchers** and **distributes and processes the plorts** bought from them. Its logo is all over
    the ranch (buildings, storage, the welcome mat); behind most ranch upgrades and plot tech; installs by drones.
    Nick imagined its Starmails voiced by Peter Serafinowicz. **Miles Tech** is Tatsuya Miles's brand, better
    than 7Zee tech; Mochi's Nimble Valley still runs on 7Zee tech because her father won't equip her (Nick
    Popovich).
  - **Decided (market structure):** **rancher → 7Zee (middleman) → named companies on Earth**; **Miles Tech is
    the rival** trying to get in. **Mochi's off-market buyers = Miles Tech**, buying around 7Zee: she still works
    for her father in secret, hoping he'll notice her. Maybe later: Miles Tech gear as a progression path for
    Beatrix (through Mochi; better than 7Zee, pulls you to the Miles side).
  - **Plort Market as vanilla shows it:** a galaxy-wide network of buyers and sellers; the ranch machine only
    sends plorts in, paid at once; prices change at midnight, hoarding is in the lore. Buyers are mostly on Earth:
    food (pink, honey), energy (rad → plortonium, dervish), military (boom), the elite (puddle water, gold),
    farms (tangle), the developing world (fire), athletes (tabby), science (mosaic, saber, quantum).
    **Mochi sells quicksilver off-market** to unknown buyers (a shadow market).
  - **Decided:** the market stays **faceless, but with named companies** behind the demand. The darker hints
    (military "research", mosaic glass and solar anomalies, the theme-park billionaire, quantum cloning) **can
    become story paths**. Tone: jokes on top, sincere moments underneath (fire, hunter; SR2 leans further).
  - **Shops (SR2, ProntoMart):** Coo-Coo Corner (6 random items a day, changes at 12:00, pool grows with places
    visited), Polestar Provisions (the full catalogue + blueprints, grows with places visited), the Night Market
    (secret, unlocked by Gigi, 20:00–4:00, own currency: Rainbow Coins).
  - **Decided (shops):** shops like these **come to SR1 Story** (vanilla SR1 buys only at the Lab fabricator,
    7Zee and the Ogden / Mochi / Viktor rewards). **Polestar and Coo-Coo are named companies** of the market (the
    sellers next to the buyers). **The Night Market and Mochi's off-market buyers are one shadow network** (a
    story path). Stock growing with places visited = an exploration progression hook.
  - **Viktor and Mochi (vanilla, manifold cube entry):** Viktor invented manifold cubes (traces of thousands of
    materials; a fabricator turns the cube into one). Mochi offered him a fortune for the formula, he declined,
    then someone tried to hack his data server; asked about it, Mochi "politely declines" to comment. A ready
    rivalry: Mochi ↔ the shadow network, Viktor ↔ science.
  - **The Range's resources (vanilla entries):** slime is in everything, shaped over ages. Jellystone = plorts
    sunk back into the earth; slime fossils; lava dust (maybe magma + slime); deep brine (slime sea filtered by
    the Dry Reef's coral, not drinkable); royal jelly (bees work honey-slime residue in); primordy oil (ancient,
    base of Slime Science); strange diamonds (bend time, used in warp tech); glass shards (from the desert's
    monoliths, believed to cause the solar anomalies); spiral steam, silky sand, indigonium, buzz wax, hexacomb,
    wild honey (energy boost), pepper jam. Survival hooks: deep brine undrinkable, wild honey's energy.
  - **The people (vanilla wiki biographies):**
    - **Mochi Miles:** daughter of billionaire **Tatsuya Miles**; sent to the Range on a "special assignment",
      believes he wanted her out of his way; gets the market's "inside track" (maybe a front: she hasn't spoken
      to him in years); lonely; claims she once caught a Gold Slime.
    - **Ogden:** ex-CEO of an **insta-food conglomerate** whose chemical food made people ill; tried to sabotage it,
      was ousted; came to grow food naturally (fruit / veggie slimes, Kookadoba, cooks: Spicy Tofu).
    - **Viktor Humphries:** rancher, scientist, amateur musician; efficiency above all (manifold cubes,
      simulations), which cut him off from people; **lost his fiddle** (can't be found in vanilla); suggested cube
      slimes; built **plort cloning and destroyed it** (BOb maybe reused it: the Chicken Cloner).
    - **Thora West:** veteran rancher, trades anything, "head of the welcome wagon" of the Range Exchange.
    - **Hobson:** adventurer; built the Lab (after meeting Viktor) and the Vaults (gold plorts for "the great
      beyond"); met Thora in the Indigo Quarry; at the Glass Desert's warp terminal chose love over being the first
      human through space and time. SR2 ending: he and Thora meet their granddaughter (the wiki ties the family to
      Gigi).
    - **BOb:** pink slimes stacked in a coat, "a normal human"; wants chickens; Viktor's colleague.
    - **Gigi Twillgers-West (SR2):** Hobson and Thora's granddaughter, **from the future**. On Rainbow Island she
      found the Prismacore; it destabilised, she **asked the wrong person for help, who wanted to exploit its
      power**; it exploded (her right arm infected). In her timeline the Range is dying (trees to metal, water to
      glass, nature phasing out). She came back through **Hobson's portal in the Glass Desert** (ruined after
      use, so she's stuck), tested Beatrix (anonymous letter + boat) and Viktor (posing as an AI), and with them
      stabilised the Prismacore; then met Thora and Hobson. She runs the Night Market's Rainbow Coin kiosk.
      Timeline: SR1 comes before SR2, so our Story sits before all this.
  - **Decided (Mistress, after Gigi):**
    - **The Night Market is Gigi's** (as in SR2). Mochi's off-market buyers need **something else** (name /
      form open). Replaces the earlier "one shadow network" decision.
    - **"The wrong person"** Gigi asked can stay **a vague company**.
    - **Corruption is a theme:** the Prismacore infects (Gigi's arm, now robotic), so the Range has corruptive
      forces. Fits the rancher's **tar coating** (Survival, `docs/modules.md`); the Prismacore is the more
      dangerous kind.
    - **Time and space travel exist** (Hobson's portal): Career can be **another run on the same world / ranch**,
      and **parallel worlds / timelines** give a lot of freedom with the world.
    - **Other timelines behave differently** (Gigi's is dying): usable for story, game modes or locations, e.g. a
      **Tarr-corrupted world**.
    - **Beatrix LeBeau (wiki trivia):** **slept a year in a pod sent by 7Zee** before arriving (Casey's letters);
      with the credits song this means FTL at about 1000× light speed, so the Range is roughly 1000 light years
      from Earth. Bee motif (name, honeycomb mug, vacpack "abdomen" and colours, worker-bee career, drones as a
      hive). Casey stayed on Earth and writes to her.
  - **Unused vanilla content (wiki, 2026-11-27)**, grouped by where it could fit (ideas, nothing decided):
    - **Game modes / modifiers:** Iron Rancher Mode (shelved 1.4.0: multi-day plort quotas, mixed rules) and its
      6 modifiers still in code (Cluckula, Bad Moon Rising, The Gambler, Gobs of Globs, The Hunger, Unstable
      Plorts). Fits Save modifiers, Rush, Hardcore.
    - **Survival:** rain (cosmetic, every 3–12 h, re-enableable; ponds were to refill in rain), crouching
      (0.2–0.3.1: smaller hitbox, slower), Hydro Shower (fully working gadget), Tier 2 utilities by name only
      (Rapid Med Station, Super Hydro Shower, Elite Taming Bell).
    - **Slimes / food (Ecology):** Meteor Slime (magnetism code left), Sluggo (fungi), Grave (rotten food, bones),
      Puddle Gordo (id only), Pure Saber (model works, never spawns; SR2 puts it in Powderfall Bluffs), Mellow
      Tarr face, cube model (Viktor's cube slimes).
    - **Lore ties:** Pure Saber ↔ "recreate the saber" + the theme-park billionaire; cube model ↔ Viktor;
      Anti-Grav Zone (Lab prototype, code left) ↔ Viktor's science.
    - **Cosmetic / 7Zee:** unused chroma (Ruby copy + Amethyst at rank 9999, Onyx), the fashion pod Top slot,
      corral wallpapers, the Party Fashion Pod item, an asteroid prop.
    - **QoL / exploration:** Slime Filter (vac everything but slimes, works), Tier 4 Treasure Cracker (no pods need
      it).
  - **Pattern:** everyone came to the Range **to leave something behind** (a father, a company, work, a life on
    Earth). Suggestion: make it a lore pillar, Beatrix included.
- **Sandbox research** (2026-11-25, game code read by reflection: calls / constants only, so the tables below
  are a careful reading, to confirm in game):
  - **Story = Casey's letters + the ending.** `ProgressDirector.InitDelayedProgressTrackers` sets up timed
    trackers; each needs the previous letter read + some progress + a delay, then sends the next mail:

    | Mail | Needs | Delay |
    |---|---|---|
    | casey_1 | game start | 3 h |
    | casey_2 | casey_1 read | 48 h |
    | casey_3 / 4 / 5 | previous read + 1 / 2 / 3 slime doors | 24 h each |
    | casey_6 | casey_5 read + the plort door | 24 h |
    | casey_7 / 8 | previous read + 4 / 5 slime doors | 24 h each |
    | casey_9 | casey_8 read + Glass Desert unlocked | 24 h |
    | casey_10 | casey_9 read + 5 slime doors | 24 h |
    | casey_11 (final) | casey_10 read + `HOBSON_END` (the end of Hobson's trail) | 6 h |
    | hobson_1 | casey_11 read + `HOBSON_END` | 10 min |

  - Reading any Casey letter (`MailUI.Select`) → wistful ranch music. Reading **casey_11** → `QueueCredits`;
    the credits play the next time you leave the ranch house (`RanchHouseUI.Close` → `NoteReturnedToRanch`).
  - The **Spare Key** upgrade is locked until casey_11 is read (+3 h).
  - Vanilla's own `GameModeSettings.suppressStory` skips the Casey trackers but also **hides journal holograms**
    (`JournalEntry.Start`) and, with `assumeExperiencedUser`, can turn **all mail** off (`AllowMail`). Which
    vanilla modes set it is unknown (data asset; check at runtime).
  - **Not story** (Sandbox keeps them): zone unlocks (slime / plort doors), Ogden / Mochi / Viktor mission invites
    (progress), 7Zee partner mail (156 h, `PARTNER_UNLOCK_TIME`), secret styles mail, the extra Lab / Docks unlock
    (120 h after both), and **upgrade time locks**: each tier unlocks a set time after buying the one before
    (Health / Energy / Ammo 2 → +48 h, 3 → +72 h; Run efficiency 48 h; Pulse 72 h; Jetpack efficiency 120 h after
    Jetpack; Treasure Cracker 5 h, then +1 h per tier after its condition).
  - **Decided: option 2 (targeted), not vanilla's `suppressStory`** (Mistress: that trigger also disables the
    vaults, which Sandbox keeps). Once at load, Sandbox:
    - removes the **Casey trackers** (no letters, no wistful music, no credits),
    - removes **Hobson's letter and his journal entries** (the hologram journal spots are hidden; they don't
      count toward zone progress or the Pedia journal list),
    - makes the **Spare Key available from the start**.
    Other mail, vaults and everything in "Not story" stay.
  - **Vault unlock in Sandbox:** reading a journal grants progress (`JournalEntry.Activate` →
    `ProgressDirector.SetProgress(ensureProgress)`), and vaults open on progress (`AccessDoor.progress`,
    `ActivateOnProgressRange`). With the journals hidden, Sandbox grants that progress itself once **all** are
    true: **5 slime doors opened**, **the plort door opened**, **the Glass Desert teleporter activated**. All
    vaults open at once, with **no hint or notification** (players notice the change).
    Listens to `ProgressDirector.onProgressChanged` (public event; checked once at load too), nothing per frame.
    To read at runtime: which progress each journal grants, and which progress the Glass Desert teleporter sets
    (`TeleportSource.setProgressTypesOnActivate`).
- **Names:** fields for the character's **first and last name**, and the **partner's name** in Story. They
  change in-game text (names substituted into the game's text).
  - **Casey's field isn't "partner" (Mistress, 2026-11-30):** the game never states a relationship (that's
    head canon), so the label is neutral: **"Emergency contact"** (Mistress, 2026-11-30; replaces "Back on
    Earth"), default **Casey**. The person on Earth who writes to you. Now a **dropdown of befriended NPCs**
    (2026-12-01; "Layout" → Boarding); first and last name belong to the **Career profile**.
- **Language:** the mod is **English only**; other people make translation add-ons (through our translation
  feature).

## Mini-map
_Theorising, Mistress, 2026-11-26. Answers the open point in `docs/plan.md` → "Slimepedia as an overlay + own
Map" (orientation, zoom, size)._
- A view of the **Pedia HUD** (locked to the Map with Alt + right-click; Alt + drag moves it; show / hide).
- **North is always up**; the player's arrow turns.
- **Shape:** the Pedia's own **rectangle tablet look**.
- **Zoom:** **Alt + scroll**.
- **Size:** its **own slider** (separate from the HUD scale).
- **Markers:** all of them, following the **Map filters**. Each filter can be set to **both / only mini-map /
  only map**.
- Not for now: zone name, edge north marker, tracked icons pinned to the edge.
- Maybe: use the ranch area images (Ranch station Overview) on the ranch for more detail.
- Performance: per frame while shown, only the player arrow and the map scroll (rect writes, no allocations).

## Ranch station Overview
_Theorising, Mistress, 2026-11-25._
- The Overview tab has **sub-tabs**: **Ranch** (overall totals) and **one per expansion area**, each showing a
  **map of that area with a symbol at each plot** (what's there).
- Map image options (open): (1) a top-down camera snapshot drawn once and cached, ground / buildings only, device
  colour filter (common Unity mini-map technique; one render, re-render on change); (2) a height scan painted into
  our own stylised image (~65k ground checks once); (3) plot shapes only on a plain background. Suggested: (1).
  Caveat: (1) and (2) need the area loaded when drawn. SR1 likely unloads far ranch areas (unconfirmed), so
  draw each area's map **while the player is there** (e.g. on entering it, or when a plot changes there) and
  cache the image (per save); until then the sub-tab shows plot symbols only.
- **Plot symbols** are a **marker layer** (like the Map); hovering shows what's inside (slime kind, crop).
- **Locked expansions:** their sub-tab shows **greyed with a lock**.
- **Main ranch** gets its own sub-tab besides the overall one: Ranch (overall), Main ranch, then each expansion.
