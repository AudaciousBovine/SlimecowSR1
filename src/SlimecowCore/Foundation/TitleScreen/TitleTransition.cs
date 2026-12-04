using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using Slimecow.Core.UI;

namespace Slimecow.Core.Foundation
{
    // The first thing Core does (Mistress): the moment we're initialized, an identical copy of the game's loading
    // picture covers the menu and the 3D scene, with the game's title canvas (logo) lifted above it, so the logo never
    // moves. The version text on that canvas stays hidden and fades in with the fade. The title pieces set up behind
    // it and call Hide when ready; it holds at least MinSeconds, fades out, puts the title canvas back and raises
    // Faded when the fade is done.
    // Startup only for now (returning to the menu from a save: Mistress decides after seeing it).
    // Order (Mistress, 2026-11-26): show → main menu styled and hidden (TitleButtons) → Hide → fade → Faded → the logo
    // bounces and the buttons pop in.
    // [CHANGED] Restructure (2026-11-25): moved to Foundation/TitleScreen and renamed TitleTransition (was MenuCover);
    // namespace SlimecowCore. The picture comes from UISpriteLibrary (vanilla LoadingImage); crop-to-fill via
    // UIImageFit, full-screen backup colour via UIStretch.
    // [CHANGED] 2026-11-26: hidden by the title pieces (TitleButtons) instead of on the scene load; Faded (fade done)
    // replaces Fading (fade started). The scene-load wait is gone: the menu scene is always loaded at Load.
    // [CHANGED] 2026-11-26 (Mistress, option B): over the menu with the title lifted (the menu's buttons flashed
    // when it was drawn behind them); clicks blocked again while it's up.
    // [SOURCE] UI dump: the game's LoadingUI is an overlay canvas at sorting 999 with a full-screen loading_bg image.
    // [PERFORMANCE] Once per startup: one canvas + one image, one coroutine (hold, then a 0.25 s fade), then
    //               destroyed. The picture is the game's, already in memory. Nothing per frame afterwards.

    /// <summary>Covers the screen with the game's loading picture while Slimecow sets up the title screen.</summary>
    internal static class TitleTransition
    {
        private const string RootName = "Slimecow Title Transition";
        // Above the game's MainMenuUI (0) and its 3D scene; the game's TitleUI (-1, logo + version text) is lifted to
        // LiftedTitleOrder meanwhile. Both well below the game's LoadingUI (999).
        private const int SortingOrder = 1;
        private const int LiftedTitleOrder = SortingOrder + 1;
        private const float MinSeconds = 0.5f;      // Mistress: a short hold, no blink
        internal const float FadeSeconds = 0.25f;   // Mistress
        private const float TimeoutSeconds = 5f;    // hide anyway if nobody calls Hide

        private static Cover _cover;

        /// <summary>
        /// [CHANGED] Raised once the fade has finished (the title screen is fully visible). Subscribers remove
        /// themselves when it fires.
        /// </summary>
        internal static event Action Faded;

        /// <summary>[CHANGED] True while a transition is up (so <see cref="Faded"/> is still to come).</summary>
        internal static bool Showing => _cover != null;

        /// <summary>
        /// Covers the screen now with <paramref name="picture"/> (null = the game's loading picture); it stays until
        /// <see cref="Hide"/> (or the safety timeout). Called by TitleSequence ([CHANGED] at startup and on every return
        /// to the main menu, then with the loading screen's picture).
        /// </summary>
        internal static void Show(Sprite picture = null)
        {
            try
            {
                UILayerStack.CloseAllNow(); // [CHANGED] 2026-12-04 (Mistress): this is a loading screen too: no window stays
                if (_cover != null) UnityEngine.Object.Destroy(_cover.gameObject);
                var root = new GameObject(RootName);
                UnityEngine.Object.DontDestroyOnLoad(root); // made while the menu scene loads: must survive the switch
                var canvas = root.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = SortingOrder;
                // [CHANGED] 2026-11-27: scaled like the game's menus, so the loading screen's parts keep vanilla sizes.
                UILayerCanvas.CopyScaler(VanillaTitle.TitleCanvas(), root.AddComponent<CanvasScaler>());
                root.AddComponent<GraphicRaycaster>(); // swallows clicks meant for the menu below
                // [CHANGED] 2026-11-27: the full loading screen (Mistress: icon, "Loading..." and tip too), not just the
                // picture; it all holds and fades together.
                UILoadingScreen.Add(root.transform, picture).raycastTarget = true;
                _cover = root.AddComponent<Cover>();
                _cover.Begin(VanillaTitle.TitleCanvas(), TitleVersion.Label); // [CHANGED] 2026-11-29: our version line
            }
            catch (Exception e) { Main.Log.Error("TitleTransition: showing failed: " + e); }
        }

