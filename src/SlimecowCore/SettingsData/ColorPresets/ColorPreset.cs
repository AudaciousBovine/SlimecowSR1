using UnityEngine;

namespace Slimecow.Core.SettingsData
{
    // A named colour. In code a colour is just a colour; "Pink Slime" is only its name in the picker (Mistress).
    // [CHANGED] Restructure (2026-11-26): split out of ColorPresets.cs; namespace SlimecowCore; Group and Hidden added
    // (Mistress: presets are grouped in the picker; screen-only colours are stored but not offered).
    // [PERFORMANCE] Immutable data.

    /// <summary>A named colour, offered by colour settings unless hidden.</summary>
    public sealed class ColorPreset
    {
        /// <summary>Shown name, unique (case-insensitive).</summary>
        public string Name { get; }
        public Color Color { get; }
        /// <summary>The picker section it's listed under (e.g. "Slimes").</summary>
        public string Group { get; }
        /// <summary>Stored and usable from code, but not offered in the picker (screen-only colours).</summary>
        public bool Hidden { get; }
        /// <summary>True for presets defined in code (can't be deleted).</summary>
        public bool BuiltIn { get; }

        public ColorPreset(string name, Color color, string group, bool hidden, bool builtIn)
        {
            Name = name;
            Color = color;
            Group = group;
            Hidden = hidden;
            BuiltIn = builtIn;
        }
    }
}
