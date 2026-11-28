# Slimecow — Design (theorising)

Theorising sessions write here; `docs/plan.md` holds the architecture and older notes (with pointers to this
file). Moved out of the plan on 2026-11-25 so two sessions don't write to the same file.

## Theorising status (start here)
_Last updated: 2026-11-27. Theorising sessions read this instead of `STATUS.md` (which is for building) and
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

**Open (pick up here):**
1. New Game: the console / flight-plan layout (ideas only), the special loading screen, the Save Manager's
   device look.
2. Translation feature (English only; add-ons translate): its own design.
3. Mini-map: ranch area images on the ranch (maybe).
4. Map: which new icons and their art (Mistress decides).
5. Action slots: when they slide out (comes from another mod).
6. Upgrades: the purchase menu facelift (not theorised yet).
7. Runtime checks when built: Sandbox journal progress values, the Glass Desert teleporter's progress, whether
   SR1 unloads far ranch areas, which vanilla modes set `suppressStory`, vanilla profit total.
8. Lore: Mistress brings wiki pages; decide what Slime Rancher is lore-wise (plort buyers, companies).

**Focus (Mistress, 2026-11-27): Story mode first.** Refine Story based on Slime Rancher's own vision: you play
Beatrix, it's her journey. **Not more story**, but polish what exists and make **progression more interesting**.
Survival (richer interactions with the world) and Hardcore are gameplay, so they fit Story too. Other game modes
(Sandbox, Rush, Tarrmageddon, Crash Landing) come after Story is properly fleshed out.

**Next session starts here:** lore (open item 8) with the wiki pages Mistress brings, then Story progression:
where vanilla progression feels flat, whether "more interesting" means pacing, goals or rewards, and which moments
feel most "Slime Rancher". Module ideas from 2026-11-27 (World scale, World generation): `docs/modules.md`.

## Core v1 scope
Scope set by Mistress, 2026-11-25. Comes **after the Core restructure** (`STATUS.md` → "start here"). Designs in the sections named (all in this file unless noted):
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
- **Hardcore:** Hardcore Adventure + Hardcore Rush (`docs/plan.md` → "Game modes").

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
- **Start button:** playful text, e.g. **"Start career"** or **"To the Far, Far Range!"**.
- **No launch animation**; instead maybe a **special loading screen** for starting a new game.
- **Load Game** stays the **Save Manager** (saves are saves, no themed name; "Career" keeps its plan meaning:
  the profile-wide side). Only the **menu style** is themed: more of a **device look**, possibly in the ship's
  colours.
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
  - **Game mode idea: Tarrmageddon** (Mistress, 2026-11-27; Tarr + Armageddon). Feels like a game mode, not a
    difficulty. Ideas (Mistress likes all three, to combine): **Tarr spreads** over time and the range slowly
    corrupts while you hold the ranch; **waves**, Tarr outbreaks every few days that grow each time; **last ranch
    standing**, reach a goal before the Tarr takes everything. Details later.
  - **Sandbox** turns off **Casey's mail** and the **story ending**; the story triggers get a deeper look when
    built, to see what else to alter or skip so it feels polished.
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
