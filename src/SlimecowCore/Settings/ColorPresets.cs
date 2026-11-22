using System.Collections.Generic;
using SlimecowCore.UI.Kit;
using UnityEngine;

namespace SlimecowCore.Settings
{
    // [CHANGED] Named colours offered by every colour setting's preset dropdown (Mistress's colour picker design).
    // Built-ins live in code; saving / deleting your own presets comes in a later step.
    // [SOURCE] Game tints from UiStyle (read from the game's UI); basics are general practice.
    // [PERFORMANCE] A small static list; IndexOf is a linear scan of ~15 entries, run only when a colour changes.

    /// <summary>A named colour.</summary>
    public sealed class ColorPreset
    {
        public string Name { get; }
        public Color Color { get; }
        /// <summary>True for presets defined in code (cannot be deleted).</summary>
        public bool BuiltIn { get; }

        public ColorPreset(string name, Color color, bool builtIn)
        {
            Name = name;
            Color = color;
            BuiltIn = builtIn;
        }
    }

    /// <summary>The colour presets shared by all colour settings.</summary>
    public static class ColorPresets
    {
        private static readonly List<ColorPreset> _all = new List<ColorPreset>
        {
            BuiltIn("White", Color.white),
            BuiltIn("Black", Color.black),
            BuiltIn("Slime Pink", UiStyle.Pink),
            BuiltIn("Window Blue", UiStyle.WindowBlue),
            BuiltIn("Panel Blue", UiStyle.PanelBlue),
            BuiltIn("Tab Green", UiStyle.TabIdle),
            BuiltIn("Tab Yellow", UiStyle.TabSelected),
            BuiltIn("Dropdown Blue", UiStyle.DropdownBlue),
            BuiltIn("Red", new Color32(0xE5, 0x39, 0x35, 0xFF)),
            BuiltIn("Orange", new Color32(0xFB, 0x8C, 0x00, 0xFF)),
            BuiltIn("Yellow", new Color32(0xFF, 0xEB, 0x3B, 0xFF)),
            BuiltIn("Green", new Color32(0x43, 0xA0, 0x47, 0xFF)),
            BuiltIn("Cyan", new Color32(0x00, 0xBC, 0xD4, 0xFF)),
            BuiltIn("Purple", new Color32(0x8E, 0x24, 0xAA, 0xFF)),
            BuiltIn("Grey", new Color32(0x9E, 0x9E, 0x9E, 0xFF)),
        };

        /// <summary>All presets, built-ins first.</summary>
        public static IReadOnlyList<ColorPreset> All => _all;

        /// <summary>Index of the preset with exactly this colour (compared as 8-bit RGBA), or -1.</summary>
        public static int IndexOf(Color color)
        {
            Color32 c = color;
            for (int i = 0; i < _all.Count; i++)
            {
                Color32 p = _all[i].Color;
                if (p.r == c.r && p.g == c.g && p.b == c.b && p.a == c.a) return i;
            }
            return -1;
        }

        private static ColorPreset BuiltIn(string name, Color color) => new ColorPreset(name, color, true);
    }
}
