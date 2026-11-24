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
        // [CHANGED] Recolourable bubble buttons (main menu), split from Mistress's greyscale art when loaded:
        // a white fill (tinted), a shading layer per state (black / white with alpha), and a white ring.
        public const string Bubble = "UI_Button_Bubble";                       // fill: pill shape, white
        public const string BubbleShade = "Bubble Shade";                       // shading, normal
        public const string BubbleShadeHover = "Bubble Shade Hover";            // shading, hovered / selected
        public const string BubbleShadePress = "Bubble Shade Press";            // shading, pressed
        public const string BubbleFrame = "UI_Button_BubbleFrame";             // ring, white
        private const string BubbleHoverFile = "UI_Button_BubbleHover";
        private const string BubblePressFile = "UI_Button_BubblePress";
        // [CHANGED] Slimepedia device (Mistress): window frame and inner "screen" panels, white (tinted by the kit).
        public const string FrameBoxy = "UI_Frame_Boxy";
        public const string FrameBoxyGlow = "UI_Frame_BoxyGlow";
        public const string PediaTabCodex = "Icon_Pedia_Tab_Codex";     // [CHANGED] device category tabs (Mistress)
        public const string PediaTabGadgets = "Icon_Pedia_Tab_Gadgets";
        public const string PediaTabInfo = "Icon_Pedia_Tab_Info";
        public const string PediaTabMarket = "Icon_Pedia_Tab_Market";
        public const string PediaTabMap = "Icon_Pedia_Tab_Map";
        public const string PediaTabContacts = "Icon_Pedia_Tab_Contacts"; // later (Mistress)
        public const string PediaTabAchievements = "Icon_Pedia_Tab_Achievements"; // [CHANGED]
        public const string PediaHintContains = "Icon_Pedia_Hint_Contains";  // [CHANGED] filter click hints (Mistress)
        public const string PediaHintIncludes = "Icon_Pedia_Hint_Includes";
        public const string PediaHintExclude = "Icon_Pedia_Hint_Exclude";
        public const string PediaHintAdd = "Icon_Pedia_Hint_AddSelected";
        public const string PediaFilterPrefix = "Icon_Pedia_Filter_";     // + filter icon name; optional (game icon fallback)
        public const string ScrollTrack = "UI_Scroll_Back";
        public const string ScrollHandle = "UI_Scroll_Handle";
        public const string Keycap = "UI_Keycap";
        public const string Checkmark = "UI_EnableCheckmark";   // [CHANGED] the game's green tick (own colours, no tint)
        public const string DropdownArrow = "UI_DropdownArrow"; // white, tinted by the kit
        public const string EnableSlime = "UI_EnableSlime";   // [CHANGED] checkbox "on": the Pink slime (Mistress's art, own colours)
        public const string RevertSlime = "UI_RevertSlime";   // [CHANGED] revert / reset: the Boom slime (Mistress's art, own colours)
        public const string RevertArrow = "UI_RevertArrow";   // [CHANGED] revert in Icons mode: arrow into a box (Mistress's art)
        public const string UndoArrow = "UI_UndoArrow";         // [CHANGED] reset buttons (own colours)

        // [CHANGED] Save Manager icons (Mistress's art, Assets/Icons): card stats and the game modes.
        public const string SaveDays = "Icon_Save_Days";
        public const string SaveMoney = "Icon_Save_Money";
        public const string SaveRanch = "Icon_Save_Ranch";
        public const string SaveSlimes = "Icon_Save_Slimes";
        public const string SaveZones = "Icon_Save_Zones";
        public const string SaveDiscoveries = "Icon_Save_Discoveries";
        public const string SavePlayed = "Icon_Save_Played";   // [CHANGED] play time
        public const string SaveCreated = "Icon_Save_Created"; // [CHANGED] creation date
        public const string ModeAdventure = "Icon_Mode_Adventure";
        public const string ModeCasual = "Icon_Mode_Casual";
        public const string ModeRush = "Icon_Mode_Rush";

        public const string LanguageIcon = "Icon_Language"; // [CHANGED] white globe (Assets/Icons), tinted by the kit
        // [CHANGED] Main menu logo (Mistress's art, 2000 wide), picked by the Title setting.
        public const string TitleLogo = "UI_Title_Slimecow";
        public const string TitleReslimed = "UI_Title_Reslimed"; // [CHANGED] alternate title (Assets/Background)

        // [CHANGED] Static main menu backgrounds (Assets/Background, 1280×720). Loaded with LoadUncached, not cached.
        public const string BgHomeDawn = "UI_BG_HomeDawn";
        public const string BgHomeDay = "UI_BG_HomeDay";
        public const string BgHomeDusk = "UI_BG_HomeDusk";
        public const string BgHomeNight = "UI_BG_HomeNight";

        public const string MouseBase = "UI_Mouse_Base";
        private static readonly Entry MouseCrop = new Entry(null, Vector4.zero, new Rect(19, 45, 322, 379)); // [CHANGED] shared crop
        // [CHANGED] The base is brightened at load (Mistress: tinted, the art's mid greys made the pink mauve): its lightest
        // grey becomes white, shading kept, so a tint lands at the tint's own brightness.
        private static readonly Entry MouseBaseEntry = new Entry(null, Vector4.zero, new Rect(19, 45, 322, 379), null, Process.Brighten);   // [CHANGED] greyscale mouse; the Mouse* below are overlays on it (Mistress)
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

        /// <summary>[CHANGED] How a bundled image is changed when loaded (see SpriteLayers).</summary>
        private enum Process { None, Mask, Shade, Brighten } // [CHANGED] Brighten: greys stretched so the lightest is white

        /// <summary>
        /// Per sprite: the game's own name (fallback), 9-slice border (left, bottom, right, top), an optional crop
        /// in pixels (x, y from the bottom-left, width, height; zero size = whole image) for icons with empty margins,
        /// [CHANGED] the source PNG (null = the kit name) and how it's processed when loaded.
        /// </summary>
        private struct Entry
        {
            public string GameName;
            public Vector4 Border;
            public Rect Crop;
            public string Source;
            public Process Process;
            // [CHANGED] The PNG's size relative to the art the border was measured on (0.5 = saved at half size,
            // Mistress 2026-11-22). Border and pixels-per-unit are scaled by it, so it looks the same on screen.
            // 0 (a default entry) = 1.
            public float ArtScale;
            public Entry(string gameName, Vector4 border, Rect crop = default, string source = null,
                         Process process = Process.None, float artScale = 1f)
            {
                GameName = gameName; Border = border; Crop = crop; Source = source; Process = process; ArtScale = artScale;
            }
        }

        private static readonly Vector4 BubbleBorder = new Vector4(32, 32, 32, 32); // 128x64 pills: 32 px round ends
        private static readonly Vector4 BoxyBorder = new Vector4(20, 32, 20, 20); // [CHANGED] left, bottom, right, top
        private const float HalfSize = 0.5f; // [CHANGED] art re-saved at 50 % (see Entry.ArtScale)

        private static readonly Dictionary<string, Entry> Table = new Dictionary<string, Entry>
        {
            // [CHANGED] Saved at half size (210 px wide); borders still in the original 420 px art's pixels.
            { Window,       new Entry("window_layer00",       new Vector4(28, 28, 28, 28), artScale: HalfSize) },
            { Panel,        new Entry("window_layer01",       new Vector4(28, 28, 28, 28), artScale: HalfSize) },
            { Slot,         new Entry("window_layer02",       new Vector4(28, 28, 28, 28), artScale: HalfSize) },
            { Capsule,      new Entry("button_capsule",       new Vector4(115, 121, 115, 90)) },
            // [CHANGED] 123×143: 7 px margin (Glow: its glow), ~10 px corners, shaded lip in the bottom ~30 rows
            // (measured 2026-11-22).
            { PediaTabCodex, default }, { PediaTabGadgets, default }, { PediaTabInfo, default },
            { PediaTabMarket, default }, { PediaTabMap, default }, { PediaTabContacts, default }, { PediaTabAchievements, default },
            { PediaHintContains, default }, { PediaHintIncludes, default }, { PediaHintExclude, default },
            { PediaHintAdd, default },
            { FrameBoxy,     new Entry(null, BoxyBorder) },
            { FrameBoxyGlow, new Entry(null, BoxyBorder) },
            // [CHANGED] Bubble buttons (measured 2026-11-22).
            { Bubble,           new Entry(null, BubbleBorder, default, null, Process.Mask) },
            { BubbleShade,      new Entry(null, BubbleBorder, default, Bubble, Process.Shade) },
            { BubbleShadeHover, new Entry(null, BubbleBorder, default, BubbleHoverFile, Process.Shade) },
            { BubbleShadePress, new Entry(null, BubbleBorder, default, BubblePressFile, Process.Shade) },
            { BubbleFrame,      new Entry(null, BubbleBorder, default, null, Process.Mask) },
            { ScrollTrack,  new Entry("scroll_back",          new Vector4(39, 39, 39, 39)) },
            { ScrollHandle, new Entry("scroll_slider",        new Vector4(39, 39, 39, 39)) },
            { Keycap,       new Entry("ammo_key",             new Vector4(16, 16, 16, 16)) },
            // [CHANGED] Crops measured from the PNGs' opaque pixels (+ a few px margin), 2026-11-21.
            { Checkmark,     new Entry("Checkmark",     Vector4.zero) },                                // 128², already trimmed
            { DropdownArrow, new Entry("DropdownArrow", Vector4.zero) },
            { UndoArrow,     new Entry(null,            Vector4.zero, new Rect(0, 10, 128, 92)) },
            { EnableSlime,   new Entry(null,            Vector4.zero, new Rect(16, 14, 97, 93)) },
            { RevertSlime,   new Entry(null,            Vector4.zero, new Rect(7, 16, 107, 100)) },    // [CHANGED] 128², visible x 8–112, rows 17–114 from the bottom (+1 px)     // [CHANGED] 128², visible x 17–111, rows 15–105 from the bottom (+1 px)     // [CHANGED] 128², new art: visible rows 28–116 (+2 px)
            // Icons: no slicing, no game equivalent.
            { LanguageIcon, default },
            { SaveDays, default }, { SaveMoney, default }, { SaveRanch, default }, { SaveSlimes, default }, // [CHANGED]
            { SaveZones, default }, { SaveDiscoveries, default }, { SavePlayed, default }, { SaveCreated, default },
            { ModeAdventure, default }, { ModeCasual, default }, { ModeRush, default },
            { TitleLogo, default }, { TitleReslimed, default }, // [CHANGED] no slicing
            // [CHANGED] Mouse layers (424², Mistress's art): all cropped to the same shared area (every layer's visible
            // pixels: x 20–339, rows 46–423 from the bottom, +1 px), so the mouse fills more and the layers still line up.
            { MouseBase, MouseBaseEntry }, { MouseLeft, MouseCrop }, { MouseRight, MouseCrop }, { MouseMiddle, MouseCrop },
            { MouseScrollUp, MouseCrop }, { MouseScrollDown, MouseCrop }, { MouseScrollWheel, MouseCrop },
            { MouseBack, MouseCrop }, { MouseForward, MouseCrop },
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
            var sprite = LoadBundled(name, entry) ?? FindGameSprite(entry.GameName);
            if (sprite == null) Main.Log.Warn($"UiSprites: '{name}' is neither bundled nor available in the game.");
            Cache[name] = sprite;
            return sprite;
        }

        /// <summary>
        /// [CHANGED] True if a PNG named <paramref name="name"/> is bundled (no loading, no warning). For optional art,
        /// e.g. Slimepedia filter icons that fall back to a game icon until drawn.
        /// </summary>
        public static bool HasBundled(string name) =>
            typeof(UiSprites).Assembly.GetManifestResourceInfo(ResourcePrefix + name + ".png") != null;

        /// <summary>
        /// [CHANGED] Loads a plain bundled image (no slicing / processing) without caching it, e.g. large backgrounds
        /// used for a while and then dropped. The caller owns the result: free it with <see cref="Free"/>.
        /// Returns null (logged) if the file is missing.
        /// </summary>
        public static Sprite LoadUncached(string name)
        {
            var sprite = LoadBundled(name, default);
            if (sprite == null) Main.Log.Warn($"UiSprites: bundled '{name}' not found.");
            return sprite;
        }

        /// <summary>[CHANGED] Destroys a sprite from <see cref="LoadUncached"/> and its texture. Null is ignored.</summary>
        public static void Free(Sprite sprite)
        {
            if (sprite == null) return;
            if (sprite.texture != null) UnityEngine.Object.Destroy(sprite.texture);
            UnityEngine.Object.Destroy(sprite);
        }

        private static Sprite LoadBundled(string name, Entry entry)
        {
            try
            {
                bool process = entry.Process != Process.None;
                var texture = Decode(entry.Source ?? name, readable: process);
                if (texture == null) return null;
                texture.name = name;
                if (entry.Process == Process.Mask) SpriteLayers.MakeWhite(texture);
                else if (entry.Process == Process.Shade) SpriteLayers.MakeShade(texture, ShadeReference());
                else if (entry.Process == Process.Brighten) SpriteLayers.Brighten(texture);
                if (process) texture.Apply(false, true); // upload, then free the CPU copy

                var crop = entry.Crop;
                var rect = crop.width > 0f && crop.height > 0f && crop.xMax <= texture.width && crop.yMax <= texture.height
                    ? crop : new Rect(0, 0, texture.width, texture.height); // [CHANGED] optional icon crop
                float scale = entry.ArtScale > 0f ? entry.ArtScale : 1f; // [CHANGED] half-size art looks the same
                var sprite = Sprite.Create(texture, rect, new Vector2(0.5f, 0.5f), PixelsPerUnit * scale, 0,
                                           SpriteMeshType.FullRect, entry.Border * scale);
                sprite.name = name;
                return sprite;
            }
            catch (Exception e)
            {
                Main.Log.Warn($"UiSprites: loading bundled '{name}' failed: {e.Message}");
                return null;
            }
        }

        // A bundled PNG as a texture, or null if missing. Readable textures keep their CPU copy (for processing).
        private static Texture2D Decode(string file, bool readable)
        {
            using (var stream = typeof(UiSprites).Assembly.GetManifestResourceStream(ResourcePrefix + file + ".png"))
            {
                if (stream == null) return null;
                var bytes = new byte[stream.Length];
                int read = 0;
                while (read < bytes.Length) read += stream.Read(bytes, read, bytes.Length - read);

                var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!texture.LoadImage(bytes, !readable)) return null; // true = free the CPU copy
                texture.wrapMode = TextureWrapMode.Clamp;
                texture.filterMode = FilterMode.Bilinear;
                return texture;
            }
        }

        private static float _shadeReference = -1f;

        // [CHANGED] The normal bubble's body grey (its centre pixel): all shading is relative to it, so the hover /
        // press art keeps its brightness difference. Read once.
        private static float ShadeReference()
        {
            if (_shadeReference >= 0f) return _shadeReference;
            var normal = Decode(Bubble, readable: true);
            _shadeReference = normal != null ? SpriteLayers.CentreGrey(normal) : SpriteLayers.DefaultReference;
            if (normal != null) UnityEngine.Object.Destroy(normal);
            return _shadeReference;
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

    // [CHANGED] Turns greyscale button art into recolourable layers (Mistress: bubble buttons, option A).
    // Unity's UI colouring only multiplies (tint × texture), so grey art can't reach bright colours. Instead:
    // - Mask: the shape in white (alpha kept) → the tint shows exactly;
    // - Shade: each pixel compared to a reference grey (the body): darker → black, lighter → white, with alpha by
    //   how far it is, so drawn over the tinted fill it reproduces the art's lighting on any colour.
    // [SOURCE] General practice for recolourable UI (separate colour and lighting layers).
    // [PERFORMANCE] Once per sprite at first use (128×64 px each). Nothing per frame.

    /// <summary>Pixel processing for recolourable sprite layers. Textures must be readable.</summary>
    internal static class SpriteLayers
    {
        /// <summary>Reference grey when the normal art is missing (0–255).</summary>
        internal const float DefaultReference = 166f;

        /// <summary>RGB set to white, alpha kept.</summary>
        internal static void MakeWhite(Texture2D texture)
        {
            var pixels = texture.GetPixels32();
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255, 255, 255, pixels[i].a);
            texture.SetPixels32(pixels);
        }

        /// <summary>Lighting relative to <paramref name="reference"/> (0–255 grey) as black / white with alpha.</summary>
        internal static void MakeShade(Texture2D texture, float reference)
        {
            reference = Mathf.Clamp(reference, 1f, 254f);
            var pixels = texture.GetPixels32();
            for (int i = 0; i < pixels.Length; i++)
            {
                var p = pixels[i];
                float grey = (p.r + p.g + p.b) / 3f;
                bool darker = grey <= reference;
                float strength = darker ? 1f - grey / reference : (grey - reference) / (255f - reference);
                byte rgb = darker ? (byte)0 : (byte)255;
                pixels[i] = new Color32(rgb, rgb, rgb, (byte)Mathf.RoundToInt(Mathf.Clamp01(strength) * p.a));
            }
            texture.SetPixels32(pixels);
        }

        /// <summary>
        /// [CHANGED] Stretches the greys (visible pixels) so the lightest becomes white; darker parts keep their relative
        /// shading. Alpha unchanged.
        /// </summary>
        internal static void Brighten(Texture2D texture)
        {
            var pixels = texture.GetPixels32();
            float max = 1f;
            for (int i = 0; i < pixels.Length; i++)
                if (pixels[i].a > 8) max = Mathf.Max(max, (pixels[i].r + pixels[i].g + pixels[i].b) / 3f);
            float scale = 255f / max;
            for (int i = 0; i < pixels.Length; i++)
            {
                var p = pixels[i];
                pixels[i] = new Color32((byte)Mathf.Min(255f, p.r * scale), (byte)Mathf.Min(255f, p.g * scale),
                                        (byte)Mathf.Min(255f, p.b * scale), p.a);
            }
            texture.SetPixels32(pixels);
        }

        /// <summary>The grey (0–255) of the texture's centre pixel.</summary>
        internal static float CentreGrey(Texture2D texture)
        {
            var c = (Color32)texture.GetPixel(texture.width / 2, texture.height / 2);
            return (c.r + c.g + c.b) / 3f;
        }
    }
}
