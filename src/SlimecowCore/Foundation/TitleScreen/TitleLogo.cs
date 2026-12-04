using UnityEngine.UI;
using Slimecow.Core.Audio;
using Slimecow.Core.UI;

namespace Slimecow.Core.Foundation
{
    // The game's own logo stays (Mistress); we only make it react: a bounce on hover and press, and one wobble in the
    // title entrance (TitleEntrance plays it). Its feel is shared with the title add-ons (ApplyFeel).
    // To get pointer events the logo becomes a raycast target, and its canvas gets a GraphicRaycaster if it has none.
    // The menu buttons' canvas (MainMenuUI, 0) is above TitleUI (-1), so the buttons still get their clicks first.
    // [CHANGED] Restructure (2026-11-26): new (Mistress). The start wobble is played by TitleEntrance now (was its own
    // Faded handler); the feel is shared with TitleAddOns.
    // [SOURCE] Unity UI: Graphic.raycastTarget + GraphicRaycaster deliver pointer events to plain images.
    // [PERFORMANCE] Set up once per startup. The raycaster checks TitleUI's few images while the menu is up (tiny);
    //               the bounce only runs while it moves.

    /// <summary>Makes the game's title logo react to the mouse; owns the title parts' shared feel.</summary>
    internal static class TitleLogo
    {
        // The title's feel (Mistress, 2026-11-26, tested): shrinks instead of grows (never reaches the menu), more
        // wobbles, and a slime squash-and-stretch. Shared by the logo and the add-ons.
        private const float HoverScale = 0.97f;
        private const float PressScale = 0.94f;
        private const float Damping = 8f;   // default 18; critical ~36
        private const float Wobble = 0.05f; // ~2–3 % height / width swing at the spring's fastest
        /// <summary>The entrance wobble (Mistress: squash first). A push of 0.8 / s ≈ a 4 % dip and squash.</summary>
        internal const float StartJiggle = 0.8f;

        private static UIBounce _bounce;

        /// <summary>Adds hover / press bounce to the game's logo. Logs and does nothing if the logo isn't found.</summary>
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
                ApplyFeel(_bounce);
                SoundEffectTrigger.AddTo(logo.gameObject, click: SoundEffectLibrary.TitleLogoClick); // [CHANGED] 2026-12-03 (Mistress)
                Main.Log.Debug("TitleLogo: bounce added.");
            }
            catch (System.Exception e) { Main.Log.Error("TitleLogo: setup failed: " + e); }
        }

        /// <summary>[CHANGED] Gives a title part's bounce the title's feel (hover / press sizes, damping, wobble).</summary>
        internal static void ApplyFeel(UIBounce bounce)
        {
            if (bounce == null) return;
            bounce.HoverScale = HoverScale;
            bounce.PressScale = PressScale;
            bounce.Damping = Damping;
            bounce.Wobble = Wobble;
        }

        /// <summary>[CHANGED] The logo's entrance wobble after <paramref name="delay"/> seconds. No-op if it isn't set up.</summary>
        internal static void Jiggle(float delay)
        {
            if (_bounce != null) _bounce.Jiggle(StartJiggle, delay); // Unity null: gone if the menu was unloaded
        }
    }
}
