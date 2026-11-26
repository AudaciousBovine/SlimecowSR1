using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace SlimecowCore.UI
{
    // [CHANGED] Main menu loading cover (Mistress): the game's loading image covers the screen from the moment the
    // MainMenu scene loads until our menu changes are in, then fades out. Only for the main menu, not game loads.
    // - The logo is the menu's real TitleUI canvas, lifted above the cover meanwhile, so it can't jump when the cover
    //   goes. The version text on that canvas is kept invisible and fades in with the menu (it is moved by then).
    // - Shown at least MinSeconds so it doesn't blink on fast loads; a safety timeout hides it if nobody does.
    // [SOURCE] UI dump: LoadingUI(Clone) is an overlay canvas at sorting 999 with a full-screen "Background" image
    //          (sprite loading_bg), made from GameContext.UITemplates.loadingUI. AutoSaveDirector closes it in its own
    //          sceneLoaded handler on return to the menu, so a cover made in ours follows it without a gap.
    // [PERFORMANCE] Per main-menu load: one canvas + one image, one coroutine (wait, 0.25 s fade), then destroyed.
    //               The texture is already in memory (the template references it). Nothing per frame afterwards.

    /// <summary>Covers the main menu with the loading image while Slimecow changes it.</summary>
    internal static class MenuCover
    {
        private const string RootName = "Slimecow Menu Cover";
        private const string BackgroundName = "Background"; // child of the LoadingUI template (UI dump)
        private const int SortingOrder = 1000;              // above the game's LoadingUI (999) and LanguageCorner (500)
        private const float MinSeconds = 0.5f;              // Mistress
        internal const float FadeSeconds = 0.25f;           // Mistress (internal: the menu intro waits for the fade)
        private const float TimeoutSeconds = 5f;            // hide anyway if Hide is never called
        private static readonly Color FallbackColor = new Color(0.1f, 0.1f, 0.14f, 1f); // template missing

        private static Cover _cover;

        /// <summary>[CHANGED] Raised when the cover starts fading out (the menu is about to show).</summary>
        internal static event System.Action Fading;

        /// <summary>
        /// Shows the cover. <paramref name="lift"/> (may be null) is drawn above it until it is gone;
        /// <paramref name="hide"/> (may be null, a child of <paramref name="lift"/>) stays invisible until the fade.
        /// </summary>
        internal static void Show(Canvas lift, GameObject hide, Sprite image = null) // [CHANGED] image: null = the game's
        {
            try
            {
                if (_cover != null) Object.Destroy(_cover.gameObject);
                var root = new GameObject(RootName);
                Object.DontDestroyOnLoad(root);
                var canvas = root.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = SortingOrder;
                root.AddComponent<GraphicRaycaster>(); // swallows clicks meant for the menu below
                AddLoadingImage(root.transform, image);
                _cover = root.AddComponent<Cover>();
                _cover.Begin(lift, hide);
            }
            catch (System.Exception e) { Main.Log.Error("MenuCover: showing the cover failed: " + e); }
        }

        /// <summary>Fades the cover out (after its minimum time). No-op when no cover is up.</summary>
        internal static void Hide()
        {
            if (_cover != null) _cover.BeginHide();
        }

        /// <summary>
        /// Adds the game's loading image under <paramref name="parent"/> (a full-screen rect), cropped to fill: aspect
        /// kept, edges trimmed on screens that aren't 16:9 (Mistress). Plain colour when the image isn't found.
        /// Shared by the cover and the static menu background, so both look identical.
        /// </summary>
        internal static Image AddLoadingImage(Transform parent, Sprite sprite = null) // [CHANGED] null = the game's
        {
            var go = new GameObject(BackgroundName, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.raycastTarget = false;
            if (sprite == null) sprite = LoadingSprite();
            if (sprite == null)
            {
                Kit.Kit.Fill(image.rectTransform, 0f, 0f, 0f, 0f);
                image.color = FallbackColor;
                Main.Log.Warn("MenuCover: loading image not found; plain colour used.");
                return image;
            }
            image.sprite = sprite;
            var fitter = go.AddComponent<AspectRatioFitter>(); // [SOURCE] Unity UI: EnvelopeParent = crop to fill
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = sprite.rect.width / sprite.rect.height;
            return image;
        }

        /// <summary>The game's loading image (loading_bg), read from its LoadingUI template. Null if not found.</summary>
        internal static Sprite LoadingSprite()
        {
            var context = SRSingleton<GameContext>.Instance;
            var templates = context != null ? context.UITemplates : null;
            var loading = templates != null ? templates.loadingUI : null;
            var background = loading != null ? loading.transform.Find(BackgroundName) : null;
            var image = background != null ? background.GetComponent<Image>() : null;
            return image != null ? image.sprite : null;
        }

        private sealed class Cover : MonoBehaviour
        {
            private CanvasGroup _group;
            private Canvas _lifted;
            private int _liftedOrder;
            private CanvasGroup _hidden;
            private float _hiddenAlpha;
            private float _shownAt;
            private bool _hiding, _restored;

            internal void Begin(Canvas lift, GameObject hide)
            {
                _group = gameObject.AddComponent<CanvasGroup>();
                _shownAt = Time.realtimeSinceStartup;
                if (lift != null)
                {
                    _lifted = lift;
                    _liftedOrder = lift.sortingOrder;
                    lift.sortingOrder = SortingOrder + 1;
                }
                if (hide != null)
                {
                    _hidden = hide.GetComponent<CanvasGroup>();
                    if (_hidden == null) _hidden = hide.AddComponent<CanvasGroup>();
                    _hiddenAlpha = _hidden.alpha;
                    _hidden.alpha = 0f;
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
                if (!_hiding) Main.Log.Warn("MenuCover: not hidden in time; hiding it now.");
                BeginHide();
            }

            private IEnumerator FadeOut()
            {
                while (Time.realtimeSinceStartup - _shownAt < MinSeconds) yield return null;
                try { Fading?.Invoke(); } // [CHANGED] e.g. the menu buttons' intro starts with the fade
                catch (System.Exception e) { Main.Log.Error("MenuCover: a Fading handler failed: " + e); }
                float t = 0f;
                while (t < FadeSeconds)
                {
                    t += Time.unscaledDeltaTime;
                    float f = Mathf.Clamp01(t / FadeSeconds);
                    _group.alpha = 1f - f;
                    if (_hidden != null) _hidden.alpha = _hiddenAlpha * f;
                    yield return null;
                }
                Destroy(gameObject); // OnDestroy restores
            }

            // Puts the lifted canvas and hidden part back (also when destroyed early).
            private void Restore()
            {
                if (_restored) return;
                _restored = true;
                if (_lifted != null) _lifted.sortingOrder = _liftedOrder;
                if (_hidden != null) _hidden.alpha = _hiddenAlpha;
            }

            private void OnDestroy()
            {
                Restore();
                if (_cover == this) _cover = null;
            }
        }
    }
}
