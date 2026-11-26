using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SlimecowCore
{
    // The first thing Core does (Mistress): the moment we're initialized, an identical copy of the game's loading
    // picture goes behind the game's logo and menu (over the 3D scene); once the main menu scene has loaded it fades
    // out. Startup only for now (returning to the menu from a save: Mistress decides after seeing it).
    // [CHANGED] Restructure (2026-11-25): moved to Foundation/TitleScreen and renamed TitleTransition (was MenuCover);
    // namespace SlimecowCore. Starts from Main.Load and hides itself on the MainMenu scene load (was shown / hidden by
    // the menu buttons). The picture comes from UISpriteLibrary (vanilla LoadingImage); crop-to-fill via UIImageFit,
    // full-screen backup colour via UIStretch. Logo lift / version-text hiding left out for now (Mistress), back
    // with the title pieces. Debug log of the time from show to fade (to check the safety timeout).
    // [SOURCE] UI dump: the game's LoadingUI is an overlay canvas at sorting 999 with a full-screen loading_bg image.
    //          Unity SceneManager.sceneLoaded for "the menu is there" (public event, no patching).
    // [PERFORMANCE] Once per startup: one canvas + one image, one coroutine (timeout, then a 0.25 s fade), then
    //               destroyed. The picture is the game's, already in memory. Nothing per frame afterwards.

    /// <summary>Covers the screen with the game's loading picture while Slimecow sets up the title screen.</summary>
    internal static class TitleTransition
    {
        private const string RootName = "Slimecow Title Transition";
        private const string PictureName = "Picture";
        // [CHANGED] Behind the game's TitleUI (-1, logo + version text) and MainMenuUI (0, buttons), over the 3D menu
        // scene (Mistress, 2026-11-26): the real logo never moves; the buttons may show on top briefly (fine, they're
        // replaced later). Was 1000 (over everything, logo hidden).
        private const int SortingOrder = -2;
        private const float MinSeconds = 0.5f;      // Mistress: no blink on fast loads
        internal const float FadeSeconds = 0.25f;   // Mistress (internal: title pieces can time their intro to it)
        private const float TimeoutSeconds = 5f;    // hide anyway if the main menu never reports in
        private static readonly Color FallbackColor = new Color(0.1f, 0.1f, 0.14f, 1f); // picture not found

        private static Cover _cover;

        /// <summary>Raised when the transition starts fading out (the title screen is about to show).</summary>
        internal static event Action Fading;

        /// <summary>Covers the screen now and fades out once the MainMenu scene has loaded. Called from Main.Load.</summary>
        internal static void ShowUntilMainMenu()
        {
            Show();
            if (_cover == null) return;
            // [CHANGED] Test 2026-11-25: mods load while the MainMenu scene's own load is being reported, so its
            // sceneLoaded had already fired and never reached us (the 5 s timeout hid the cover). If the scene is
            // already loaded, fade now (after the minimum time); otherwise wait for it.
            if (SceneManager.GetSceneByName(VanillaTitle.SceneName).isLoaded)
            {
                Main.Log.Debug("TitleTransition: main menu already loaded.");
                Hide();
                return;
            }
            SceneManager.sceneLoaded += OnSceneLoaded; // removed in Cover.OnDestroy
        }

        /// <summary>Fades the transition out (after its minimum time). No-op when none is up.</summary>
        internal static void Hide()
        {
            if (_cover != null) _cover.BeginHide();
        }

        /// <summary>
        /// Adds a full-screen picture under <paramref name="parent"/>, cropped to fill (null = the game's loading
        /// picture); a plain colour when no picture is found. The static title background will share it (its final
        /// home is decided when that piece comes back).
        /// </summary>
        internal static Image AddPicture(Transform parent, Sprite sprite = null)
        {
            var go = new GameObject(PictureName, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.raycastTarget = false;
            if (sprite == null) sprite = UISpriteLibrary.Get(UISpriteLibrary.LoadingImage);
            if (sprite == null)
            {
                UIStretch.Fill(image.rectTransform);
                image.color = FallbackColor;
                Main.Log.Warn("TitleTransition: loading picture not found; plain colour used.");
                return image;
            }
            image.sprite = sprite;
            UIImageFit.Apply(image, UIImageFitMode.Fill); // Mistress: aspect kept, edges trimmed off 16:9
            return image;
        }

        private static void Show()
        {
            try
            {
                if (_cover != null) UnityEngine.Object.Destroy(_cover.gameObject);
                var root = new GameObject(RootName);
                UnityEngine.Object.DontDestroyOnLoad(root); // made while the menu scene loads: must survive the switch
                var canvas = root.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = SortingOrder; // no raycaster: the menu is above it now, nothing to block
                AddPicture(root.transform);
                _cover = root.AddComponent<Cover>();
                _cover.Begin();
                if (Main.Log.DebugEnabled) Main.Log.Debug($"TitleTransition: shown at frame {Time.frameCount}."); // [TEMPORARY] frame
            }
            catch (Exception e) { Main.Log.Error("TitleTransition: showing failed: " + e); }
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != VanillaTitle.SceneName) return;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Hide();
        }

        private sealed class Cover : MonoBehaviour
        {
            private CanvasGroup _group;
            private float _shownAt;
            private bool _hiding;

            internal void Begin()
            {
                _group = gameObject.AddComponent<CanvasGroup>();
                _shownAt = Time.realtimeSinceStartup;
                StartCoroutine(Timeout());
            }

            internal void BeginHide()
            {
                if (_hiding) return;
                _hiding = true;
                if (Main.Log.DebugEnabled)
                    Main.Log.Debug($"TitleTransition: hiding after {Time.realtimeSinceStartup - _shownAt:0.00} s.");
                StartCoroutine(FadeOut());
            }

            private IEnumerator Timeout()
            {
                yield return new WaitForSecondsRealtime(TimeoutSeconds);
                if (_hiding) yield break;
                Main.Log.Warn("TitleTransition: the main menu didn't report in time; hiding now.");
                BeginHide();
            }

            // [CHANGED] Test 2026-11-26: the game draws no frames for a while after Load, so a clock-time minimum ran out
            // unseen and the fade started on the first drawn frame. The minimum and the fade now count capped frame
            // steps (UIMotion.FrameStep, like the logo's jiggle delay): 0.5 s you can actually see. The safety timeout
            // stays on the real clock (it's for hangs).
            private IEnumerator FadeOut()
            {
                float shown = 0f;
                while (shown < MinSeconds)
                {
                    yield return null;
                    shown += UIMotion.FrameStep;
                }
                // [TEMPORARY] frame numbers to check the startup timing (with UIBounce's jiggle line)
                if (Main.Log.DebugEnabled) Main.Log.Debug($"TitleTransition: fade starts at frame {Time.frameCount}.");
                try { Fading?.Invoke(); }
                catch (Exception e) { Main.Log.Error("TitleTransition: a Fading handler failed: " + e); }
                float t = 0f;
                while (t < FadeSeconds)
                {
                    t += UIMotion.FrameStep;
                    _group.alpha = 1f - Mathf.Clamp01(t / FadeSeconds);
                    yield return null;
                }
                Destroy(gameObject);
            }

            // The one teardown: unsubscribes whatever way the cover ends (fade, timeout). A replaced cover is destroyed
            // a frame late, so only the current one may unsubscribe (else it would drop its successor's subscription).
            private void OnDestroy()
            {
                if (_cover != this) return;
                SceneManager.sceneLoaded -= OnSceneLoaded;
                _cover = null;
            }
        }
    }
}
