using System;
using System.Collections.Generic;
using UnityEngine;

namespace SlimecowCore
{
    // Every sprite Slimecow uses, by name: its category, where it comes from (our PNG packaged in the DLL, or a vanilla
    // sprite that VanillaSprites finds) and how it is cut. Screens ask for images by name; each loads once.
    // [CHANGED] Restructure (2026-11-25): was UiSprites; now the universal sprite library (Mistress, docs/plan.md →
    // "Sprite library"): entries carry a category; loading moved to UISpriteLoader, pixel processing to
    // UISpriteProcessing; a missing sprite warns once instead of on every request; namespace SlimecowCore. Rebuilt
    // entry by entry as pieces come back (old entries: Legacy/UI/UISpriteLeftovers.cs). Entries are code for now, a
    // data file later (like the colour presets).
    // [CHANGED] Source is either bundled or vanilla (Mistress); the old "ours, game's as backup" is left out for now.
    // [SOURCE] Unity Sprite / 9-slice conventions; entry layout from the old UiSprites table.
    // [PERFORMANCE] A dictionary lookup per request; each sprite loaded once and kept for the session (bundled
    // backgrounds: LoadUncached + Free). Nothing per frame.

    /// <summary>What kind of sprite an entry is.</summary>
    public enum UISpriteCategory
    {
        /// <summary>UI building blocks: 9-sliced shapes (window, panel, capsule, keycap, ...).</summary>
        Block,
        /// <summary>Icons: drawn whole, optionally cropped.</summary>
        Icon,
        /// <summary>Drawn on top of other images (Boom cracks, mouse click parts).</summary>
        Overlay,
        /// <summary>Large images (titles, backgrounds); bundled backgrounds are loaded with LoadUncached and freed after use.</summary>
        Background,
    }

    /// <summary>One library entry: category, source and cutting info.</summary>
    internal readonly struct UISpriteEntry
    {
        public readonly UISpriteCategory Category;
        /// <summary>Vanilla source: the VanillaSprites lookup that finds it. Null = our bundled PNG.</summary>
        public readonly Func<Sprite> Vanilla;
        /// <summary>9-slice border in art pixels (left, bottom, right, top). Bundled only.</summary>
        public readonly Vector4 Border;
        /// <summary>Crop in pixels (x, y from the bottom-left, width, height); zero size = the whole image. Bundled only.</summary>
        public readonly Rect Crop;
        /// <summary>The bundled PNG to read; null = the entry's own name.</summary>
        public readonly string Source;
        public readonly UISpriteProcess Process;
        /// <summary>For Shade: the PNG whose centre grey is the reference (see UISpriteProcessing).</summary>
        public readonly string ShadeReference;
        /// <summary>The PNG's size relative to the art the border was measured on (0.5 = saved at half size); 0 = 1.</summary>
        public readonly float ArtScale;

        public UISpriteEntry(UISpriteCategory category, Vector4 border = default, Rect crop = default,
                             Func<Sprite> vanilla = null, string source = null, UISpriteProcess process = UISpriteProcess.None,
                             string shadeReference = null, float artScale = 1f)
        {
            Category = category; Border = border; Crop = crop; Vanilla = vanilla; Source = source;
            Process = process; ShadeReference = shadeReference; ArtScale = artScale;
        }
    }

    /// <summary>The sprite library. Use the name constants, never raw strings.</summary>
    public static class UISpriteLibrary
    {
        // ---- Building blocks ---------------------------------------------------------------------------------------
        // [CHANGED] Main menu bubble buttons (2026-11-26), split from Mistress's greyscale art when loaded: a white fill
        // (tinted), a shading layer per state (black / white with alpha), and a white ring. 128×64 pills.
        public const string Bubble = "UI_Button_Bubble";
        public const string BubbleShade = "Bubble Shade";
        public const string BubbleShadeHover = "Bubble Shade Hover";
        public const string BubbleShadePress = "Bubble Shade Press";
        public const string BubbleFrame = "UI_Button_BubbleFrame";
        private const string BubbleHoverFile = "UI_Button_BubbleHover";
        private const string BubblePressFile = "UI_Button_BubblePress";
        private static readonly Vector4 BubbleBorder = new Vector4(32, 32, 32, 32); // 32 px round ends (measured 2026-11-22)

        // ---- Icons -------------------------------------------------------------------------------------------------
        /// <summary>[CHANGED] White globe for the language selector (Mistress's art, 128²), 2026-11-26.</summary>
        public const string IconLanguage = "UI_Icon_Language";
        /// <summary>[CHANGED] White dropdown arrow (Mistress's art), 2026-11-26.</summary>
        public const string IconDropdownArrow = "UI_Icon_DropdownArrow";

        // ---- Backgrounds -------------------------------------------------------------------------------------------
        /// <summary>The game's loading picture (vanilla; the title transition and the static title background).</summary>
        public const string LoadingImage = "Vanilla Loading Image";
        /// <summary>[CHANGED] Title add-ons (Mistress's art, 2026-11-26): the "Slimecow" signature (620×112).</summary>
        public const string TitleSlimecow = "UI_Title_Slimecow";
        /// <summary>[CHANGED] The "Reslimed" header (784×376).</summary>
        public const string TitleReslimed = "UI_Title_Reslimed";

