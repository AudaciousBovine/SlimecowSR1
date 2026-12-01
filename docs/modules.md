# Slimecow — Modules (theorising)

Module design from theorising sessions. Split out of `docs/design.md` (Core) on 2026-11-26 so each module's
features live in one place. The detailed 2026-11-21 notes still sit in `docs/plan.md` (sections named below) and
move here once that file is free to edit.

## Status (start here)
_Last updated: 2026-11-27. Theorising sessions on modules start here (`docs/design.md` is Core)._

- Overview confirmed by Mistress (2026-11-26): the module list and features below still match.
- Modules were removed from the build on 2026-11-24 to finish Core first ("modules need a different setup"; that
  setup is not theorised yet).

**Open:** the module setup (how a module plugs into Core).

**Survival (2026-11-26/27):** categories (Needs, Exposure, Coatings, Status effects), temperature model + states,
coatings (interactions, states, effects), needs in hours + states + drain modifiers + body-module display,
radiation in seconds, health regen by difficulty, the overflow rule, injuries (list, prevention by coatings,
stacks, healing), thirst (drinking, water types, Queasy, Tarr damage). Open: buffs; numbers to tune (regen, injury
chances, stack strength); **re-map the "Survival difficulty" rules** (high Tarr damage, needs-based regen) onto
the new difficulty tiers, since Survival is now **gameplay**, not a difficulty (`docs/design.md` → "New Game and
Load Game"; Casual has no Tarr; Mistress tunes the per-tier values on paper); the
zone temperature scale (Mistress writes it), whether the Weather module is renamed Weather and Seasons, the
Ecology / Slimeology name.

**Runtime checks when built:** whether Slime Sea water can be vacced; `secsPerGameDay` (real seconds per game day); Tarr hit counter = HP (water hits by day / night, for Ancient Water's fixed hit); vanilla `FleeThreats` (slimes fearing a
tarred player); vanilla health regen ticks.

## Overview
Rule for every module: never slow the player down or make them wait; use cooldowns or "pass the day" (sleep).

| Module | Features | Depth (where) |
|---|---|---|
| **Survival** (the body) | Stamina, health; hunger, fatigue (0–200%); heat, cold, wetness, radiation; eating at home (pantry, Cook, Takeout); home upgrades (kitchen, bed, Ancient Water bath) | Detailed (`plan.md` → "Player stats: body vs suit"). Crouch moved to Core (see "Survival") |
| **Vacpack** (the suit) | Energy, shield; gear system (vac gun, core, pack, boots, jetpack, body, clothing, Slimepedia pieces with module slots); processing / energy budget, emergency power; swapping at stations; equipment screen (B); hotbars; jetpack launch | Detailed (`plan.md` → "Gear: equipment and modules"; Core's part in `design.md` → "Upgrades"). Open: body vs clothing, shield |
| **Ecology** (the wild) | Zone populations + persistence, daily emergence limit; species behaviour (herding, territorial, thieves); slime sleep; stealth detection; wild Gordos; Tarr (plort scarcity, mitosis, dormant by day, night strength); Slime Scaling | Detailed (`plan.md` → "Ecology: populations and lifecycle", "Reproduction", "Night Tarr", "Slime Scaling notes"; scaling built 2026-11-20, `status/Ecology.md`) |
| **Weather** (and Seasons) | Per-zone weather (vanilla rain / storms back on), fog, moon phases, night darkness, **seasons** (2026-11-26) | Table row only |
| **Ranching** | All taming; corral Gordo breeding (10+ merge); Gordo Snare tiers; new slime emotions | Partly (Gordo notes under Ecology) |
| **Construction** | Grid building zones, buildings on plots, merging, expansions unlocking zones (new games only) | Table row only |
| **Facilities** | Plot upgrade tiers + branches, late-game resources, swapping receptacle sides | Table row only |
| **Maintenance** | Upkeep and running costs | Table row only |
| **Automation** | Plot linking, automation ("the way out of chores") | Table row only |
| **Production** | Quality tiers for crops and chickens, feed processor, coops eat feed | Table row only |
| **Economy** | What can be sold, market fluctuation / saturation, price locks, contracts, licences | Table row only |
| **Leveling** | Skills (Ranching, Cultivation, Exploration, Mercantile), XP, perks, prestige, level gates | Table row only |
| **Ambience** | Particles, glow, time-of-day lighting, cloud shadows, ambient sound; later a custom post stack | Table row only (name TBD) |

## Survival
_Theorising, Mistress, 2026-11-26._
- **Crouch is part of Core now**, no longer Survival (the old crouch code and notes: `status/Survival.md`).
- **Crouch-jump and jetpack launch** belong to the equipment rework (Vacpack's gear), not Survival.
- **Survival is about stats and needs** (for now). No part in stealth: that's Core's crouch + Ecology.
- **Philosophy (Mistress, 2026-11-27): only hazards can knock you out; neglect can't.** Effects you can't avoid
  (needs: starving, dehydrated, exhausted; the general climate) never kill you, they only weaken you. Hazards can:
  radiation, Tarr / Rancher Tarr, Fire slimes, explosions.

- **Categories (Mistress, 2026-11-26):**
  - **Needs:** hunger, thirst, sleep (was "fatigue").
  - **Exposure:** **temperature** (heat / cold) and **radiation**: what your surroundings build up in you.
  - **Coatings:** what's on you: **wet**, **tar**, **slime**, **honey**, **Ancient Water wet** (its own coating,
    apart from plain wet).
  - **Status effects:** **injuries** and **buffs** (buff sources / duration / stacking not decided).
- **Coatings split out (Mistress, 2026-11-28):** coatings become **their own New Game "Gameplay" option**, next to
  Hardcore and Survival. Working name **Messy** (things cling to you; Mistress: "may be good"); her mock-up's
  "Exposure" label + water-splash icon is this option. Exposure (temperature, radiation) stays in Survival.
  **Each works alone** (decided): Messy on its own keeps the slime-facing effects (fear, attraction, calming,
  Rancher Slime, Rancher Tarr pulling slimes in) and the **Ancient Water regen boost** (on any regen rule).
  **Survival links** apply only when both are on: tolerance shifts,
  injury prevention, and **Rancher Tarr's damage tick**.
- **Coatings replace each other:** a new coating clears an existing one at a **ratio** (a multiplier); mostly 1:1
  (40 units of wet clear 40 units of tar), with differences per pair. Known pairs (new → existing):

  | New ↓ / existing → | Wet | Tar | Slime | Honey | Ancient Water |
  |---|---|---|---|---|---|
  | **Wet** | – | ×2 | ×0.5 | ×1 | add + swap |
  | **Tar** | blocked (bites cost 25 wet) | – | consumes | consumes | blocked |
  | **Slime** | replaces (own amount) | blocked | – | blocked | blocked |
  | **Honey** | replaces (own amount) | blocked | blocked | – | blocked |
  | **Ancient Water** | add + swap | ×10 | ×2 | ×2 | – |

  - **Wet ↔ Ancient Water wet:** the amounts **add up** and the type **swaps** to whichever you last got.
  - **Slime / honey replace wet** outright: the wet is gone and you carry the slime / honey amount that hit you
    (unlike tar, which keeps the old amount).
  - **Tar consumes slime and honey:** it replaces them and **keeps their amount** (slime or honey on you turns into
    tar). It **only converts**: 30 slime + a hit of 10 tar = 30 tar. The next tar hit adds on as normal.
- **Coating states** (0 = **Dry**; overflow past 100 hidden):

  | Amount | Wet | Ancient Water | Tar | Slime | Honey |
  |---|---|---|---|---|---|
  | **1 – 25** | Drizzled | Ancient Drizzled | Tarred | Slimy | Sticky |
  | **25 – 50** | Wet: tar protection | Ancient Wet: small health / stamina regen | Corrupted (25 – 99): slime fear | Slimed: all slime effects start | Honeyed: attraction, feral calming |
  | **50 – 100** | Soaked: + tolerance shift | Ancient Soaked: bigger health / stamina regen (×4 / ×2) | ↑ | **Rancher Slime**: slime-sound footsteps, higher jump, bounce on landing | **Delicious**: attraction turns bad: slimes that can bite can't help taking a bite now and then (they aren't feral) |
  | **100 +** | (overflow) | (overflow) | **Rancher Tarr**: damage tick; slimes nearby get **pulled in and consumed**, restoring your health | (overflow) | (overflow) |

  Effects start at the tier named and carry on above it.

- **Coating effects:**
  - **Tar:** a **dark vignette**, possibly a tar-themed overlay, **growing with the amount**; **slowly builds up on
    its own** (the corruption spreading on you) and **never stops until washed off** (into the overflow too);
    from **Corrupted (25)**: **slimes fear you** (they take you for Tarr); at **100** you become **Rancher Tarr**:
    a **damage tick**, and nearby slimes are pulled in and consumed, restoring your health.
  - **Wet:** from **25**: **light protection from tar**: **Tarr bites do half damage** and each bite costs about
    **25 wetness**; **no tar builds up while wet** (the wetness is the only cost). From **50**: the **tolerance
    shift**: **lowers cold tolerance**, **raises heat tolerance** by **a quarter of its value** (e.g. 60 wet: ±15).
  - **Slime** (all from **25**): **raises cold tolerance, lowers heat tolerance** by a quarter of its value (the
    opposite of wet; working value); **halves damage from slime hazards** (e.g. Boom explosions, crystal spikes);
    **halves radiation gain**. Interactions as in the table: water washes it off at ×0.5, Ancient Water at ×2, it
    blocks honey, tar consumes it.
  - **Honey** (from **25**): **lowers both cold and heat tolerance** by a quarter of its value (narrows the
    comfortable range); **slimes are attracted to you**, from further away the more honey you have; **every feral
    bite calms that feral** and costs **10 honey**; calmed ferals **stay calm as long as they're loaded**.
    Interactions as in the table: water washes it off at ×1, Ancient Water at ×2, it blocks slime, tar consumes it.
  - **Ancient Water:** **tolerance and heat interactions like wet**; **blocks slime, honey and tar build-up**;
    **Tarr bites do 50% damage**, cost **10 Ancient Water** and **injure the Tarr**; **radiation decays ×4**;
    **health / stamina regen** tiered (Ancient Wet small, Ancient Soaked **×4 / ×2**; each health regen tick costs
    1 Ancient Water). **Health regen itself will be reworked** (Mistress).
    - The **50% radiation cure** is a **home bath** with Ancient Water (see "Exposure display and radiation"),
      separate from the coating.
    - Injuring the Tarr: a **fixed hit**. Tarr take a few water hits to kill (more at night than by day, per
      Mistress), so the game tracks hits: that counter is their HP. The amount waits for the real values (runtime
      check).
    - Calmed ferals reset when their zone unloads (fine, no saving).
  - **Ancient Water cleans** tar at ×10 (slime and honey at ×2): usually enough to clear it, but never instant
    with a lot of build-up.
  - **Blocked** = can't build up while the existing coating is on you: slime and honey block each other; tar blocks
    both.
- **Overflow rule (all values):** every value can go to **double its maximum** as an overflow that is **not
  displayed** (temperature: max at 2× tolerance, overflow to 4×; tar: max 100, overflow to 200). **Needs too**
  (in hours; how much is displayed depends on body modules, see "Needs").
- **Needs are measured in hours** you can last under normal conditions (same pattern as temperature tolerance).
  Example hunger 32/32: you last **32 hours** before becoming hungry; severity ramps up until **2× (64 h)**;
  hidden overflow up to **4× (128 h)**. **Sleep and thirst work the same way.** Replaces the old % wording in
  `plan.md` ("Player stats").
- **Thirst** joins the needs.

### Needs (2026-11-26)
Each need counts down in hours from its base (32 in the examples) through 0 into negative states. Some can go
**above** the base (up to 2×) as a bonus.

| Range (base 32) | Hunger | Thirst | Sleep |
|---|---|---|---|
| **33 – 64** | **Stuffed** (certain foods let you overeat) | – | **Well Rested** |
| **0 – 32** | **Satiated** | **Hydrated** | **Rested** |
| **−1 – −32** | **Hungry**: no effects, a cue to eat | **Parched**: no effects | **Tired**: no effects |
| **−33 – −64** | **Ravenous**: scaling max health cut, reduced health regen | **Thirsty**: scaling max stamina cut | **Sleepy**: lower cold tolerance, scaling stamina regen cut |
| **−65 – −128** | **Starving**: lower cold tolerance, health regen stops, **dizzy spells** (camera effect) | **Dehydrated**: lower heat tolerance, periodic **screen blur** | **Exhausted**: **hallucinations** (sounds and sights that aren't there: a Tarr, slime noises, a Gold slime in the distance) |

- **Thirst is deliberately milder** than the other needs, so it never gets tedious.
- **Thirst and Tarr:** Tarr damage × **½ Hydrated**, **×1 Parched**, **×2 Thirsty**, **×2 Dehydrated**.
  - **Tarr damage is tuned really high** (Mistress): Tarr kill slimes in one bite, so they're a **danger, not a
    nuisance**. Facing Tarr, you want to be **hydrated and ideally wet**. **Only on the Survival difficulty**
    (Casual / Adventure keep vanilla Tarr damage).
  - **Multipliers stack** (multiply): Hydrated ½ × Wet ½ = **¼ damage**; the same with Ancient Water.
- **Drinking** (2026-11-27):
  - **Geysers:** standing in one replenishes thirst; maybe an **interaction (E) to drink** from it without getting
    wet.
  - **Vac water:** you'd have to **splash yourself**, unless you have a **hydration module** (gear) that hydrates
    you from the tank automatically.
  - **At home:** you **drink automatically when you eat**, plus a dedicated **Drink** button / icon. With the upkeep
    module installed, it needs **stored water**.
  - **Ancient Water:** drinking it also **heals**, speeds **radiation decay**, and maybe a **chance to heal an
    injury**.
  - **Splashing yourself** makes you wet **and quenches thirst**.
  - **Ancient Water** is drunk the same ways as water: an E interaction or splashing yourself.
  - **Water types:** **geyser water** (fresh spring water, safe), **standing water** (unsafe: Queasy chance),
    **Slime Sea water** (not drinkable), **Ancient Water**. The **vac tank keeps the type** it was filled with, so
    splashing yourself / the hydration module follow the same rules.
  - **Only geysers (and home water) are safe.** Any other water in the world can be drunk but has a **chance to
    make you Queasy** (an injury, see "Injuries"). **The Slime Sea isn't drinkable.**
  - **One splash or drink ≈ 10** thirst (placeholder).
  - **Fruits** replenish thirst as well as hunger.
  - **Rain** doesn't count (too small an amount).
- **Time scale:** about one real minute per in-game hour is fine (Mistress). (Clock units and `START_HOUR = 9`
  read from `TimeDirector`; the real seconds per game day is a scene value, commonly 24 min: check in game.)
- **Gradual ticks** (2026-11-27): Survival values **tick about every 5 real seconds** (≈ 5 game minutes) instead
  of once per game hour, and **all Survival values are floats**, so needs drain in small steps rather than
  noticeable chunks. Rates stay "per hour"; each tick applies its share.
- **Clocks: unavoidable = game time, avoidable = real time** (Mistress, 2026-11-27). Unavoidable values tick
  regardless of anything and set **how long you can stay away from the ranch without preparing**.
  - **Game time:** **needs**; **temperature from the environment** (zone, time of day, weather).
  - **Real time:** **coatings**, **radiation**, **temperature from hazards** (e.g. a Fire slime's aura).
  - "Real time" = play time (stops when paused). Matches the "only hazards knock you out" rule: the same line
    between unavoidable and avoidable.
- **Drain modifiers** ("normal conditions" = none of these):
  - **Heat drains thirst** faster, the further from comfortable (0).
  - **Cold drains hunger** faster, the further from comfortable.
  - **Healing drains hunger:** while not at full health, each regen tick adds extra hunger drain.
  - **Stamina hitting 0 winds you** and costs **1 hour of sleep** (default).
- **Display through body modules** (gear, Vacpack / equipment module). Without any module you only see your
  **state name** (Starving, Tired, Hydrated). Needs modules unlock the bar, each Mk showing more of the range, with a
  different UI look per Mk:

  | Module | Bar shows |
  |---|---|
  | Mk1 | 0 – 32 |
  | Mk2 | −32 – 32 |
  | Mk3 | −64 – 64 |
  | Mk4 | −128 – 64 (reveals the overflow) |

  **Without the equipment module installed**, the display defaults to Mk1.
  - **Why (Mistress):** the equipment module is both a feature and a **difficulty** mod: start with absolutely
    nothing (her own taste, which her modules reflect). **Core and Survival must work with vanilla**, which doesn't
    share that philosophy, so they fall back to a readable default.
- **The base (32) is only an example.** Perks, buffs, gear and so on can change each need's cap.
- **Winded** (stamina hits 0): regen **pauses for a brief delay**; maybe breathing sounds.

### Health regen rework (2026-11-27, in progress)
**Vanilla** (read from `PlayerModel` IL, 2026-11-27): health comes back in **bursts of 10 HP** (applied at 50 HP/s,
so ~0.2 s), **one burst every 300 game seconds** (≈ 5 real seconds, at 1 game hour ≈ 1 real minute), starting
300 game seconds after the **last damage** (`LoseHealth` resets the timer). Net ≈ 2 HP per real second: empty to
full (100) in about 50 s. `HEALTH_RECOVERED_PER_SECOND = 2` matches that average. **Tested in game by Mistress
(2026-11-28): 10 HP every 5 real seconds**, confirmed.
- **Update (Mistress, 2026-11-28; replaces the per-difficulty lines below):** each difficulty sets a base rate
  (**Casual and Adventure: vanilla, +10 / 5 s** (Mistress, 2026-11-30: both stay exactly vanilla; was Adventure
  +1 / 5 s), Expedition +0.2 / 5 s, Nightmare none; `design.md` → the mock-up); with
  Survival on, the **hunger state scales it**. **Tick (Mistress):** without Survival it ticks **every 5 real
  seconds**; with Survival it ticks **every in-game hour** at the **same rates** (replaces the 1 HP hunger-tick
  regen; sleep healing unchanged). **Hunger multipliers:** Stuffed ×2, Ravenous ×0.5, Starving ×0 (normal ×1).
  **Intent (Mistress):** Casual and Adventure **have passive regen** (vanilla's); **Expedition and
  Nightmare limit you to active healing** (Ancient Water, sleep). The numbers in the mock-up are placeholders.
  Hardcore's part is open. The "only hazards knock you out" rule now
  holds on Casual and Adventure only.
- **By difficulty** (Mistress; difficulty split: `design.md` → "New Game and Load Game"):
  - **Casual and Adventure:** vanilla regen.
  - **Survival:** regen **depends on your needs and Ancient Water**.
  - **Hardcore** (checkbox): **no passive regen**; **Ancient Water** and **sleeping** still heal.
- **Survival's modifiers** (apply to **passive regen and sleep healing**): **Stuffed increases**; **Ravenous
  reduces**, **Starving disables**; **Radiated reduces**, **Nuclear disables**.
- **Rhythm:** vanilla's "delay after damage, then 10 HP bursts" stays **only on Casual and Adventure**.
- **Survival's passive regen rides on hunger:** every in-game hour hunger ticks; **while injured it ticks 2**
  instead of 1, and you **heal by your regen rate** on that tick (placeholder **1 HP per hour**). **Disabled on
  Hardcore.**
- **Sleep healing** (placeholder numbers): **4 HP per hour slept**, costing **1 extra hunger per hour** while you
  still need healing. **Stuffed: 8 HP per hour**, costing **2 hunger**. **Ravenous: 2 HP per hour.** **Starving:
  none.** Thirst and sleep needs don't affect regen.
  - **Hunger only drains during sleep while healing** (the 1 or 2 per hour above); otherwise sleep costs no hunger.
  - Radiated cuts sleep healing (amount to set); Nuclear stops it. **When several cuts apply, the worst one wins**
    (no stacking).
- **Ancient Water:** being **coated** gives the tiered regen boost (×4 at Soaked), **multiplying whichever regen
  rule is active** (vanilla or Survival's), so it **works with Messy alone** (Mistress, 2026-11-28); **standing in Ancient Water**
  heals **1 HP per second** (a real healing spring), **free** (no hunger cost), **on Hardcore too**.
- **Ownership:** **Core** owns one **health regen rule with a hook**: vanilla by default, Hardcore turns passive
  regen off. **Survival** plugs in its own rule on the Survival difficulty. Without Survival, Core's rule stays.
  (Same socket pattern as the upgrade stations.)

### Exposure display and radiation (2026-11-26)
- **Every Survival value gets body modules** (exposure and coatings too, even radiation). With the equipment module
  installed, a value is **hidden** until you have its module.
- **Radiation** is exposure **counted in seconds** (example numbers; real ones chosen when balancing). Replaces the
  0–200% design in `plan.md`:

  | Seconds | State |
  |---|---|
  | 0 – 20 | **Stable** |
  | 20 – 60 | **Sick** |
  | 60 – 120 | **Radiated**: scaling max health cut |
  | 120 – 240 | **Nuclear**: **screen static**, the max health cut continues |
  | 240 | **Knocked out** |

  - **Sick** has no effects: a warning, like Hungry / Parched.
  - **Knocked out** = vanilla's "death" (wake at the ranch, lose the pack's contents). Named so because real
    **death belongs to Hardcore**.
  - **Vanilla's radiation bar is hidden** too when the equipment module is installed and you have no radiation module.
  - **Decay:** about **1 point per minute** (to tune); **sleep** reduces it; **Ancient Water wet ×4** decay; a
    **bath** at home removes **10%**, an **Ancient Water bath 50%**, limited only by **water stored at the ranch**
    (integration with the upkeep module: Maintenance / Upkeep, name not official); **sleep** removes about **6 per hour slept** (to tune).
- **Status effects matter:** Mistress finds them fun; they make the world feel interactive.
- **Icons:** wet and thirsty must not look alike. Ideas: wet = falling / dripping drops (water *on* you, blue);
  thirsty = empty or cracked drop, or a cup / canteen (water *missing*, warm colours). Suggested: one **frame shape
  per family** (needs, statuses, injuries) so even similar symbols can't be confused (not decided).

### Temperature and wetness (2026-11-26)
Effects: heat / cold slow stamina regeneration; at the maximum, regeneration **stops**. **No health damage from
temperature** (2026-11-27, the "only hazards knock you out" rule; replaces "takes damage" in `plan.md`).
- **One temperature scale**, cold ↔ hot (not two bars). **Arbitrary numbers, not real ones** (Mistress: real
  numbers invite accuracy criticism and ask too much). **0 = comfortable**, the base.
- **Heat tolerance / cold tolerance:** how far temperature can go before negative effects start. Heat tolerance 40
  = no effects up to +40; cold tolerance −40 = none down to −40. Together they're the **comfortable range** (here
  80 points); raising a tolerance widens it.
- **Ramp:** past the tolerance, negative effects **ramp up gradually until double the tolerance**, where they max
  out. So a wider tolerance also moves the maximum outward.
- **Overflow:** past double, temperature keeps **stacking up to four times the tolerance**. The overflow is
  **hidden**; it makes long exposure especially hard to recover from (all of it has to come off first).
- **States** (Mistress, 2026-11-26; at tolerance 50, the bands scale with tolerance):

  | Range | Cold side | Heat side | Effects |
  |---|---|---|---|
  | 0 – 25 | **Comfortable** | **Comfortable** | none |
  | 25 – 50 | **Cool** | **Warm** | none, a cue |
  | 50 – 75 | **Chilly** | **Toasty** | stamina regen slows (ramp starts) |
  | 75 – 100 | **Shivering** | **Sweltering** | ramp continues to full |
  | 100 + (hidden) | **Freezing** | **Scorching** | regen stopped, injury (frostbite / burn); no damage |
- **Overflow drains normally** (the standard gap behaviour, no special rate).
- **Reaching overflow gives an injury** (see "Injuries"): it sits alongside the overflow and stays after cooling
  down.
- **Example** (Mistress's working number, tolerance 50): fine up to 50; ill effects ramp 50 → 100 (max at 100);
  hidden overflow 100 → 200. Cold mirrors it (−50 / −100 / −200).
- **Heat sources:** the **Glass Desert by day** (and **cold at night**, like a real desert); the **Indigo Quarry
  volcano** only; standing near **fire flowers**; being near **Fire slimes** and **active Boom slimes**.
- **Cold sources:** the Glass Desert at night; **being wet at night in the Wilds**. Generally **colder at night**
  everywhere. Mistress writes a temperature scale with values per zone (day / night) later.
- **Comfortable zones** (ranch, Dry Reef, Moss Blanket, Ancient Ruins, the rest of Indigo Quarry): neutral for now,
  so temperature drifts back to normal there.
- **Zone temperature:** each zone has a temperature value, changed by **time of day** and **weather** (Weather
  module), later by **season**.
- **Wetness works through tolerances** (see "Coating effects" → Wet); this replaces the earlier idea that wetness
  lowers the environment's temperature.
- **Wetness sources:** Puddle slimes, standing in a **geyser**, stepping into water, **rain** (Weather module),
  splashing yourself with water.
- **Change rate:** the player's temperature moves toward the environment's; the **bigger the gap, the faster** it
  changes, the smaller, the slower.
- **Cooling down:** getting wet while hot **halves the wetness gained**; the other half evaporates and **removes
  that much heat**. Works at **any** heat above 0, never pushing past 0. Formula (confirmed): at most **half the
  splash** evaporates, and the amount is **half the heat**: evaporated = min(splash ÷ 2, heat ÷ 2); wet gained =
  splash − evaporated; heat lost = evaporated.
  Examples: 50 heat + 50 splash → +25 wet, −25 heat; 10 heat + 50 splash → +45 wet, −5 heat.
- **Warming up:** fire sources: Fire slimes, the **torches already placed around the world** (placeable torches
  undecided). The way to stay warm in the cold: **carry a Fire slime**, let it out to warm up, vac it back when warm.
- **Fire slime:** a **warming aura**. Near one you keep gaining heat with **no cap**: once it has warmed you to the
  maximum, it pushes you into the overflow (Scorching: injury, no damage). There's a **safe distance**;
  **touching** it burns, unless you're **wet**: then it **evaporates the water** instead (a quick way to dry off).
  **Only the contact burn does damage** and can knock you out; the aura can't.
- Open (later): whether fire flowers, active Boom slimes and torches are uncapped like the Fire slime or warm only
  up to a point; how much wetness one touch evaporates.
- **Balance comes from other modules:** Survival builds the logic; e.g. Ecology (maybe named **Slimeology**)
  changes spawns, so Fire slimes can likely be found earlier than the Glass Desert.
- **Drying:** over time, faster in heat and near fire; **the higher the environment's temperature, the faster**.
- **Sleeping at home resets** temperature and wetness.
- **Without the Weather module:** works from zones, sources and time alone (no rain).

### Injuries (2026-11-26, idea taking shape)
- **Tone:** cartoon setbacks with cute icons ("singed", "frosty", "bonked", "sore"), short-lived gameplay effects;
  no blood or grim medical feel. Fits SR1's cozy, low-stakes damage (Mistress: "that's fun").
- **From temperature:** reaching heat overflow → a burn-type injury; cold overflow → a frostbite-type injury.
- **Effects are creative gameplay changes**, not just stat cuts (Mistress). Each injury changes how you play.
- **Injury list** (Mistress, 2026-11-27; replaces the earlier frostbite = weak grip):

  | Injury | Sources | Effects |
  |---|---|---|
  | **Bonked** | any blunt damage, Rock slimes | max stamina cut; staggered movement (a limp) |
  | **Boomed** | a Boom slime exploding on you | max stamina cut; random camera sway; sound muffles now and then |
  | **Poked** | Crystal slimes | max health cut; random short hops while walking / sprinting |
  | **Chomped** | any slime bite | max health cut; periodic aim sway |
  | **Burned** | touching a Fire slime, heat overflow | temperature tolerance cut (both sides); touching water costs stamina; weak vac grip (a held key is randomly let go now and then) |
  | **Frostbitten** | cold overflow | the same as Burned |
  | **Queasy** | drinking unsafe water (anything but geysers / home water; a chance) | periodic **sideways stumble**; food fills **less hunger**; a **chance to reject food** (you spit the Pogofruit back out; it **drops back into the world**) |

  - **Burned and Frostbitten are the same injury, caused oppositely** (Mistress: in real life both leave you
    sensitive to temperature and touch, with a higher risk of infection; infection is a possible later idea).
  - **Coatings prevent injuries:**

    | Coating | From | Prevents |
    |---|---|---|
    | **Honey** | 25+ | **Chomped**, and reduces chomp damage; costs **10 honey** per chomp |
    | **Slime** | 50+ | **Boomed, Poked, Bonked, Chomped** |
    | **Tar** | 50+ | **Poked, Bonked, Chomped** |
    | **Tar** | 100+ | **all injuries** |
    | **Wet** | 25+ | Burned from touching a Fire slime (the water evaporates instead; decided earlier) |
    | **Ancient Water** | any | **Chomped by Tarr** (bites also hurt the Tarr and do less damage); it's for **healing** more than preventing |

  - **Injuries stack**, up to about **10 stacks**; higher stacks raise the effects' **severity and frequency**.
  - **Healing** (before a later module adds specific remedies as consumables). "Once a day" = each method removes
    at most 1 stack per day:

    | Injury | Healing |
    |---|---|
    | **Bonked** | sleep removes 1; a **chance to lose 1 every 6 hours** |
    | **Boomed** | sleep removes 1; a **chance to lose 1 every 6 hours** |
    | **Chomped** | coat in **honey to 100** removes 1; sleep has a **chance** to remove 1 |
    | **Poked** | coat in **honey or slime to 100** removes 1; sleep has a chance to remove 1 |
    | **Burned** | soak in **Ancient Water to 100** removes 1; sleep has a chance to remove 1 |
    | **Frostbitten** | soak in **Ancient Water to 100** removes 1; sleep has a chance to remove 1 |
    | **Queasy** | **Ancient Water** (drinking or coating) cures it; sleep has a chance to remove 1 |

    - **Sleep's chance** is a **home modifier**: better at **max health**, with a **good bed** (home upgrade),
      having **eaten well** and **slept properly**.
  - **Build note:** weak grip briefly cancels a held input (vac / jetpack) on a random timer that only runs while
    the injury is active.
- **Injuries have severities.**
- Tar became a **coating** (see "Coating effects"), not an injury.
- Possible other sources (ideas, not decided): impacts (Boom explosions, Rock spikes, feral largos), Tarr.

## World scale (idea)
_Mistress, 2026-11-27. Home module not decided (own module, or Construction)._
- **Goal: the world feels bigger** and more alien: giant compared with you. Adding land mass needs the world
  building tool; this enlarges the existing world instead.
- **How:** shrink the player and entities to **half size** (Gordos stay huge), which doubles the perceived world.
  (Scaling the world up gives the same ratio but breaks more: area loading bounds, draw distance / fog, every placed
  position.)
- **Wanted side effects** (Mistress): ledges become platforming and give jump / jetpack upgrades more purpose;
  travel takes twice as long, so teleporters matter more; more room, so slimes aren't cramped.
- **Ranch:** plots keep their regular size, placed anywhere by the **grid building** system (Construction).
- To check when built: gravity / jump feel at half size, camera and vac range, slime spawn density over the bigger
  feel (more slimes cost performance), how it combines with Ecology's slime scaling. First step: an Experimental
  test that only scales Beatrix (speed, jump, camera) to feel it.

## World generation from hand-made pieces (idea)
_Mistress, 2026-11-27. Home module not decided._
- New world layouts per save, built from **hand-made pieces**: zones are moved around (e.g. the Indigo Quarry's
  entrance leads to the Moss Blanket instead), **duplicated** (several Moss Blankets), and **flipped / mirrored**.
- Other levels considered: randomising only the contents of the fixed world (slimes, gordos, food, treasure pods;
  easy) and fully generated terrain (too big for SR1, loses the handcrafted look).
- **The world is one big scene** (Mistress, 2026-11-27), so each zone is part of it, not loaded on its own.
- To research before deciding (game data, runtime): whether each zone has its own root object to move; whether zone
  geometry is **static-batched** or has baked lighting / occlusion data (those can't simply move or copy);
  **save ids** of placed objects (gordos, pods) for duplicates; mirrored colliders and signs; zone connections
  (matching entrances, e.g. tunnels as fixed connectors); the in-game map (a fixed picture); story ties to
  specific zones; the cost of extra zones loaded.
- **Teleporters as connectors** (Mistress, 2026-11-27): zones link by teleporter instead of touching. Zones can
  then **stay where they are** in the scene (no moving geometry, so batching / baked data stop mattering for the
  layout); the layout is just which teleporter leads where. New generated zones can sit far away in empty space,
  reached only by teleporter. Mistress to confirm: vanilla already reaches some areas this way (e.g. the Glass
  Desert, the Wilds).
  Mixed is fine: **some zones still connect by walking**, the rest by teleporter.
- Fits non-Story modes (Crash Landing, Career variety) rather than Story.
