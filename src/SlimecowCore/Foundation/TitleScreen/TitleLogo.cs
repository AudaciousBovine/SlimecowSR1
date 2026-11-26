using UnityEngine.UI;

namespace SlimecowCore
{
    // The game's own logo stays (Mistress); we only make it react: a bounce on hover and press, and one wobble just
    // after we initialize.
    // To get pointer events the logo becomes a raycast target, and its canvas gets a GraphicRaycaster if it has none.
    // The menu buttons' canvas (MainMenuUI, 0) is above TitleUI (-1), so the buttons still get their clicks first.
    // [CHANGED] Restructure (2026-11-26): new (Mistress). Later the layered title (plan → front-end polish) brings
    // our own images; until then this edits the game's logo in place.
    // [SOURCE] Unity UI: Graphic.raycastTarget + GraphicRaycaster deliver pointer events to plain images.
    // [PERFORMANCE] Set up once per startup. The raycaster checks TitleUI's couple of images while the menu is up
    //               (tiny); the bounce only runs while it moves.

    /// <summary>Makes the game's title logo react to the mouse and wobble at startup.</summary>
    internal static class TitleLogo
    {
        // The logo's own feel (Mistress, 2026-11-26, tested): shrinks instead of grows (never reaches the menu), more
        // wobbles, and a slime squash-and-stretch.
        private const float HoverScale = 0.97f;
        private const float PressScale = 0.94f;
        private const float Damping = 8f;   // default 18; critical ~36
        private const float Wobble = 0.05f; // ~2–3 % height / width swing at the spring's fastest
        // [CHANGED] Menu-start wobble (Mistress: squash first). A push of 0.8 / s ≈ a 4 % dip and squash. First guess.
        private const float StartJiggle = 0.8f;
        // [CHANGED] A short wait first (Mistress): the game's first frames are still busy finishing the menu load.
        private const float StartJiggleDelay = 0.2f;

        /// <summary>
        /// Adds hover / press bounce to the game's logo and plays one wobble shortly after. Logs and does
        /// nothing if the logo isn't found.
        /// </summary>
        internal static void Apply()
        {
            try
            {
                var logo = VanillaTitle.Logo();
                if (logo == null)
                {
                    Main.Log.Warn("TitleLogo: the game's logo wasn't found; left as is.");
                    return;
                }
                logo.raycastTarget = true;
                var canvas = logo.canvas;
                if (canvas != null && canvas.GetComponent<GraphicRaycaster>() == null)
                    canvas.gameObject.AddComponent<GraphicRaycaster>();
                var bounce = UIBounce.AddTo(logo.gameObject);
                bounce.HoverScale = HoverScale;
                bounce.PressScale = PressScale;
                bounce.Damping = Damping;
                bounce.Wobble = Wobble;
                bounce.Jiggle(StartJiggle, StartJiggleDelay); // [CHANGED] at initialize, after a short delay (Mistress)
                Main.Log.Debug("TitleLogo: bounce added, start jiggle played.");
            }
            catch (System.Exception e) { Main.Log.Error("TitleLogo: setup failed: " + e); }
        }
    }
}
