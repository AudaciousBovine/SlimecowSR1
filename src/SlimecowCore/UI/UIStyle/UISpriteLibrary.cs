using System;
using System.Collections.Generic;
using UnityEngine;
using Slimecow.Core.Foundation;

namespace Slimecow.Core.UI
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
        /// <summary>9-slice border in art pixels (left, bottom, right, top). Vanilla: re-cut with it ([CHANGED]).</summary>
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
        /// <summary>
        /// [CHANGED] 2026-12-02: vanilla by name: the game sprite's name. Every such entry is found in one shared scan
        /// (UISpriteLibrary.ResolveByName). Null for other entries.
        /// </summary>
        public readonly string GameName;

        public UISpriteEntry(UISpriteCategory category, Vector4 border = default, Rect crop = default,
                             Func<Sprite> vanilla = null, string source = null, UISpriteProcess process = UISpriteProcess.None,
                             string shadeReference = null, float artScale = 1f, string gameName = null)
        {
            Category = category; Border = border; Crop = crop; Vanilla = vanilla; Source = source;
            Process = process; ShadeReference = shadeReference; ArtScale = artScale; GameName = gameName;
        }

        /// <summary>True for a vanilla sprite (by name or by its own lookup).</summary>
        public bool IsVanilla => Vanilla != null || GameName != null;
    }

    /// <summary>The sprite library. Use the name constants, never raw strings.</summary>
    public static class UISpriteLibrary
    {
        // ---- Building blocks ---------------------------------------------------------------------------------------
        // [CHANGED] 2026-11-26 (Mistress): window / panel / slot / scroll / capsule are the game's own sprites (loaded on
        // the menu and in game), re-cut with our borders; keycap and the frame buttons are bundled copies (their game
        // sprites belong to one scene). Borders from the old UiSprites table, in the game art's pixels.
        /// <summary>Window body (vanilla window_layer00).</summary>
        public const string Window = "Vanilla Window";
        /// <summary>Panel inside a window (vanilla window_layer01).</summary>
        public const string Panel = "Vanilla Panel";
        /// <summary>Slot / card inside a panel (vanilla window_layer02).</summary>
        public const string Slot = "Vanilla Slot";
        /// <summary>Capsule button (vanilla button_capsule).</summary>
        public const string Capsule = "Vanilla Capsule";
        /// <summary>Scroll bar track (vanilla scroll_back).</summary>
        public const string ScrollTrack = "Vanilla Scroll Track";
        /// <summary>Scroll bar handle (vanilla scroll_slider).</summary>
        public const string ScrollHandle = "Vanilla Scroll Handle";
        /// <summary>Keycap (Mistress's copy of the game's ammo_key, 58×67; not loaded on the menu).</summary>
        public const string Keycap = "UI_Keycap";
        /// <summary>Boxy frame button (copy of rancherselect_button_down at half size, 123×143).</summary>
        public const string FrameButton = "UI_Frame_Button";
        /// <summary>Its glow version (copy of rancherselect_button_over).</summary>
        public const string FrameButtonGlow = "UI_Frame_ButtonGlow";
        private static readonly Vector4 CornerBorder = new Vector4(28, 28, 28, 28); // window / panel / slot
        private static readonly Vector4 CapsuleBorder = new Vector4(115, 121, 115, 90);
        private static readonly Vector4 ScrollBorder = new Vector4(39, 39, 39, 39);
        private static readonly Vector4 KeycapBorder = new Vector4(16, 16, 16, 16);
        private static readonly Vector4 FrameBorder = new Vector4(20, 32, 20, 20); // ~10 px corners, lip below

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
        /// <summary>[CHANGED] Green tick, the checkbox's "on" (Mistress's copy of the game's Checkmark, 2026-11-27).</summary>
        public const string IconCheckmark = "UI_Icon_EnableCheckmark";
        /// <summary>[CHANGED] Arrow into a box: a setting row's reset (Mistress's art, 2026-11-27).</summary>
        public const string IconRevert = "UI_Icon_RevertArrow";
        /// <summary>[CHANGED] 2026-12-04: a pink plus, the Career menu's Create New card (Mistress's art).</summary>
        public const string IconPlusPink = "Icon_UI_PlusPink";
        /// <summary>[CHANGED] 2026-12-01: Beatrix's Career profile icon (Mistress's art, 512²).</summary>
        public const string IconCareerBeatrix = "Icon_Save_Beatrix";

        // ---- Save slot icons ([CHANGED] 2026-12-02, Mistress's picks from the game's art; Exports/Main Menu) ----------
        /// <summary>Game mode Story (the game's tutorial picture tut_explore2).</summary>
        public const string IconGameModeStory = "Vanilla Icon Game Mode Story";
        /// <summary>Game mode Rush (the gold plort).</summary>
        public const string IconGameModeRush = "Vanilla Icon Game Mode Rush";
        /// <summary>Difficulty Casual (iconInstrumentSlimeSing).</summary>
        public const string IconDifficultyCasual = "Vanilla Icon Difficulty Casual";
        /// <summary>Difficulty Adventure (the hunter slime).</summary>
        public const string IconDifficultyAdventure = "Vanilla Icon Difficulty Adventure";
        /// <summary>Gameplay Vanilla (iconGordoPink).</summary>
        public const string IconGameplayVanilla = "Vanilla Icon Gameplay Vanilla";
        /// <summary>Emergency contact 7Zee (iconPartnerPedia).</summary>
        public const string IconContactSevenZee = "Vanilla Icon Contact 7Zee";
        /// <summary>Medical history: Health (the HEALTH_1 upgrade).</summary>
        public const string IconHealth = "Vanilla Icon Health";
        /// <summary>Starting funds (iconNewBuck).</summary>
        public const string IconFunds = "Vanilla Icon Funds";
        /// <summary>Equipment: Slimepedia (the game's tutorial picture tut_pedia2).</summary>
        public const string IconEquipmentSlimepedia = "Vanilla Icon Equipment Slimepedia";
        /// <summary>[CHANGED] 2026-12-03: Equipment: Standard Issue Boots (Mistress's art; was the RUN_EFFICIENCY upgrade).</summary>
        public const string IconEquipmentBoots = "Icon_Gear_Boots";
        /// <summary>[CHANGED] 2026-12-03: Equipment: Vacpack (Mistress's art; the game's icon only exists in game).</summary>
        public const string IconEquipmentVacpack = "Icon_Gear_Vac";

        // ---- Career stats ([CHANGED] 2026-12-03, Mistress's picks; were the Gold / Pink Plort placeholders) -----------
        /// <summary>Career stat: achievements (achieveGold).</summary>
        public const string IconStatAchievements = "Vanilla Icon Stat Achievements";
        /// <summary>Career stat: saves (iconSSBlueprints).</summary>
        public const string IconStatSaves = "Vanilla Icon Stat Saves";

        // ---- Mouse (Mistress's art, 424², 2026-11-29) --------------------------------------------------------------
        // The greyscale base (brightened at load: tinted, its mid greys turned the pink mauve) and one overlay per button,
        // all cropped to the same area (every layer's visible pixels, +1 px) so the mouse fills more and they line up.
        /// <summary>[CHANGED] The mouse (base layer).</summary>
        public const string MouseBase = "UI_Mouse_Base";
        public const string MouseLeft = "UI_Mouse_LeftClick";
        public const string MouseRight = "UI_Mouse_RightClick";
        public const string MouseMiddle = "UI_Mouse_MiddleClick";
        public const string MouseScrollUp = "UI_Mouse_ScrollUp";
        public const string MouseScrollDown = "UI_Mouse_ScrollDown";
        /// <summary>Not used yet (Mistress: keep).</summary>
        public const string MouseScrollWheel = "UI_Mouse_ScrollWheel";
        public const string MouseBack = "UI_Mouse_Back";
        public const string MouseForward = "UI_Mouse_Forward";
        private static readonly Rect MouseCrop = new Rect(19, 45, 322, 379);

        // ---- Overlays ----------------------------------------------------------------------------------------------
        /// <summary>[CHANGED] Boom's cracks (Mistress's art, 512×256, white + alpha; tinted and tiled by its user), 2026-11-29.</summary>
        public const string OverlayBoomCracks = "UI_Overlay_BoomCracks";

        // ---- Backgrounds -------------------------------------------------------------------------------------------
        /// <summary>The game's loading picture (vanilla; the title transition and the static title background).</summary>
        public const string LoadingImage = "Vanilla Loading Image";
        /// <summary>[CHANGED] Title add-ons (Mistress's art, 2026-11-26): the "Slimecow" signature (620×112).</summary>
        public const string TitleSlimecow = "UI_Title_Slimecow";
        /// <summary>[CHANGED] The "Reslimed" header (784×376).</summary>
        public const string TitleReslimed = "UI_Title_Reslimed";
        // [CHANGED] 2026-11-27: Mistress's backgrounds (.jpg, Assets/Backgrounds), loaded with LoadUncached when shown.
        // Picked by UIBackgrounds (time of day / random).
        public const string BgAncientRuins = "UI_BG_AncientRuins";
        /// <summary>Special: promotional art (Mistress), not a zone.</summary>
        public const string BgGadgets = "UI_BG_Gadgets";
        public const string BgGlassDesert = "UI_BG_GlassDesert";
        public const string BgHomeDawn = "UI_BG_HomeDawn";
        public const string BgHomeDay = "UI_BG_HomeDay";
        public const string BgHomeDusk = "UI_BG_HomeDusk";
        public const string BgHomeNight = "UI_BG_HomeNight";
        public const string BgIndigoQuarry = "UI_BG_IndigoQuarry";
        public const string BgMossBlanket = "UI_BG_MossBlanket";
        public const string BgNimbleValley = "UI_BG_NimbleValley";
        public const string BgRanchDream = "UI_BG_RanchDream";
        public const string BgWilds = "UI_BG_Wilds";
        /// <summary>Every bundled background (declared before the entries: they're built from it).</summary>
        internal static readonly string[] Backgrounds =
        {
            BgAncientRuins, BgGadgets, BgGlassDesert, BgHomeDawn, BgHomeDay, BgHomeDusk,
            BgHomeNight, BgIndigoQuarry, BgMossBlanket, BgNimbleValley, BgRanchDream, BgWilds,
        };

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
            Sprite sprite;
            if (entry.GameName != null) sprite = ResolveByName(name);
            else if (entry.Vanilla != null) sprite = UISpriteLoader.Recut(FindVanilla(name, entry.Vanilla), name, entry);
            else sprite = UISpriteLoader.LoadBundled(name, entry);
            if (sprite == null)
            {
                if (!entry.IsVanilla) Missing.Add(name);
                if (!entry.IsVanilla || Warned.Add(name))
                    Main.Log.Warn($"UISpriteLibrary: '{name}' was not found ({(entry.IsVanilla ? "vanilla" : "bundled")}).");
                return null;
            }
            Cache[name] = sprite;
            return sprite;
        }

        // [CHANGED] 2026-12-02 (Mistress: many game icons): every by-name entry not cached yet is looked for in one scan,
        // and those found are cached (re-cut where they have a border). Ones the game hasn't loaded stay out and are
        // looked for again on their next request. Returns the asked-for entry's sprite, or null.
        // [PERFORMANCE] One scan of the loaded sprites for all pending names (was one per name); only our entries kept.
        private static readonly Dictionary<string, Sprite> Wanted = new Dictionary<string, Sprite>(); // reused

        private static Sprite ResolveByName(string name)
        {
            Wanted.Clear();
            foreach (var pair in Entries)
            {
                if (pair.Value.GameName == null) continue;
                if (Cache.TryGetValue(pair.Key, out var have) && have != null) continue;
                Wanted[pair.Value.GameName] = null;
            }
            try { VanillaSprites.ByNames(Wanted); }
            catch (Exception e) { Main.Log.Warn("UISpriteLibrary: the vanilla sprite scan failed: " + e.Message); }
            foreach (var pair in Entries)
            {
                if (pair.Value.GameName == null || pair.Key == name) continue;
                if (Wanted.TryGetValue(pair.Value.GameName, out var found) && found != null)
                    Cache[pair.Key] = UISpriteLoader.Recut(found, pair.Key, pair.Value);
            }
            var entry = Entries[name];
            Wanted.TryGetValue(entry.GameName, out var mine);
            Wanted.Clear(); // never keep game sprites here
            return UISpriteLoader.Recut(mine, name, entry);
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
            if (entry.IsVanilla)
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

        /// <summary>
        /// [CHANGED] 2026-11-27: frees <paramref name="sprite"/> (from <see cref="LoadUncached"/>) when
        /// <paramref name="owner"/> is destroyed, e.g. with the scene it lives in. Null sprite is ignored. Edge case:
        /// Unity skips OnDestroy on objects that were never active, so give it an owner that is shown.
        /// </summary>
        // [PERFORMANCE] One tiny component, nothing per frame.
        public static void FreeWith(GameObject owner, Sprite sprite)
        {
            if (owner == null || sprite == null) return;
            owner.AddComponent<FreeOnDestroy>().Sprite = sprite;
        }

        private sealed class FreeOnDestroy : MonoBehaviour
        {
            internal Sprite Sprite;
            private void OnDestroy() => Free(Sprite);
        }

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
            VanillaBlock(d, Window, CornerBorder, "window_layer00");
            VanillaBlock(d, Panel, CornerBorder, "window_layer01");
            VanillaBlock(d, Slot, CornerBorder, "window_layer02");
            VanillaBlock(d, Capsule, CapsuleBorder, "button_capsule");
            VanillaBlock(d, ScrollTrack, ScrollBorder, "scroll_back");
            VanillaBlock(d, ScrollHandle, ScrollBorder, "scroll_slider");
            Block(d, Keycap, KeycapBorder);
            Block(d, FrameButton, FrameBorder);
            Block(d, FrameButtonGlow, FrameBorder);
            Block(d, Bubble, BubbleBorder, process: UISpriteProcess.Mask);
            Block(d, BubbleFrame, BubbleBorder, process: UISpriteProcess.Mask);
            Shade(d, BubbleShade, Bubble);
            Shade(d, BubbleShadeHover, BubbleHoverFile);
            Shade(d, BubbleShadePress, BubblePressFile);

            d[IconLanguage] = new UISpriteEntry(UISpriteCategory.Icon);
            d[IconDropdownArrow] = new UISpriteEntry(UISpriteCategory.Icon);
            d[IconCheckmark] = new UISpriteEntry(UISpriteCategory.Icon);
            d[IconRevert] = new UISpriteEntry(UISpriteCategory.Icon);
            d[IconCareerBeatrix] = new UISpriteEntry(UISpriteCategory.Icon);
            d[IconPlusPink] = new UISpriteEntry(UISpriteCategory.Icon);
            VanillaIcon(d, IconGameModeStory, "tut_explore2");
            GameItemIcon(d, IconGameModeRush, Identifiable.Id.GOLD_PLORT);
            VanillaIcon(d, IconDifficultyCasual, "iconInstrumentSlimeSing");
            GameItemIcon(d, IconDifficultyAdventure, Identifiable.Id.HUNTER_SLIME);
            VanillaIcon(d, IconGameplayVanilla, "iconGordoPink");
            VanillaIcon(d, IconContactSevenZee, "iconPartnerPedia");
            GameUpgradeIcon(d, IconHealth, PlayerState.Upgrade.HEALTH_1);
            VanillaIcon(d, IconFunds, "iconNewBuck");
            VanillaIcon(d, IconEquipmentSlimepedia, "tut_pedia2");
            d[IconEquipmentBoots] = new UISpriteEntry(UISpriteCategory.Icon);
            VanillaIcon(d, IconStatAchievements, "achieveGold");
            VanillaIcon(d, IconStatSaves, "iconSSBlueprints");
            d[IconEquipmentVacpack] = new UISpriteEntry(UISpriteCategory.Icon);
            d[OverlayBoomCracks] = new UISpriteEntry(UISpriteCategory.Overlay);
            d[MouseBase] = new UISpriteEntry(UISpriteCategory.Icon, crop: MouseCrop, process: UISpriteProcess.Brighten);
            foreach (var overlay in new[] { MouseLeft, MouseRight, MouseMiddle, MouseScrollUp, MouseScrollDown,
                                            MouseScrollWheel, MouseBack, MouseForward })
                d[overlay] = new UISpriteEntry(UISpriteCategory.Overlay, crop: MouseCrop);

            d[LoadingImage] = new UISpriteEntry(UISpriteCategory.Background, vanilla: VanillaSprites.LoadingImage);
            d[TitleSlimecow] = new UISpriteEntry(UISpriteCategory.Background);
            d[TitleReslimed] = new UISpriteEntry(UISpriteCategory.Background);
            foreach (var background in Backgrounds) d[background] = new UISpriteEntry(UISpriteCategory.Background);
            return d;
        }

        private static void Block(Dictionary<string, UISpriteEntry> d, string name, Vector4 border,
                                  float artScale = 1f, UISpriteProcess process = UISpriteProcess.None) =>
            d[name] = new UISpriteEntry(UISpriteCategory.Block, border, process: process, artScale: artScale);

        // [CHANGED] A building block from the game's sprite called gameName (found once by name, re-cut with border).
        private static void VanillaBlock(Dictionary<string, UISpriteEntry> d, string name, Vector4 border, string gameName) =>
            d[name] = new UISpriteEntry(UISpriteCategory.Block, border, gameName: gameName);

        // [CHANGED] 2026-12-02 (Mistress): an icon that is the game's sprite called gameName (Exports → Other: the file
        // name is the sprite name).
        private static void VanillaIcon(Dictionary<string, UISpriteEntry> d, string name, string gameName) =>
            d[name] = new UISpriteEntry(UISpriteCategory.Icon, gameName: gameName);

        // [CHANGED] 2026-12-02 (Mistress): an icon that is the game's icon for a vacpack item (Exports → Identifiable:
        // the file name is the id), read from the game's own list.
        private static void GameItemIcon(Dictionary<string, UISpriteEntry> d, string name, Identifiable.Id id) =>
            d[name] = new UISpriteEntry(UISpriteCategory.Icon, vanilla: () => VanillaSprites.ByIdentifiable(id));

