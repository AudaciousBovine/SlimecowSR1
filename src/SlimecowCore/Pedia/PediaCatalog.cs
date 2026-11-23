using System;
using System.Collections.Generic;
using UnityEngine;
using Id = PediaDirector.Id;

namespace SlimecowCore.Pedia
{
    // [CHANGED] What the device shows (Mistress's design, status/Slimepedia.md): its categories, each category's filters,
    // and the entries with their filter tags. Read from the game every time the device opens, the way vanilla's
    // PediaUI does: its tab lists (SRML adds modded entries to them), PediaDirector unlocks / icons / hidden entries,
    // the "pedia" text bundle, slime diets (SlimeDefinitions) and item classes (Identifiable).
    // Our own data (no game equivalent) lives in the tables below: danger, special, people, science vs gadgets, which
    // vanilla entries moved category.
    // - Undiscovered (locked) entries only get their group tag (Slimes / Food / Resources / Zones / …) and
    //   Undiscovered: no detail tags, so filters don't spoil what they are.
    // - Other = an entry with none of its category's tags (e.g. a modded entry in a vanilla list).
    // [SOURCE] PediaUI / PediaDirector decompiles (entry lists, Get, HIDDEN_ENTRIES, identMapEntries, "t." keys).
    // [PERFORMANCE] Per category switch: one pass over ~25–60 entries; a few dictionary lookups each.

    /// <summary>
    /// [CHANGED] A filter's state (Mistress): Hidden (right click), Off, Include (middle click), Contains (left click).
    /// Shown = (no Include set, or any Include tag) AND every Contains tag AND no Hidden tag.
    /// </summary>
    internal enum FilterMode { Exclude, Off, Include, Contains }

    /// <summary>
    /// One filter: a tag, its label (tooltip), its icon (bundled art, else a game icon) and, for a subfilter, its main
    /// filter's tag (subfilters only show while their main filter is selected).
    /// </summary>
    internal sealed class PediaFilter
    {
        public readonly string Tag;
        public readonly string Label;
        public readonly string Icon;        // [CHANGED] art name: Icon_Pedia_Filter_<Icon> (Mistress's file names)
        public readonly Id PlaceholderIcon; // the game icon shown until that art is bundled
        public readonly string Parent;      // [CHANGED] main filter's tag for a subfilter; null for a main filter

        public PediaFilter(string tag, string label, Id placeholder, string icon = null, string parent = null)
        {
            Tag = tag;
            Label = label;
            PlaceholderIcon = placeholder;
            Icon = icon ?? tag;
            Parent = parent;
        }

        public bool IsSub => Parent != null;
        public bool IsAlways => Parent == PediaCatalog.Always; // shown in the subfilter row at all times
    }

    /// <summary>One entry as the device shows it.</summary>
    internal sealed class PediaEntry
    {
        public Id Id;
        public bool Unlocked;
        public string TextKey; // the "pedia" text key part: the shown entry's id in lower case ("locked" when locked)
        public string Name;
        public Sprite Icon;
        public readonly HashSet<string> Tags = new HashSet<string>();
    }

    /// <summary>Categories, filters and entries of the device.</summary>
    internal static class PediaCatalog
    {
        // ---- Tags (filter keys; icon art: Icon_Pedia_Filter_<Icon>, see PediaFilter) ---------------------------------------
        internal const string Slimes = "Slimes", Dangerous = "Dangerous", Caution = "Caution", Harmless = "Harmless",
            VeggieEater = "VeggieEater", MeatEater = "MeatEater", FruitEater = "FruitEater", Special = "Special",
            Food = "Food", Meat = "Meat", Fruit = "Fruit", Veggie = "Veggie", Resources = "Resources",
            Zones = "Zones", Wild = "Wild", Ranch = "Ranch",
            People = "People", Tutorials = "Tutorials",
            Science = "Science", Gadgets = "Gadgets", RanchBuildings = "RanchBuildings",
            Undiscovered = "Undiscovered", Other = "Other";

        /// <summary>[CHANGED] Parent of a subfilter shown whatever is selected (Undiscovered, Mistress).</summary>
        internal const string Always = "*";

