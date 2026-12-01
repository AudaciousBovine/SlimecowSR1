using UnityEngine;
using Slimecow.Core.Foundation;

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

        /// <summary>
        /// [CHANGED] 2026-12-01 (Mistress): the name as shown, in the current language for built-in presets
        /// ("core.ui.colors.&lt;name&gt;"); the player's own presets show their name as they typed it. <see cref="Name"/>
        /// stays the id (code, saved files).
        /// </summary>
        public string DisplayName => _displayName != null ? _displayName.Value : Name;

        private readonly LanguageEntry _displayName;
        private const string KeyPrefix = "core.ui.colors.";

        public ColorPreset(string name, Color color, string group, bool hidden, bool builtIn)
        {
            Name = name;
            Color = color;
            Group = group;
            Hidden = hidden;
            BuiltIn = builtIn;
            if (builtIn) _displayName = LanguageLibrary.Ensure(KeyPrefix + LanguageLibrary.KeyPart(name), name);
        }
    }
}
