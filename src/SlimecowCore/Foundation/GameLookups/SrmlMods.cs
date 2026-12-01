using System.Collections.Generic;
using System.IO;
using SRML;
using Slimecow.Core.SettingsData;

namespace Slimecow.Core.Foundation
{
    // What SRML knows about the loaded mods, and its folders, for the Mods menu. Public SRML API only.
    // [CHANGED] 2026-11-26: new (Mistress: the Mods menu replaces SRML's own). Lives with the game lookups although
    // it reads SRML, not the game (Mistress, 2026-11-26).
    // [SOURCE] SRML reflection: SRModLoader.LoadedMods / GetModInfo, SRModInfo (Id, Name, Author, Description, Version,
    //          Dependencies), FileSystem.ModPath. SRML's own ModMenuUI is internal.
    // [PERFORMANCE] Loaded() copies SRML's list (a handful of mods); call once per menu open.

    /// <summary>The loaded SRML mods and SRML's folders.</summary>
    public static class SrmlMods
    {
        /// <summary>The loaded mods in SRML's order (a new list each call). Empty if SRML has none.</summary>
        public static List<SRModInfo> Loaded()
        {
            var list = new List<SRModInfo>();
            var mods = SRModLoader.LoadedMods;
            if (mods != null)
                foreach (var mod in mods)
                    if (mod != null) list.Add(mod);
            return list;
        }

        /// <summary>The display name of the mod with <paramref name="id"/>, or the id itself if it isn't loaded.</summary>
        public static string NameOf(string id)
        {
            var info = string.IsNullOrEmpty(id) ? null : SRModLoader.GetModInfo(id);
            return info != null && !string.IsNullOrEmpty(info.Name) ? info.Name : id;
        }

        /// <summary>SRML's mods folder (…\Slime Rancher\SRML\Mods), full path.</summary>
        public static string ModsFolder => Path.GetFullPath(FileSystem.ModPath);

        /// <summary>SRML's config folder (…\LocalLow\Monomi Park\Slime Rancher\SRML\Config), full path.</summary>
        public static string ConfigFolder => SettingsRegistry.ConfigDirectory;
    }
}