        // ---- Filters per category (Mistress's order; main filters first, then each one's subfilters) ----------------
        private static readonly PediaFilter[] CodexFilters =
        {
            new PediaFilter(Slimes, "Slimes", Id.PINK_SLIME),
            new PediaFilter(Food, "Food", Id.OCAOCA),
            new PediaFilter(Resources, "Resources", Id.BUZZ_WAX_CRAFT, "Resource"),
            new PediaFilter(Zones, "Zones", Id.REEF),
            new PediaFilter(Undiscovered, "Undiscovered", Id.LOCKED, null, Always), // [CHANGED] always-shown subfilter
            new PediaFilter(Other, "Other", Id.LOCKED),
            // Slimes: diet, then demeanour (Special = special behaviour, Mistress).
            new PediaFilter(VeggieEater, "Veggie Eater", Id.CARROT, "EatsVeggie", Slimes),
            new PediaFilter(MeatEater, "Meat Eater", Id.HENHEN, "EatsMeat", Slimes),
            new PediaFilter(FruitEater, "Fruit Eater", Id.POGO, "EatsFruit", Slimes),
            new PediaFilter(Dangerous, "Dangerous", Id.TARR_SLIME, null, Slimes),
            new PediaFilter(Caution, "Caution", Id.ROCK_SLIME, null, Slimes),
            new PediaFilter(Harmless, "Harmless", Id.PUDDLE_SLIME, null, Slimes),
            new PediaFilter(Special, "Special", Id.GOLD_SLIME, null, Slimes),
            new PediaFilter(Meat, "Meat", Id.ROOSTRO, null, Food),
            new PediaFilter(Fruit, "Fruit", Id.MANGO, null, Food),
            new PediaFilter(Veggie, "Veggie", Id.BEET, null, Food),
            new PediaFilter(Ranch, "Ranch", Id.THE_RANCH, null, Zones),
            new PediaFilter(Wild, "Wild", Id.WILDS, null, Zones),
        };
        private static readonly PediaFilter[] GadgetsFilters =
        {
            new PediaFilter(Science, "Science", Id.LAB),
            new PediaFilter(Gadgets, "Gadgets", Id.UTILITIES),
            new PediaFilter(RanchBuildings, "Ranch Buildings", Id.CORRAL),
            new PediaFilter(Undiscovered, "Undiscovered", Id.LOCKED, null, Always), // [CHANGED] always-shown subfilter
            new PediaFilter(Other, "Other", Id.LOCKED),
        };
        private static readonly PediaFilter[] InfoFilters =
        {
            new PediaFilter(People, "People", Id.OGDEN_RETREAT),
            new PediaFilter(Tutorials, "Tutorials", Id.BASICS, "Tutorial"),
            new PediaFilter(Undiscovered, "Undiscovered", Id.LOCKED, null, Always), // [CHANGED] always-shown subfilter
            new PediaFilter(Other, "Other", Id.LOCKED),
        };
        private static readonly PediaFilter[] NoFilters = new PediaFilter[0];

        /// <summary>The filters of a category (empty for Market / Map).</summary>
        internal static PediaFilter[] FiltersFor(PediaWindow.Category category)
        {
            switch (category)
            {
                case PediaWindow.Category.Codex: return CodexFilters;
                case PediaWindow.Category.Gadgets: return GadgetsFilters;
                case PediaWindow.Category.Info: return InfoFilters;
                default: return NoFilters;
            }
        }

        // ---- Our own tables (Mistress; she audits them) -------------------------------------------------------------
        // Danger: everything not listed is Harmless.
        private static readonly HashSet<Id> DangerousSlimes = new HashSet<Id> { Id.SABER_SLIME, Id.TARR_SLIME, Id.FERAL_SLIME };
        private static readonly HashSet<Id> CautionSlimes = new HashSet<Id>
        {
            Id.ROCK_SLIME, Id.CRYSTAL_SLIME, Id.HUNTER_SLIME, Id.DERVISH_SLIME, Id.TANGLE_SLIME, Id.RAD_SLIME,
            Id.BOOM_SLIME, Id.FIRE_SLIME,
        };
        private static readonly HashSet<Id> SpecialSlimes = new HashSet<Id>
        {
            Id.QUICKSILVER_SLIME, Id.GLITCH_SLIME, Id.GOLD_SLIME, Id.LUCKY_SLIME, Id.LARGO_SLIME, Id.GORDO_SLIME,
            Id.PARTY_GORDO_SLIME, Id.ECHO_NOTE_GORDO_SLIME,
        };
        // Moved out of their vanilla tab.
        private static readonly Id[] RanchExpansions = { Id.OVERGROWTH, Id.GROTTO, Id.DOCKS, Id.LAB }; // Ranch → Codex Zones
        private static readonly HashSet<Id> RanchBuildingIds = new HashSet<Id>
            { Id.CORRAL, Id.COOP, Id.GARDEN, Id.SILO, Id.INCINERATOR, Id.POND }; // Ranch → Gadgets
        private const Id Keys = Id.KEYS; // World → Gadgets (Other)
        private static readonly HashSet<Id> PeopleIds = new HashSet<Id>
            { Id.OGDEN_RETREAT, Id.MOCHI_MANOR, Id.VIKTOR_LAB, Id.PARTNER };
        private static readonly HashSet<Id> ScienceIds = new HashSet<Id>
            { Id.REFINERY, Id.FABRICATOR, Id.BLUEPRINTS, Id.EXTRACTORS, Id.DRONES }; // the rest of Science: Gadgets
        private static readonly HashSet<Id> RanchZones = new HashSet<Id>
            { Id.THE_RANCH, Id.OVERGROWTH, Id.GROTTO, Id.DOCKS, Id.LAB }; // the other zones: Wild