        private static readonly Dictionary<string, UISpriteEntry> Entries = BuildEntries();
        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();
        private static readonly HashSet<string> Missing = new HashSet<string>(); // bundled: warned once, not retried
        private static readonly HashSet<string> Warned = new HashSet<string>();  // vanilla: warned once, still retried

        /// <summary>
        /// The sprite called <paramref name="name"/>, loaded once and kept. Names not in the library load as plain
        /// bundled images. Returns null if it can't be found: a missing bundled image is warned once and not retried;
        /// a vanilla one is warned once and retried on the next request (the game may not have loaded it yet).
        /// Never pass a vanilla sprite to <see cref="Free"/>: the game owns it.
        /// </summary>
        public static Sprite Get(string name)
        {
            if (Cache.TryGetValue(name, out var cached) && cached != null) return cached; // destroyed sprites reload
            if (Missing.Contains(name)) return null;

            Entries.TryGetValue(name, out var entry);
            var sprite = entry.Vanilla != null ? FindVanilla(name, entry.Vanilla) : UISpriteLoader.LoadBundled(name, entry);
            if (sprite == null)
            {
                if (entry.Vanilla == null) Missing.Add(name);
                if (entry.Vanilla == null || Warned.Add(name))
                    Main.Log.Warn($"UISpriteLibrary: '{name}' was not found ({(entry.Vanilla != null ? "vanilla" : "bundled")}).");
                return null;
            }
            Cache[name] = sprite;
            return sprite;
        }

        /// <summary>True if a PNG named <paramref name="name"/> is bundled (no loading, no warning). For optional art.</summary>
        public static bool HasBundled(string name) => UISpriteLoader.Exists(name);

        /// <summary>
        /// Loads a bundled image without caching it, for large images used for a while and then dropped (backgrounds).
        /// The caller owns the result and frees it with <see cref="Free"/>. Returns null (logged) if missing. Not for
        /// vanilla entries (use <see cref="Get"/>; the game owns those).
        /// </summary>
        public static Sprite LoadUncached(string name)
        {
            Entries.TryGetValue(name, out var entry);
            if (entry.Vanilla != null)
            {
                Main.Log.Warn($"UISpriteLibrary: '{name}' is vanilla; use Get.");
                return null;
            }
            var sprite = UISpriteLoader.LoadBundled(name, entry);
            if (sprite == null) Main.Log.Warn($"UISpriteLibrary: bundled '{name}' not found.");
            return sprite;
        }

        /// <summary>Destroys a sprite from <see cref="LoadUncached"/> and its texture. Null is ignored.</summary>
        public static void Free(Sprite sprite) => UISpriteLoader.Free(sprite);

        // A lookup that throws counts as not found (fail soft).
        private static Sprite FindVanilla(string name, Func<Sprite> lookup)
        {
            try { return lookup(); }
            catch (Exception e)
            {
                Main.Log.Warn($"UISpriteLibrary: vanilla lookup for '{name}' failed: {e.Message}");
                return null;
            }
        }

        // ---- Entries -----------------------------------------------------------------------------------------------
        // Grouped by category. Add-helpers come back from Legacy/UI/UISpriteLeftovers.cs as entries need them
        // (Icon / Overlay / Background still wait there).

        private static Dictionary<string, UISpriteEntry> BuildEntries()
        {
            var d = new Dictionary<string, UISpriteEntry>();
            Block(d, Bubble, BubbleBorder, process: UISpriteProcess.Mask);
            Block(d, BubbleFrame, BubbleBorder, process: UISpriteProcess.Mask);
            Shade(d, BubbleShade, Bubble);
            Shade(d, BubbleShadeHover, BubbleHoverFile);
            Shade(d, BubbleShadePress, BubblePressFile);

            d[IconLanguage] = new UISpriteEntry(UISpriteCategory.Icon);
            d[IconDropdownArrow] = new UISpriteEntry(UISpriteCategory.Icon);

            d[LoadingImage] = new UISpriteEntry(UISpriteCategory.Background, vanilla: VanillaSprites.LoadingImage);
            d[TitleSlimecow] = new UISpriteEntry(UISpriteCategory.Background);
            d[TitleReslimed] = new UISpriteEntry(UISpriteCategory.Background);
            return d;
        }

        private static void Block(Dictionary<string, UISpriteEntry> d, string name, Vector4 border,
                                  float artScale = 1f, UISpriteProcess process = UISpriteProcess.None) =>
            d[name] = new UISpriteEntry(UISpriteCategory.Block, border, process: process, artScale: artScale);

        // A bubble shading layer read from another PNG, relative to the normal bubble's body grey.
        private static void Shade(Dictionary<string, UISpriteEntry> d, string name, string source) =>
            d[name] = new UISpriteEntry(UISpriteCategory.Block, BubbleBorder, source: source,
                                        process: UISpriteProcess.Shade, shadeReference: Bubble);
    }
}