        /// <summary>Fades the transition out (after its minimum hold), then raises <see cref="Faded"/>. No-op when none is up.</summary>
        internal static void Hide()
        {
            if (_cover != null) _cover.BeginHide();
        }

        private static void RaiseFaded()
        {
            try { Faded?.Invoke(); }
            catch (Exception e) { Main.Log.Error("TitleTransition: a Faded handler failed: " + e); }
        }

        private sealed class Cover : MonoBehaviour
        {
            private CanvasGroup _group;
            private bool _hiding, _restored;
            private Canvas _title;
            private int _titleOrder;
            private CanvasGroup _versionText;
            private float _versionAlpha;

            // Lifts the title canvas above the cover and hides the version text (either may be null: skipped).
            internal void Begin(Canvas title, GameObject versionText)
            {
                _group = gameObject.AddComponent<CanvasGroup>();
                if (title != null)
                {
                    _title = title;
                    _titleOrder = title.sortingOrder;
                    title.sortingOrder = LiftedTitleOrder;
                }
                else Main.Log.Warn("TitleTransition: the game's title canvas wasn't found; the logo stays under the cover.");
                if (versionText != null)
                {
                    _versionText = versionText.GetComponent<CanvasGroup>();
                    if (_versionText == null) _versionText = versionText.AddComponent<CanvasGroup>();
                    _versionAlpha = _versionText.alpha;
                    _versionText.alpha = 0f;
                }
                StartCoroutine(Timeout());
            }

            internal void BeginHide()
            {
                if (_hiding) return;
                _hiding = true;
                StartCoroutine(FadeOut());
            }

            private IEnumerator Timeout()
            {
                yield return new WaitForSecondsRealtime(TimeoutSeconds);
                if (_hiding) yield break;
                Main.Log.Warn("TitleTransition: nobody hid the transition in time; hiding now.");
                BeginHide();
            }

            // The hold and the fade count capped frame steps (UIMotion.FrameStep): the game draws no frames for a while
            // after Load, and a clock-time hold ran out unseen (test 2026-11-26). The safety timeout stays on the real
            // clock (it's for hangs).
            private IEnumerator FadeOut()
            {
                float held = 0f;
                while (held < MinSeconds)
                {
                    yield return null;
                    held += UIMotion.FrameStep;
                }
                float t = 0f;
                while (t < FadeSeconds)
                {
                    t += UIMotion.FrameStep;
                    float f = Mathf.Clamp01(t / FadeSeconds);
                    _group.alpha = 1f - f;
                    if (_versionText != null) _versionText.alpha = _versionAlpha * f; // fades in as the cover fades out
                    yield return null;
                }
                Restore();
                RaiseFaded();
                Destroy(gameObject);
            }

            // Puts the title canvas's order and the version text back (once; also if destroyed early).
            private void Restore()
            {
                if (_restored) return;
                _restored = true;
                if (_title != null) _title.sortingOrder = _titleOrder;
                if (_versionText != null) _versionText.alpha = _versionAlpha;
            }

            // The one teardown. A replaced cover is destroyed a frame late, so only the current one clears the reference.
            private void OnDestroy()
            {
                Restore();
                if (_cover == this) _cover = null;
            }
        }
    }
}