        // ---- Entries ------------------------------------------------------------------------------------------------

        /// <summary>The category an entry is shown in (Codex when unknown).</summary>
        internal static PediaWindow.Category CategoryOf(Id id)
        {
            if (Array.IndexOf(PediaUI.TUTORIALS_ENTRIES, id) >= 0 || PeopleIds.Contains(id)) return PediaWindow.Category.Info;
            if (RanchBuildingIds.Contains(id) || id == Keys || Array.IndexOf(PediaUI.SCIENCE_ENTRIES, id) >= 0)
                return PediaWindow.Category.Gadgets;
            if (Array.IndexOf(RanchExpansions, id) >= 0) return PediaWindow.Category.Codex;
            if (Array.IndexOf(PediaUI.RANCH_ENTRIES, id) >= 0) return PediaWindow.Category.Info;
            return PediaWindow.Category.Codex;
        }

        /// <summary>The entries of a category, tagged, in vanilla order. Empty for Market / Map. Never null.</summary>
        internal static List<PediaEntry> EntriesFor(PediaWindow.Category category)
        {
            var builder = new Builder(category);
            switch (category)
            {
                case PediaWindow.Category.Codex:
                    foreach (var id in PediaUI.SLIMES_ENTRIES) builder.Add(id, SlimeTags);
                    foreach (var id in PediaUI.RESOURCES_ENTRIES) builder.Add(id, ResourceTags);
                    foreach (var id in PediaUI.WORLD_ENTRIES) if (id != Keys) builder.Add(id, ZoneTags);
                    foreach (var id in RanchExpansions) builder.Add(id, ZoneTags);
                    break;
                case PediaWindow.Category.Gadgets:
                    foreach (var id in PediaUI.SCIENCE_ENTRIES)
                        builder.Add(id, (e, b) => e.Tags.Add(ScienceIds.Contains(e.Id) ? Science : Gadgets));
                    builder.Add(Keys, null);
                    foreach (var id in PediaUI.RANCH_ENTRIES)
                        if (RanchBuildingIds.Contains(id)) builder.Add(id, (e, b) => e.Tags.Add(RanchBuildings));
                    break;
                case PediaWindow.Category.Info:
                    foreach (var id in PediaUI.TUTORIALS_ENTRIES) builder.Add(id, (e, b) => e.Tags.Add(Tutorials));
                    foreach (var id in PediaUI.RANCH_ENTRIES)
                        if (!RanchBuildingIds.Contains(id) && Array.IndexOf(RanchExpansions, id) < 0)
                            builder.Add(id, (e, b) => { if (PeopleIds.Contains(e.Id)) e.Tags.Add(People); });
                    break;
            }
            return builder.Finish();
        }

        // Slimes: group + (if discovered) danger, eaters (from the game's diet), special.
        private static void SlimeTags(PediaEntry e, Builder b)
        {
            e.Tags.Add(Slimes);
            if (!e.Unlocked) return;
            e.Tags.Add(DangerousSlimes.Contains(e.Id) ? Dangerous : CautionSlimes.Contains(e.Id) ? Caution : Harmless);
            if (SpecialSlimes.Contains(e.Id)) e.Tags.Add(Special);
            var diet = b.DietOf(e.Id);
            if (diet == null) return;
            foreach (var group in diet)
            {
                if (group == SlimeEat.FoodGroup.VEGGIES) e.Tags.Add(VeggieEater);
                else if (group == SlimeEat.FoodGroup.MEAT) e.Tags.Add(MeatEater);
                else if (group == SlimeEat.FoodGroup.FRUIT) e.Tags.Add(FruitEater);
            }
        }

        // Resources: food (by the item's class) or other resources.
        private static void ResourceTags(PediaEntry e, Builder b)
        {
            var ident = b.FoodIdentOf(e.Id);
            if (ident == null) { e.Tags.Add(Resources); return; }
            e.Tags.Add(Food);
            if (!e.Unlocked) return;
            var id = ident.Value;
            if (Identifiable.IsVeggie(id)) e.Tags.Add(Veggie);
            else if (Identifiable.IsFruit(id)) e.Tags.Add(Fruit);
            else if (Identifiable.MEAT_CLASS.Contains(id)) e.Tags.Add(Meat);
        }

