using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace SlimecowCore.UI
{
    // [CHANGED] Bundled UI sprites (Assets/UI/*.png, embedded in SlimecowCore.dll): one table with each sprite's
    // file, game name (fallback) and 9-slice borders; loaded once on first use and cached.
    // [SOURCE] Unity Texture2D.LoadImage + Sprite.Create with borders. Borders measured from the PNGs (2026-11-21):
    //          window/panel/slot corners 28 px (window lip 13 px inside it), capsule 115/121/115/90, scroll 39, keycap 16.
    // [PERFORMANCE] Each texture decoded once (on first use) and kept for the session. Mipmaps off, non-readable.

    /// <summary>Kit sprite names and their loader. Use the constants, never raw strings.</summary>
    public static class UiSprites
    {
        // ---- Kit names (= PNG file names) ------------------------------------------------------------------------
        public const string Window = "UI_Window";
        public const string Panel = "UI_Panel";
        public const string Slot = "UI_Slot";
        public const string Capsule = "UI_Button_Capsule";
        public const string ScrollTrack = "UI_Scroll_Back";
        public const string ScrollHandle = "UI_Scroll_Handle";
        public const string Keycap = "UI_Keycap";
        public const string Checkmark = "UI_EnableCheckmark";   // [CHANGED] the game's green tick (own colours, no tint)
        public const string DropdownArrow = "UI_DropdownArrow"; // white, tinted by the kit
        public const string UndoArrow = "UI_UndoArrow";         // [CHANGED] reset buttons (own colours)

        public const string MouseBlank = "UI_Mouse_Blank";
        public const string MouseLeft = "UI_Mouse_LeftClick";
        public const string MouseRight = "UI_Mouse_RightClick";
        public const string MouseMiddle = "UI_Mouse_MiddleClick";
        public const string MouseScrollUp = "UI_Mouse_ScrollUp";
        public const string MouseScrollDown = "UI_Mouse_ScrollDown";
        public const string MouseScrollWheel = "UI_Mouse_ScrollWheel";
        public const string MouseBack = "UI_Mouse_Back";
        public const string MouseForward = "UI_Mouse_Forward";

        private const string ResourcePrefix = "SlimecowCore.UI.";
        private const float PixelsPerUnit = 100f; // matches the game canvases' reference pixels per unit

        /// <summary>
        /// Per sprite: the game's own name (fallback), 9-slice border (left, bottom, right, top) and an optional crop
        /// in pixels (x, y from the bottom-left, width, height; zero size = whole image) for icons with empty margins.
        /// </summary>
        private struct Entry
        {
            public string GameName;
            public Vector4 Border;
            public Rect Crop;
            public Entry(string gameName, Vector4 border, Rect crop = default)
            {
                GameName = gameName; Border = border; Crop = crop;
            }
        }

        private static readonly Dictionary<string, Entry> Table = new Dictionary<string, Entry>
        {
            { Window,       new Entry("window_layer00",       new Vector4(28, 28, 28, 28)) },
            { Panel,        new Entry("window_layer01",       new Vector4(28, 28, 28, 28)) },
            { Slot,         new Entry("window_layer02",       new Vector4(28, 28, 28, 28)) },
            { Capsule,      new Entry("button_capsule",       new Vector4(115, 121, 115, 90)) },
            { ScrollTrack,  new Entry("scroll_back",          new Vector4(39, 39, 39, 39)) },
            { ScrollHandle, new Entry("scroll_slider",        new Vector4(39, 39, 39, 39)) },
            { Keycap,       new Entry("ammo_key",             new Vector4(16, 16, 16, 16)) },
            // [CHANGED] Crops measured from the PNGs' opaque pixels (+ a few px margin), 2026-11-21.
            { Checkmark,     new Entry("Checkmark",     Vector4.zero) },                                // 128², already trimmed
            { DropdownArrow, new Entry("DropdownArrow", Vector4.zero) },
            { UndoArrow,     new Entry(null,            Vector4.zero, new Rect(0, 20, 128, 88)) },     // 128², trim top/bottom bands
            // Icons: no slicing, no game equivalent.
            { MouseBlank, default }, { MouseLeft, default }, { MouseRight, default }, { MouseMiddle, default },
            { MouseScrollUp, default }, { MouseScrollDown, default }, { MouseScrollWheel, default },
            { MouseBack, default }, { MouseForward, default },
        };

        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        /// <summary>
        /// The sprite for a kit name. Loads the bundled PNG once; if that fails, falls back to the game's sprite of
        /// the same role (logged). Returns null only if neither exists.
        /// </summary>
        public static Sprite Get(string name)
        {
            if (Cache.TryGetValue(name, out var cached) && cached != null) return cached;

            Table.TryGetValue(name, out var entry);
            var sprite = LoadBundled(name, entry.Border, entry.Crop) ?? FindGameSprite(entry.GameName);
            if (sprite == null) Main.Log.Warn($"UiSprites: '{name}' is neither bundled nor available in the game.");
            Cache[name] = sprite;
            return sprite;
        }

        private static Sprite LoadBundled(string name, Vector4 border, Rect crop)
        {
            try
            {
                using (var stream = typeof(UiSprites).Assembly.GetManifestResourceStream(ResourcePrefix + name + ".png"))
                {
                    if (stream == null) return null;
                    var bytes = new byte[stream.Length];
                    int read = 0;
                    while (read < bytes.Length) read += stream.Read(bytes, read, bytes.Length - read);

                    var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false) { name = name };
                    if (!texture.LoadImage(bytes, true)) return null; // true = free the CPU copy
                    texture.wrapMode = TextureWrapMode.Clamp;
                    texture.filterMode = FilterMode.Bilinear;

                    var rect = crop.width > 0f && crop.height > 0f && crop.xMax <= texture.width && crop.yMax <= texture.height
                        ? crop : new Rect(0, 0, texture.width, texture.height); // [CHANGED] optional icon crop
                    var sprite = Sprite.Create(texture, rect, new Vector2(0.5f, 0.5f), PixelsPerUnit, 0,
                                               SpriteMeshType.FullRect, border);
                    sprite.name = name;
                    return sprite;
                }
            }
            catch (Exception e)
            {
                Main.Log.Warn($"UiSprites: loading bundled '{name}' failed: {e.Message}");
                return null;
            }
        }

        private static Sprite FindGameSprite(string gameName)
        {
            if (string.IsNullOrEmpty(gameName)) return null;
            foreach (var s in Resources.FindObjectsOfTypeAll<Sprite>()) // rare: only when a bundled file is missing
                if (s.name == gameName)
                {
                    Main.Log.Warn($"UiSprites: using the game's '{gameName}' instead of the bundled copy.");
                    return s;
                }
            return null;
        }
    }
}
