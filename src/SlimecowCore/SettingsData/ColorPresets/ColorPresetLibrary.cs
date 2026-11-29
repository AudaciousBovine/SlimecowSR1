using System.Collections.Generic;
using UnityEngine;

namespace SlimecowCore
{
    // Every named colour: offered by colour settings (grouped, unless hidden) and looked up by name from code, once
    // when something is built. Built-ins live here in code for now (later Profiles data).
    // [CHANGED] Restructure (2026-11-26): was ColorPresets (renamed: one letter off ColorPreset); namespace
    // SlimecowCore. Built-ins + Get(name) only for now (Mistress); the player's own presets file and the picker
    // lookups wait in Legacy/Settings/ColorPresetsLeftovers.cs (the file on disk isn't read meanwhile, so nothing is
    // lost). Built-ins redone (Mistress): slime colours added, the "Basic" set dropped, the old "Slime Pink" (EA6191)
    // renamed "Bubble Pink".
    // [SOURCE] Slime values are Mistress's; vanilla values read from the game's UI (UI dumps + the close button's
    //          ColorBlock, 2026-11-21).
    // [PERFORMANCE] A short list; Get is a linear scan (~10 entries), used when something is built, never per frame.

    /// <summary>The named colours. Use the name constants, never raw strings.</summary>
    public static class ColorPresetLibrary
    {
        // ---- Groups ------------------------------------------------------------------------------------------------
        public const string GroupSlimes = "Slimes";
        /// <summary>The game's own menu colours.</summary>
        public const string GroupVanilla = "Vanilla";

        // ---- Names -------------------------------------------------------------------------------------------------
        public const string PinkSlime = "Pink Slime";
        public const string PhosphorSlime = "Phosphor Slime";
        /// <summary>The Phosphor slime's glowing core: the "selected" yellow.</summary>
        public const string PhosphorCore = "Phosphor Core";
        public const string BoomSlime = "Boom Slime";
        /// <summary>The game's button pink (EA6191); the main menu's bubble buttons.</summary>
        public const string BubblePink = "Bubble Pink";
        public const string WindowBlue = "Window Blue";     // window_layer00 in Options
        public const string PanelBlue = "Panel Blue";       // window_layer01
        public const string TabGreen = "Tab Green";         // tab_capsule
        public const string TabYellow = "Tab Yellow";       // tab SelectedImage
        public const string DropdownBlue = "Dropdown Blue"; // dropdowns
        /// <summary>[CHANGED] Plain white (Mistress, 2026-11-26): text on bubble buttons, menu text.</summary>
        public const string White = "White";

        /// <summary>Returned by <see cref="Get"/> for an unknown name: loud on purpose, so it's noticed.</summary>
        public static readonly Color Missing = Color.magenta;

        private static readonly List<ColorPreset> _all = new List<ColorPreset>
        {
            BuiltIn(PinkSlime, new Color32(0xFF, 0x73, 0x91, 0xFF), GroupSlimes),
            BuiltIn(PhosphorSlime, new Color32(0x86, 0x85, 0xCB, 0xFF), GroupSlimes),
            BuiltIn(PhosphorCore, new Color32(0xFC, 0xFD, 0x86, 0xFF), GroupSlimes),
            BuiltIn(BoomSlime, new Color32(0xD8, 0x01, 0x00, 0xFF), GroupSlimes),

            BuiltIn(BubblePink, new Color32(0xEA, 0x61, 0x91, 0xFF), GroupVanilla),
            BuiltIn(WindowBlue, new Color32(0x36, 0xC2, 0xEC, 0xFF), GroupVanilla),
            BuiltIn(PanelBlue, new Color32(0xBA, 0xEB, 0xF4, 0xFF), GroupVanilla),
            BuiltIn(TabGreen, new Color32(0x7F, 0xFD, 0xC9, 0xFF), GroupVanilla),
            BuiltIn(TabYellow, new Color32(0xFF, 0xF1, 0x38, 0xFF), GroupVanilla),
            BuiltIn(DropdownBlue, new Color32(0x61, 0x8B, 0xEA, 0xFF), GroupVanilla),
            BuiltIn(White, Color.white, GroupVanilla),
        };

        /// <summary>All presets, built-ins first (hidden ones included).</summary>
        public static IReadOnlyList<ColorPreset> All => _all;

        /// <summary>
        /// The colour called <paramref name="name"/> (case-insensitive). Unknown names log a warning and return
        /// <see cref="Missing"/> (magenta). Call once when building, not per frame.
        /// </summary>
        public static Color Get(string name)
        {
            for (int i = 0; i < _all.Count; i++)
                if (string.Equals(_all[i].Name, name, System.StringComparison.OrdinalIgnoreCase)) return _all[i].Color;
            Main.Log.Warn($"ColorPresetLibrary: no colour called '{name}'; magenta used.");
            return Missing;
        }

        /// <summary>
        /// [CHANGED] 2026-11-29: true when two colours are the same at 8 bits per channel (what a hex code can show), so
        /// float rounding never hides a match. For finding a colour's preset (Settings colour rows, the picker).
        /// </summary>
        // [SOURCE] Our old ColorPresets.SameColor (Legacy/Settings/ColorPresetsLeftovers.cs).
        public static bool SameColor(Color a, Color b)
        {
            Color32 x = a, y = b;
            return x.r == y.r && x.g == y.g && x.b == y.b && x.a == y.a;
        }

        /// <summary>
        /// [CHANGED] 2026-11-29: the presets a player can pick (hidden ones left out), in order, as a new list. Call when
        /// building a picker / dropdown, not per frame.
        /// </summary>
        public static List<ColorPreset> Visible()
        {
            var list = new List<ColorPreset>();
            foreach (var p in _all) if (!p.Hidden) list.Add(p);
            return list;
        }

        /// <summary>
        /// [CHANGED] 2026-11-29: the index in <paramref name="presets"/> to show for <paramref name="color"/>:
        /// <paramref name="current"/> if that preset has this colour (keeps a chosen preset when two share a colour),
        /// else the first match, else -1.
        /// </summary>
        // [SOURCE] Our old ColorPresets.IndexFor.
        public static int IndexFor(IReadOnlyList<ColorPreset> presets, Color color, int current)
        {
            if (current >= 0 && current < presets.Count && SameColor(presets[current].Color, color)) return current;
            for (int i = 0; i < presets.Count; i++)
                if (SameColor(presets[i].Color, color)) return i;
            return -1;
        }

        private static ColorPreset BuiltIn(string name, Color color, string group, bool hidden = false) =>
            new ColorPreset(name, color, group, hidden, true);
    }
}
