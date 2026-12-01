using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Slimecow.Core.Foundation
{
    // The game's TextMeshPro fonts by asset name (names from the UI dump).
    // [CHANGED] Restructure (2026-11-26): was GameFonts. Each font is found once and cached (the old Get scanned every
    // call); no "guess from a text on screen" (it picked LiberationSans, see CLAUDE.md); namespace SlimecowCore.
    // The font list / labels for a font setting come back with that setting.
    // [SOURCE] UI dump: every game menu uses "OpenSans SDF".
    // [PERFORMANCE] One Resources.FindObjectsOfTypeAll<TMP_FontAsset>() per font name per session (a handful of fonts).

    /// <summary>The game's TextMeshPro fonts.</summary>
    public static class VanillaFonts
    {
        /// <summary>The game's UI font (all menus).</summary>
        public const string OpenSans = "OpenSans SDF";
        /// <summary>Titles / special text.</summary>
        public const string FlopDesign = "FLOPDesignFont SDF";
        /// <summary>Cyrillic UI text.</summary>
        public const string OpenSansCyrillic = "OpenSans SDF Cyrillic";
        /// <summary>Chinese / Korean UI text.</summary>
        public const string NotoSansCjk = "NotoSansCJKsc-Regular SDF";

        private static readonly Dictionary<string, TMP_FontAsset> Cache = new Dictionary<string, TMP_FontAsset>();

        /// <summary>The game's UI font (<see cref="OpenSans"/>); TMP's default if it isn't found.</summary>
        public static TMP_FontAsset Ui => Get(OpenSans);

        /// <summary>
        /// The game font called <paramref name="name"/>, found once and kept. Falls back to TMP's default font (warned
        /// once) if it isn't loaded; null only if TMP has no fonts at all.
        /// </summary>
        public static TMP_FontAsset Get(string name)
        {
            if (Cache.TryGetValue(name, out var cached) && cached != null) return cached;
            TMP_FontAsset found = null;
            foreach (var font in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
                if (font != null && font.name == name) { found = font; break; }
            if (found == null)
            {
                Main.Log.Warn($"VanillaFonts: '{name}' not found; TMP's default font used.");
                found = TMP_Settings.defaultFontAsset;
            }
            Cache[name] = found;
            return found;
        }
    }
}
