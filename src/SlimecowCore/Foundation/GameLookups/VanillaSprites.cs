using UnityEngine;
using UnityEngine.UI;

namespace SlimecowCore
{
    // Finds sprites the game already has. Each lookup uses a game list or template where one exists (no scanning).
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
    }
}
