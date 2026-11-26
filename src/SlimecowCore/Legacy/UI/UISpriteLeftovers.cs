// [TEMPORARY] Restructure (2026-11-25): the sprite library's entries, waiting here until the piece that uses them comes
// back (Mistress: the library starts empty and is rebuilt as we go). Not compiled (Legacy/). When a piece returns, copy
// its names and entry lines into UI/UIStyle/UISpriteLibrary.cs; delete this file once it is empty.
// Values measured from the PNGs: borders 2026-11-21 (window / panel / slot corners 28 px, capsule 115/121/115/90,
// scroll 39, keycap 16), bubble and boxy 2026-11-22, crops from the opaque pixels (+ a small margin).
// Legacy code calls these UiSprites.X; open: TitleLogo was renamed TitleSlimecow (pairs with TitleReslimed), confirm
// with Mistress when the title screen comes back.
// The "gameName" arguments below were the old backup (the game's sprite when our PNG was missing). The library's
// source is now either bundled or vanilla (VanillaSprites), and the backup is left out for now (Mistress,
// 2026-11-25): drop gameName when an entry comes back, unless the backup is brought back. The old scan was:
//   foreach (var s in Resources.FindObjectsOfTypeAll<Sprite>()) if (s.name == gameName) return s;

using UnityEngine;

namespace SlimecowCore
{
    internal static class UISpriteLeftovers
    {
        // ---- Building blocks ---------------------------------------------------------------------------------------
        public const string Window = "UI_Window";
        public const string Panel = "UI_Panel";
        public const string Slot = "UI_Slot";
        public const string Capsule = "UI_Button_Capsule";
        public const string Keycap = "UI_Keycap";
        public const string ScrollTrack = "UI_Scroll_Back";
        public const string ScrollHandle = "UI_Scroll_Handle";
        // Slimepedia device frame and its glow version (white, tinted).
        public const string FrameBoxy = "UI_Frame_Boxy";
        public const string FrameBoxyGlow = "UI_Frame_BoxyGlow";
        // Main menu bubble buttons, split from Mistress's greyscale art: white fill, shading per state, white ring.
        public const string Bubble = "UI_Button_Bubble";
        public const string BubbleShade = "Bubble Shade";
        public const string BubbleShadeHover = "Bubble Shade Hover";
        public const string BubbleShadePress = "Bubble Shade Press";
        public const string BubbleFrame = "UI_Button_BubbleFrame";
        private const string BubbleHoverFile = "UI_Button_BubbleHover";
        private const string BubblePressFile = "UI_Button_BubblePress";

        // ---- Icons -------------------------------------------------------------------------------------------------
        public const string Checkmark = "UI_EnableCheckmark";   // the game's green tick (own colours)
        public const string DropdownArrow = "UI_DropdownArrow"; // white, tinted
        public const string EnableSlime = "UI_EnableSlime";     // checkbox "on": the Pink slime (own colours)
        public const string RevertSlime = "UI_RevertSlime";     // revert / reset: the Boom slime (own colours)
        public const string RevertArrow = "UI_RevertArrow";     // revert in Icons mode: arrow into a box
        public const string LanguageIcon = "Icon_Language";     // white globe, tinted
        public const string PediaTabCodex = "Icon_Pedia_Tab_Codex";
        public const string PediaTabGadgets = "Icon_Pedia_Tab_Gadgets";
        public const string PediaTabInfo = "Icon_Pedia_Tab_Info";
        public const string PediaTabMarket = "Icon_Pedia_Tab_Market";
        public const string PediaTabMap = "Icon_Pedia_Tab_Map";
        public const string PediaTabContacts = "Icon_Pedia_Tab_Contacts"; // Contacts tab (later)
        public const string PediaTabAchievements = "Icon_Pedia_Tab_Achievements";
        public const string PediaHintContains = "Icon_Pedia_Hint_Contains"; // filter click hints
        public const string PediaHintIncludes = "Icon_Pedia_Hint_Includes";
        public const string PediaHintExclude = "Icon_Pedia_Hint_Exclude";
        public const string PediaHintAdd = "Icon_Pedia_Hint_AddSelected";
        // Prefix + filter icon name. Optional art (check HasBundled; the Pedia falls back to a game icon).
        public const string PediaFilterPrefix = "Icon_Pedia_Filter_";
        public const string SaveDays = "Icon_Save_Days";
        public const string SaveMoney = "Icon_Save_Money";
        public const string SaveRanch = "Icon_Save_Ranch";
        public const string SaveSlimes = "Icon_Save_Slimes";
        public const string SaveZones = "Icon_Save_Zones";
        public const string SaveDiscoveries = "Icon_Save_Discoveries";
        public const string SavePlayed = "Icon_Save_Played";   // play time
        public const string SaveCreated = "Icon_Save_Created"; // creation date
        public const string ModeAdventure = "Icon_Mode_Adventure";
        public const string ModeCasual = "Icon_Mode_Casual";
        public const string ModeRush = "Icon_Mode_Rush";
        // Greyscale mouse, brightened at load (tinted, its mid greys made the pink mauve); the Mouse* overlays sit on it.
        public const string MouseBase = "UI_Mouse_Base";