#pragma warning disable IDE0051 // ready for Mistress's icon picks (gadgets, toys); used as entries need them
        // [CHANGED] 2026-12-02 (Mistress): the game's icon for a gadget (Exports → Gadgets: the file name is the id).
        private static void GameGadgetIcon(Dictionary<string, UISpriteEntry> d, string name, Gadget.Id id) =>
            d[name] = new UISpriteEntry(UISpriteCategory.Icon, vanilla: () => VanillaSprites.ByGadget(id));

        // [CHANGED] 2026-12-02 (Mistress): the game's icon for a vacpack upgrade (Exports → Upgrades: the file name is the upgrade).
        private static void GameUpgradeIcon(Dictionary<string, UISpriteEntry> d, string name, PlayerState.Upgrade upgrade) =>
            d[name] = new UISpriteEntry(UISpriteCategory.Icon, vanilla: () => VanillaSprites.ByUpgrade(upgrade));

        // [CHANGED] 2026-12-02 (Mistress): the game's icon for a toy (Exports → Toys: the file name is the id).
        private static void GameToyIcon(Dictionary<string, UISpriteEntry> d, string name, Identifiable.Id id) =>
            d[name] = new UISpriteEntry(UISpriteCategory.Icon, vanilla: () => VanillaSprites.ByToy(id));
#pragma warning restore IDE0051

        // A bubble shading layer read from another PNG, relative to the normal bubble's body grey.
        private static void Shade(Dictionary<string, UISpriteEntry> d, string name, string source) =>
            d[name] = new UISpriteEntry(UISpriteCategory.Block, BubbleBorder, source: source,
                                        process: UISpriteProcess.Shade, shadeReference: Bubble);
    }
}
