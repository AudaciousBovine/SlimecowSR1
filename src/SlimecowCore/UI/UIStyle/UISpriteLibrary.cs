using System.Collections.Generic;
using UnityEngine;

namespace SlimecowCore
{
    // Every sprite Slimecow uses, by name: its category, where it comes from (our bundled PNG, the game's sprite, or
    // ours with the game's as fallback) and how it is cut. Screens ask for images by name; each loads once.
    // [CHANGED] Restructure (2026-11-25): was UiSprites; now the universal sprite library (Mistress, docs/plan.md →
    // "Sprite library"): entries carry a category; loading moved to UISpriteLoader, pixel processing to
    // UISpriteProcessing; a missing sprite warns once instead of on every request; namespace SlimecowCore. Starts
    // empty and is rebuilt as pieces come back (old entries: Legacy/UI/UISpriteLeftovers.cs). Entries are code for
    // now, a data file later (like the colour presets).
    // [SOURCE] Unity Sprite / 9-slice conventions; entry layout from the old UiSprites table.
    // [PERFORMANCE] A dictionary lookup per request; each sprite decoded once and kept for the session (backgrounds:
    // LoadUncached + Free). Nothing per frame.

    /// <summary>What kind of sprite an entry is.</summary>
    public enum UISpriteCategory
    {
        /// <summary>UI building blocks: 9-sliced shapes (window, panel, capsule, keycap, ...).</summary>
        Block,
        /// <summary>Icons: drawn whole, optionally cropped.</summary>
        Icon,
        /// <summary>Drawn on top of other images (Boom cracks, mouse click parts).</summary>
        Overlay,
        /// <summary>Large images (titles, backgrounds); backgrounds are loaded with LoadUncached and freed after use.</summary>
        Background,
    }

    /// <summary>One library entry: category, source and cutting info.</summary>
    internal readonly struct UISpriteEntry
    {
        public readonly UISpriteCategory Category;
        /// <summary>The game's sprite name (fallback, or the only source when nothing is bundled); null = none.</summary>
        public readonly string GameName;
        /// <summary>9-slice border in art pixels (left, bottom, right, top).</summary>
        public readonly Vector4 Border;
        /// <summary>Crop in pixels (x, y from the bottom-left, width, height); zero size = the whole image.</summary>
        public readonly Rect Crop;
        /// <summary>The bundled PNG to read; null = the entry's own name.</summary>
        public readonly string Source;
        public readonly UISpriteProcess Process;
        /// <summary>For Shade: the PNG whose centre grey is the reference (see UISpriteProcessing).</summary>
        public readonly string ShadeReference;
        /// <summary>The PNG's size relative to the art the border was measured on (0.5 = saved at half size); 0 = 1.</summary>
        public readonly float ArtScale;

        public UISpriteEntry(UISpriteCategory category, Vector4 border = default, Rect crop = default,
                             string gameName = null, string source = null, UISpriteProcess process = UISpriteProcess.None,
                             string shadeReference = null, float artScale = 1f)
        {
            Category = category; Border = border; Crop = crop; GameName = gameName; Source = source;
            Process = process; ShadeReference = shadeReference; ArtScale = artScale;
        }
    }

    /// <summary>The sprite library. Use the name constants, never raw strings.</summary>
    public static class UISpriteLibrary
    {
        // ---- Names ---------------------------------------------------------------------------------------------------
        // [CHANGED] Empty for now (Mistress, 2026-11-25): each image is added when the piece that uses it comes back.
        // The old names, cutting values and entry lines wait in Legacy/UI/UISpriteLeftovers.cs.

        private static readonly Dictionary<string, UISpriteEntry> Entries = BuildEntries();
        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();
        private static readonly HashSet<string> Missing = new HashSet<string>(); // warned once, not retried

        /// <summary>
        /// The sprite called <paramref name="name"/>: our bundled PNG, else the game's sprite of the same role. Loaded
        /// once and kept. Names not in the library load as plain bundled images. Returns null if
        /// neither exists (warned once, not retried).
        /// </summary>
        public static Sprite Get(string name)
        {
            if (Cache.TryGetValue(name, out var cached) && cached != null) return cached; // destroyed sprites reload
            if (Missing.Contains(name)) return null;

            Entries.TryGetValue(name, out var entry);
            var sprite = UISpriteLoader.LoadBundled(name, entry);
            if (sprite == null && entry.GameName != null)
            {
                sprite = UISpriteLoader.FindGameSprite(entry.GameName);
                if (sprite != null) Main.Log.Warn($"UISpriteLibrary: '{name}' uses the game's '{entry.GameName}' (bundled copy missing).");
            }
            if (sprite == null)
            {
                Missing.Add(name);
                Main.Log.Warn($"UISpriteLibrary: '{name}' is neither bundled nor available in the game.");
                return null;
            }
            Cache[name] = sprite;
            return sprite;
        }

        /// <summary>True if a PNG named <paramref name="name"/> is bundled (no loading, no warning). For optional art.</summary>
        public static bool HasBundled(string name) => UISpriteLoader.Exists(name);

        /// <summary>
        /// Loads a bundled image without caching it, for large images used for a while and then dropped (backgrounds).
        /// The caller owns the result and frees it with <see cref="Free"/>. Returns null (logged) if missing.
        /// </summary>
        public static Sprite LoadUncached(string name)
        {
            Entries.TryGetValue(name, out var entry);
            var sprite = UISpriteLoader.LoadBundled(name, entry);
            if (sprite == null) Main.Log.Warn($"UISpriteLibrary: bundled '{name}' not found.");
            return sprite;
        }

        /// <summary>Destroys a sprite from <see cref="LoadUncached"/> and its texture. Null is ignored.</summary>
        public static void Free(Sprite sprite) => UISpriteLoader.Free(sprite);

        // ---- Entries -----------------------------------------------------------------------------------------------

        private static Dictionary<string, UISpriteEntry> BuildEntries()
        {
            var d = new Dictionary<string, UISpriteEntry>();
            // Add entries here, grouped by category. The short add-helpers (Block / Icon / Overlay / Background / Shade)
            // wait in Legacy/UI/UISpriteLeftovers.cs and come back with the first entries.
            return d;
        }
    }
}
