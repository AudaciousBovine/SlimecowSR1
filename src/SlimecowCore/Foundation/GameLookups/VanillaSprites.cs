using UnityEngine;
using UnityEngine.UI;

namespace Slimecow.Core.Foundation
{
    // Finds sprites the game already has. Each lookup uses a game list or template where one exists; otherwise
    // ByName scans the loaded sprites once ([CHANGED] 2026-11-26, Mistress: window / panel / slot / scroll / capsule
    // come from the game).
    // UISpriteLibrary asks these for its vanilla entries and caches the result; nothing is cached here.
    // [CHANGED] Restructure (2026-11-25): new; LoadingImage comes from MenuCover.LoadingSprite (Mistress: finding game
    // things stays in GameLookups, the library only asks).
    // [SOURCE] UI dump: LoadingUI(Clone) is made from GameContext.UITemplates.loadingUI and has a full-screen
    // "Background" image (sprite loading_bg).
    // [PERFORMANCE] A few field reads and one Transform.Find per call; the library calls it once per sprite.

    /// <summary>The game's own sprites, found through its templates and lists.</summary>
    public static class VanillaSprites
    {
        private const string LoadingBackgroundName = "Background"; // child of the LoadingUI template (UI dump)

        /// <summary>
        /// The game's loading picture (loading_bg), read from its LoadingUI template. Null until GameContext exists
        /// (the main menu scene) or if the template changed.
        /// </summary>
        public static Sprite LoadingImage()
        {
            var context = SRSingleton<GameContext>.Instance;
            var templates = context != null ? context.UITemplates : null;
            var loading = templates != null ? templates.loadingUI : null;
            var background = loading != null ? loading.transform.Find(LoadingBackgroundName) : null;
            var image = background != null ? background.GetComponent<Image>() : null;
            return image != null ? image.sprite : null;
        }

        /// <summary>
        /// [CHANGED] 2026-11-27: the slime / chicken icons the game's loading screen bounces (13; LoadingUI.bouncyIcons).
        /// Null if the template isn't there (before GameContext) or changed.
        /// </summary>
        // [SOURCE] Loading screen dump 2026-11-27: iconSlimeBoom … iconSlimeHunter.
        public static Sprite[] LoadingIcons()
        {
            var ui = LoadingTemplate();
            return ui != null ? ui.bouncyIcons : null;
        }

        /// <summary>
        /// [CHANGED] 2026-11-27: the animation that bounces the loading screen's icon (Animator "Icon", unscaled time).
        /// Null if not found.
        /// </summary>
        public static RuntimeAnimatorController LoadingIconAnimation()
        {
            var ui = LoadingTemplate();
            var animator = ui != null && ui.bouncySlime != null ? ui.bouncySlime.GetComponent<Animator>() : null;
            return animator != null ? animator.runtimeAnimatorController : null;
        }

        /// <summary>
        /// [CHANGED] 2026-11-27: the game's loading screen template (GameContext.UITemplates.loadingUI; every loading
        /// screen the game shows is a copy of it), or null before GameContext. Changes to it apply to every later copy.
        /// </summary>
        internal static LoadingUI LoadingTemplate()
        {
            var context = SRSingleton<GameContext>.Instance;
            var template = context != null && context.UITemplates != null ? context.UITemplates.loadingUI : null;
            return template != null ? template.GetComponent<LoadingUI>() : null;
        }

        /// <summary>
        /// [CHANGED] The picture of the loading screen that is up right now (e.g. while returning to the main menu), or
        /// null if none is up. Later loading screens of ours will show their own picture there too.
        /// </summary>
        // [SOURCE] AutoSaveDirector decompile: OpenLoadingUI instantiates UITemplates.loadingUI into the private field
        //          loadingUI (publicized at build) and destroys it in its own MainMenu sceneLoaded handler.
        public static Sprite ActiveLoadingImage()
        {
            var context = SRSingleton<GameContext>.Instance;
            var director = context != null ? context.AutoSaveDirector : null;
            var loading = director != null ? director.loadingUI : null;
            var background = loading != null ? loading.transform.Find(LoadingBackgroundName) : null;
            var image = background != null ? background.GetComponent<Image>() : null;
            return image != null ? image.sprite : null;
        }

        /// <summary>
        /// [CHANGED] A loaded game sprite by its asset name (e.g. "window_layer00"), or null if the game hasn't loaded
        /// it (some belong to one scene only). One scan of the loaded sprites per call: call once and keep the result
        /// (UISpriteLibrary does). The first match wins (some names exist twice, same art).
        /// </summary>
        // [SOURCE] Probe 2026-11-26 (docs/plan.md → "Sprite library"): ~800–900 sprites, ~0.1 ms per scan.
        // [PERFORMANCE] Nothing is kept here on purpose: holding every sprite in a static would stop Unity from ever
        //               unloading them (UnloadUnusedAssets counts static references).
        public static Sprite ByName(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            foreach (var sprite in Resources.FindObjectsOfTypeAll<Sprite>())
                if (sprite != null && sprite.name == name) return sprite;
            return null;
        }
    }
}