        private static void ZoneTags(PediaEntry e, Builder b)
        {
            e.Tags.Add(Zones);
            if (e.Unlocked) e.Tags.Add(RanchZones.Contains(e.Id) ? Ranch : Wild);
        }

        // Builds one category's entries: game lookups done once, duplicates skipped, Undiscovered / Other added.
        private sealed class Builder
        {
            private readonly PediaDirector _dir;
            private readonly MessageBundle _text;
            private readonly SlimeDefinitions _slimes;
            private readonly HashSet<string> _categoryTags = new HashSet<string>();
            private readonly HashSet<Id> _added = new HashSet<Id>();
            private readonly List<PediaEntry> _entries = new List<PediaEntry>();
            private Dictionary<Id, List<Identifiable.Id>> _idents; // pedia id → identifiables (built on first use)

            internal Builder(PediaWindow.Category category)
            {
                _dir = SRSingleton<SceneContext>.Instance.PediaDirector;
                _text = SRSingleton<GameContext>.Instance.MessageDirector.GetBundle("pedia");
                _slimes = SRSingleton<GameContext>.Instance.SlimeDefinitions;
                foreach (var f in FiltersFor(category))
                    if (f.Tag != Undiscovered && f.Tag != Other) _categoryTags.Add(f.Tag);
            }

            internal void Add(Id id, Action<PediaEntry, Builder> tag)
            {
                if (!_added.Add(id)) return;
                bool unlocked = _dir.IsUnlocked(id);
                if (PediaDirector.HIDDEN_ENTRIES.Contains(id) && !unlocked) return; // as vanilla: not even "???"

                var shown = _dir.Get(id); // the locked entry ("???") when not unlocked
                string key = (shown != null ? shown.id : Id.LOCKED).ToString().ToLowerInvariant();
                var entry = new PediaEntry
                {
                    Id = id,
                    Unlocked = unlocked,
                    TextKey = key,
                    Icon = shown != null && shown.icon != null ? shown.icon : _dir.unknownIcon,
                    Name = _text.Xlate("t." + key),
                };
                try { tag?.Invoke(entry, this); }
                catch (Exception e) { Main.Log.Error($"PediaCatalog: tagging {id} failed: {e}"); }
                if (!unlocked) entry.Tags.Add(Undiscovered);
                _entries.Add(entry);
            }

            internal List<PediaEntry> Finish()
            {
                foreach (var e in _entries)
                    if (!e.Tags.Overlaps(_categoryTags)) e.Tags.Add(Other);
                return _entries;
            }

            internal SlimeEat.FoodGroup[] DietOf(Id id)
            {
                foreach (var ident in IdentsOf(id))
                {
                    if (!Identifiable.IsSlime(ident)) continue;
                    var def = _slimes != null ? _slimes.GetSlimeByIdentifiableId(ident) : null;
                    if (def != null && def.Diet != null) return def.Diet.MajorFoodGroups;
                }
                return null;
            }

            internal Identifiable.Id? FoodIdentOf(Id id)
            {
                foreach (var ident in IdentsOf(id))
                    if (Identifiable.IsFood(ident)) return ident;
                return null;
            }

            private List<Identifiable.Id> IdentsOf(Id id)
            {
                if (_idents == null)
                {
                    _idents = new Dictionary<Id, List<Identifiable.Id>>();
                    foreach (var map in _dir.identMapEntries)
                    {
                        if (!_idents.TryGetValue(map.pediaId, out var list)) _idents[map.pediaId] = list = new List<Identifiable.Id>();
                        list.Add(map.identId);
                    }
                }
                return _idents.TryGetValue(id, out var found) ? found : Empty;
            }

            private static readonly List<Identifiable.Id> Empty = new List<Identifiable.Id>();
        }

        // ---- Icons --------------------------------------------------------------------------------------------------

        /// <summary>A filter's icon: the bundled Icon_Pedia_Filter_&lt;Icon&gt; when it exists, else its game placeholder.</summary>
        internal static Sprite FilterIcon(PediaFilter filter)
        {
            string bundled = UI.UiSprites.PediaFilterPrefix + filter.Icon;
            if (UI.UiSprites.HasBundled(bundled)) return UI.UiSprites.Get(bundled);
            return GameIcon(filter.PlaceholderIcon);
        }

        /// <summary>An entry's own icon (even if locked), the "???" icon for LOCKED, or the unknown icon.</summary>
        internal static Sprite GameIcon(Id id)
        {
            var dir = SRSingleton<SceneContext>.Instance.PediaDirector;
            if (id == Id.LOCKED && dir.lockedEntry != null) return dir.lockedEntry.icon;
            foreach (var e in dir.entries) if (e.id == id && e.icon != null) return e.icon;
            return dir.unknownIcon;
        }
    }
}
