using System;

namespace Slimecow.Core.Foundation
{
    // The title screen's entrance, in one place (Mistress, 2026-11-26). When the title transition has faded:
    //   0.2 s → Slimecow spawns with a jiggle, +0.4 s → the Slime Rancher logo jiggles,
    //   +0.6 s → Reslimed spawns with a jiggle, +0.4 s → the menu buttons pop in.
    // Each piece only sets itself up; this conductor plays them, each with its start time. No transition up (e.g. it
    // failed): plays at once.
    // [CHANGED] Restructure (2026-11-26): new; replaces the separate Faded handlers in TitleLogo / TitleButtons (they
    // couldn't guarantee an order).
    // [PERFORMANCE] One event subscription, then a few calls. The timing runs in each part's own bounce (only while
    //               it moves); counted in capped frame steps.

    /// <summary>Plays the title screen's entrance after the title transition.</summary>
    internal static class TitleEntrance
    {
        // Start times after the fade (Mistress's waits: 0.2, 0.4, 0.6, 0.4 s).
        private const float SlimecowAt = 0.2f;
        private const float LogoAt = SlimecowAt + 0.4f;
        private const float ReslimedAt = LogoAt + 0.6f;
        private const float ButtonsAt = ReslimedAt + 0.4f;

        /// <summary>Plays the entrance once the title transition has faded (at once if none is up). Call after the parts are set up.</summary>
        internal static void Start()
        {
            if (TitleTransition.Showing) TitleTransition.Faded += OnTransitionFaded; // removed when it fires
            else Play();
        }

        private static void OnTransitionFaded()
        {
            TitleTransition.Faded -= OnTransitionFaded;
            Play();
        }

        private static void Play()
        {
            try
            {
                TitleAddOns.SpawnSlimecow(SlimecowAt);
                TitleLogo.Jiggle(LogoAt);
                TitleAddOns.SpawnReslimed(ReslimedAt);
                TitleButtons.PlayEntrance(ButtonsAt);
                Main.Log.Debug("TitleEntrance: playing.");
            }
            catch (Exception e) { Main.Log.Error("TitleEntrance: playing failed: " + e); }
        }
    }
}