        // ---- Overlays ----------------------------------------------------------------------------------------------
        // Boom's cracks (SR1's crack mask as white + alpha), tinted, over any image.
        public const string BoomCracks = "UI_Overlay_BoomCracks";
        public const string MouseLeft = "UI_Mouse_LeftClick";
        public const string MouseRight = "UI_Mouse_RightClick";
        public const string MouseMiddle = "UI_Mouse_MiddleClick";
        public const string MouseScrollUp = "UI_Mouse_ScrollUp";
        public const string MouseScrollDown = "UI_Mouse_ScrollDown";
        public const string MouseScrollWheel = "UI_Mouse_ScrollWheel"; // not used yet (Mistress: keep)
        public const string MouseBack = "UI_Mouse_Back";
        public const string MouseForward = "UI_Mouse_Forward";

        // ---- Backgrounds and titles --------------------------------------------------------------------------------
        public const string TitleSlimecow = "UI_Title_Slimecow"; // was TitleLogo; 2000 wide, picked by the Title setting
        public const string TitleReslimed = "UI_Title_Reslimed";
        public const string BgHomeDawn = "UI_BG_HomeDawn";       // 1280×720, LoadUncached
        public const string BgHomeDay = "UI_BG_HomeDay";
        public const string BgHomeDusk = "UI_BG_HomeDusk";
        public const string BgHomeNight = "UI_BG_HomeNight";

        // ---- Cutting values ----------------------------------------------------------------------------------------
        private static readonly Vector4 CornerBorder = new Vector4(28, 28, 28, 28); // window / panel / slot
        private static readonly Vector4 CapsuleBorder = new Vector4(115, 121, 115, 90);
        private static readonly Vector4 ScrollBorder = new Vector4(39, 39, 39, 39);
        private static readonly Vector4 KeycapBorder = new Vector4(16, 16, 16, 16);
        private static readonly Vector4 BubbleBorder = new Vector4(32, 32, 32, 32); // 128×64 pills: 32 px round ends
        private static readonly Vector4 BoxyBorder = new Vector4(20, 32, 20, 20);   // 123×143, ~10 px corners, lip below
        private const float HalfSize = 0.5f; // art re-saved at 50 %, borders still in the original art's pixels
        // Mouse layers (424², Mistress's art): all cropped to the same area (every layer's visible pixels: x 20–339,
        // rows 46–423 from the bottom, +1 px) so the mouse fills more and the layers still line up.
        private static readonly Rect MouseCrop = new Rect(19, 45, 322, 379);

