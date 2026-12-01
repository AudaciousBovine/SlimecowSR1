using System;
using System.IO;
using UnityEngine;

namespace Slimecow.Core.Foundation
{
    // [CHANGED] 2026-12-01: new (Mistress: the language export opens its folder). Shared by the Mods menu's folder
    // buttons and the export; moved out of UIModsMenu.OpenFolder.
    // [SOURCE] UIModsMenu.OpenFolder (Application.OpenURL with a file:// URI opens the system's file browser).
    // [PERFORMANCE] Once per click.

    /// <summary>Opens folders in the system's file browser.</summary>
    public static class FolderOpener
    {
        /// <summary>
        /// Opens <paramref name="path"/> in the file browser, creating it first if it's missing. Returns false (logged)
        /// if it couldn't. Never throws.
        /// </summary>
        public static bool Open(string path)
        {
            try
            {
                Directory.CreateDirectory(path);
                Application.OpenURL(new Uri(path).AbsoluteUri);
                Main.Log.Debug("FolderOpener: opened " + path);
                return true;
            }
            catch (Exception e)
            {
                Main.Log.Warn($"FolderOpener: couldn't open '{path}': {e.Message}");
                return false;
            }
        }
    }
}
