using UnityEngine.UI;

namespace SlimecowCore
{
    // The game's own logo stays (Mistress); we only make it react: a bounce on hover and press, and one wobble when
    // the title transition has faded.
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

        private static UIBounce _bounce;

        /// <summary>
        /// Adds hover / press bounce to the game's logo; it wobbles once when the title transition has faded (at once
        /// if none is up). Logs and does nothing if the logo isn't found.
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
                _bounce = UIBounce.AddTo(logo.gameObject);
                _bounce.HoverScale = HoverScale;
                _bounce.PressScale = PressScale;
                _bounce.Damping = Damping;
                _bounce.Wobble = Wobble;
                // [CHANGED] Mistress's order (2026-11-26): the logo bounces once the background has faded, with the
                // buttons' entrance (was 0.2 s after Load).
                if (TitleTransition.Showing) TitleTransition.Faded += OnTransitionFaded; // removed when it fires
                else _bounce.Jiggle(StartJiggle);
                Main.Log.Debug("TitleLogo: bounce added.");
            }
            catch (System.Exception e) { Main.Log.Error("TitleLogo: setup failed: " + e); }
        }

        private static void OnTransitionFaded()
        {
            TitleTransition.Faded -= OnTransitionFaded;
            if (_bounce != null) _bounce.Jiggle(StartJiggle); // Unity null: gone if the menu was unloaded
        }
    }
}