        // ---- Entry lines (go into UISpriteLibrary.BuildEntries) ----------------------------------------------------
        private static void Entries(System.Collections.Generic.Dictionary<string, UISpriteEntry> d)
        {
            Block(d, Window, CornerBorder, "window_layer00", HalfSize);
            Block(d, Panel, CornerBorder, "window_layer01", HalfSize);
            Block(d, Slot, CornerBorder, "window_layer02", HalfSize);
            Block(d, Capsule, CapsuleBorder, "button_capsule");
            Block(d, Keycap, KeycapBorder, "ammo_key");
            Block(d, ScrollTrack, ScrollBorder, "scroll_back");
            Block(d, ScrollHandle, ScrollBorder, "scroll_slider");
            Block(d, FrameBoxy, BoxyBorder);
            Block(d, FrameBoxyGlow, BoxyBorder);
            Block(d, Bubble, BubbleBorder, process: UISpriteProcess.Mask);
            Block(d, BubbleFrame, BubbleBorder, process: UISpriteProcess.Mask);
            Shade(d, BubbleShade, Bubble);
            Shade(d, BubbleShadeHover, BubbleHoverFile);
            Shade(d, BubbleShadePress, BubblePressFile);

            Icon(d, Checkmark, gameName: "Checkmark");       // 128², already trimmed
            Icon(d, DropdownArrow, gameName: "DropdownArrow");
            Icon(d, EnableSlime, new Rect(16, 14, 97, 93));  // 128², visible x 17–111, rows 15–105 from the bottom (+1 px)
            Icon(d, RevertSlime, new Rect(7, 16, 107, 100)); // 128², visible x 8–112, rows 17–114 from the bottom (+1 px)
            Icon(d, RevertArrow);
            Icon(d, LanguageIcon);
            Icon(d, PediaTabCodex); Icon(d, PediaTabGadgets); Icon(d, PediaTabInfo); Icon(d, PediaTabMarket);
            Icon(d, PediaTabMap); Icon(d, PediaTabContacts); Icon(d, PediaTabAchievements);
            Icon(d, PediaHintContains); Icon(d, PediaHintIncludes); Icon(d, PediaHintExclude); Icon(d, PediaHintAdd);
            Icon(d, SaveDays); Icon(d, SaveMoney); Icon(d, SaveRanch); Icon(d, SaveSlimes);
            Icon(d, SaveZones); Icon(d, SaveDiscoveries); Icon(d, SavePlayed); Icon(d, SaveCreated);
            Icon(d, ModeAdventure); Icon(d, ModeCasual); Icon(d, ModeRush);
            d[MouseBase] = new UISpriteEntry(UISpriteCategory.Icon, crop: MouseCrop, process: UISpriteProcess.Brighten);

            Overlay(d, BoomCracks);
            Overlay(d, MouseLeft, MouseCrop); Overlay(d, MouseRight, MouseCrop); Overlay(d, MouseMiddle, MouseCrop);
            Overlay(d, MouseScrollUp, MouseCrop); Overlay(d, MouseScrollDown, MouseCrop);
            Overlay(d, MouseScrollWheel, MouseCrop); Overlay(d, MouseBack, MouseCrop); Overlay(d, MouseForward, MouseCrop);

            Background(d, TitleSlimecow); Background(d, TitleReslimed);
            Background(d, BgHomeDawn); Background(d, BgHomeDay); Background(d, BgHomeDusk); Background(d, BgHomeNight);
        }

        // ---- Add-helpers (go back into UISpriteLibrary with the first entries) -------------------------------------
        private static void Block(System.Collections.Generic.Dictionary<string, UISpriteEntry> d, string name, Vector4 border,
                                  string gameName = null, float artScale = 1f, UISpriteProcess process = UISpriteProcess.None) =>
            d[name] = new UISpriteEntry(UISpriteCategory.Block, border, gameName: gameName, process: process, artScale: artScale);

        private static void Icon(System.Collections.Generic.Dictionary<string, UISpriteEntry> d, string name,
                                 Rect crop = default, string gameName = null) =>
            d[name] = new UISpriteEntry(UISpriteCategory.Icon, crop: crop, gameName: gameName);

        private static void Overlay(System.Collections.Generic.Dictionary<string, UISpriteEntry> d, string name, Rect crop = default) =>
            d[name] = new UISpriteEntry(UISpriteCategory.Overlay, crop: crop);

        private static void Background(System.Collections.Generic.Dictionary<string, UISpriteEntry> d, string name) =>
            d[name] = new UISpriteEntry(UISpriteCategory.Background);

        // With the bubble: a shading layer read from another PNG, relative to the normal bubble's body grey.
        private static void Shade(System.Collections.Generic.Dictionary<string, UISpriteEntry> d, string name, string source) =>
            d[name] = new UISpriteEntry(UISpriteCategory.Block, BubbleBorder, source: source,
                                        process: UISpriteProcess.Shade, shadeReference: Bubble);
    }
}
