using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Slimecow.Core.Lang;
using Slimecow.Core.Foundation;

namespace Slimecow.Core.UI
{
    // A loading screen (Mistress, 2026-11-27): the picture, a bouncing slime, "Loading..." with its animated dots and a
    // random tip. Matches the game's own loading screen first (positions / sizes from the loading screen dump); restyled
    // and given more variants (e.g. the New Game ship) later. Built into any parent: the title transition uses it now.
    // It borrows the game's assets instead of copies: the 13 bouncing icons and their "Icon" animation, the translated
    // "Loading..." (its key read from the game's screen; our own dot animation with its timing), and the game's tips. The auto-save note is
    // left out (nothing saves during the title).
    // [CHANGED] 2026-11-27: new; the full-screen picture moved here from TitleTransition.AddPicture.
    // [SOURCE] Loading screen dump 2026-11-27 (UITemplates.loadingUI); LoadingUI decompile (Awake: random tip + icon).
    //          Not a clone of the game's prefab: its LoadingUI script switches other objects off while it's up.
    // [PERFORMANCE] Built once per screen. While shown: the icon's Animator and the dots (one time compare per frame).
    //               Nothing once it's gone.

    /// <summary>Builds loading screens.</summary>
    public static class UILoadingScreen
    {
        // Vanilla layout (reference units, from the dump).
        private static readonly Vector2 IconPosition = new Vector2(95f, -147.5f); // from the top-left corner
        private static readonly Vector2 IconPivot = new Vector2(0.5f, 0.2f);
        private const float IconSize = 100f;
        private static readonly Vector2 LoadingTextPosition = new Vector2(186f, -20f); // its top-left, from the top-left
        private static readonly Vector2 LoadingTextSize = new Vector2(316f, 150f);
        private const float TipCentreHeight = 92f;   // the tip's centre above the bottom edge
        private const float TipSideInset = 100f;     // from each side
        private const float TipHeight = 144f;
        private const float TextSize = 48f;          // both texts; they shrink to fit
        private const float MinTextSize = 18f;
        // [CHANGED] 2026-12-01: the "Loading..." fallback is in CoreUITexts (core.ui.loading.text).
        private const float DefaultDotSeconds = 0.3f; // when the game's own timing can't be read
        private const int MaxDots = 3;
        private static readonly Color FallbackColor = new Color(0.1f, 0.1f, 0.14f, 1f); // picture not found

        /// <summary>
        /// Builds a full loading screen under <paramref name="parent"/> (stretched over it): <paramref name="picture"/>
        /// (null = a random background), a random bouncing icon, "Loading..." and a random tip. Parts the game
        /// can't provide are skipped (logged). Returns the picture image (e.g. to block clicks). Never null.
        /// </summary>
        public static Image Add(Transform parent, Sprite picture = null)
        {
            var image = AddPicture(parent, picture);
            AddIcon(parent);
            AddLoadingText(parent);
            AddTip(parent);
            return image;
        }

        /// <summary>
        /// Adds just the full-screen picture under <paramref name="parent"/>, cropped to fill (null = a random
        /// background, freed with the picture; the game's loading picture if that fails); a plain colour when
        /// no picture is found. Doesn't take clicks. A sprite passed in stays the caller's.
        /// </summary>
        public static Image AddPicture(Transform parent, Sprite sprite = null)
        {
            var image = NewPart(parent, "Picture").gameObject.AddComponent<Image>();
            image.raycastTarget = false;
            if (sprite == null) sprite = RandomPicture(image.gameObject);
            if (sprite == null) sprite = UISpriteLibrary.Get(UISpriteLibrary.LoadingImage);
            if (sprite == null)
            {
                UIStretch.Fill(image.rectTransform);
                image.color = FallbackColor;
                Main.Log.Warn("UILoadingScreen: loading picture not found; plain colour used.");
                return image;
            }
            image.sprite = sprite;
            UIImageFit.Apply(image, UIImageFitMode.Fill); // Mistress: aspect kept, edges trimmed off 16:9
            return image;
        }

        // [CHANGED] 2026-11-27 (Mistress): the default picture is a random background (was Home at the time of day);
        // decoded for this screen and freed when its picture goes. Null if it can't load. Shares the no-repeat memory
        // with the title background, so a loading screen and the menu behind it never show the same picture.
        // [PERFORMANCE] One JPG decode per loading screen (~20–40 ms, while loading anyway); never kept.
        private static Sprite RandomPicture(GameObject owner)
        {
            var sprite = UISpriteLibrary.LoadUncached(UIBackgrounds.Random());
            UISpriteLibrary.FreeWith(owner, sprite);
            return sprite;
        }

        // A random icon from the game's list, bouncing with the game's own animation (unscaled time: also while paused).
        private static void AddIcon(Transform parent)
        {
            var icons = VanillaSprites.LoadingIcons();
            if (icons == null || icons.Length == 0) { Main.Log.Warn("UILoadingScreen: no loading icons; icon left out."); return; }

            var rect = NewPart(parent, "Icon");
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = IconPivot;
            rect.anchoredPosition = IconPosition;
            rect.sizeDelta = new Vector2(IconSize, IconSize);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = icons[Random.Range(0, icons.Length)];
            image.preserveAspect = true;
            image.raycastTarget = false;

            var animation = VanillaSprites.LoadingIconAnimation();
            if (animation == null) return; // still shown, just without the bounce
            var animator = rect.gameObject.AddComponent<Animator>();
            animator.runtimeAnimatorController = animation;
            animator.updateMode = AnimatorUpdateMode.UnscaledTime;
        }

        // "Loading..." in the current language: the game's own key, looked up once.
        // [CHANGED] 2026-11-27: the game's XlateTextEllipsize is NOT used: its InitBundles threw while our screen was up
        // (startup), which broke the game's profile load (Continue gone, loading stuck). Our own dot animation later.
        private static void AddLoadingText(Transform parent)
        {
            var rect = NewPart(parent, "Loading Text");
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = LoadingTextPosition;
            rect.sizeDelta = LoadingTextSize;
            var setup = VanillaText.LoadingTextSetup();
            string text = setup != null && !string.IsNullOrEmpty(setup.key)
                ? VanillaText.Get(string.IsNullOrEmpty(setup.bundlePath) ? VanillaText.UiBundle : setup.bundlePath, setup.key, CoreUITexts.LoadingText.Value)
                : CoreUITexts.LoadingText.Value;
            var label = AddText(rect, text, TextAlignmentOptions.Left);
            // [CHANGED] Mistress, 2026-11-27: the dots animate (our own, with the game's timing).
            float seconds = setup != null && setup.timePerChange > 0f ? setup.timePerChange : DefaultDotSeconds;
            Dots.AddTo(label, seconds);
        }

        private static void AddTip(Transform parent)
        {
            string tip = VanillaText.RandomLoadingTip();
            if (string.IsNullOrEmpty(tip)) return; // no tips (game not ready): nothing to show
            var rect = NewPart(parent, "Tip");
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(0f, TipCentreHeight);
            rect.sizeDelta = new Vector2(-2f * TipSideInset, TipHeight);
            AddText(rect, tip, TextAlignmentOptions.Top).enableWordWrapping = true;
        }

        // White game-font text filling its part, shrinking to fit.
        private static TextMeshProUGUI AddText(RectTransform part, string text, TextAlignmentOptions align)
        {
            var label = UILabel.Add(part, text, TextSize, UILabel.TextOnDark, align);
            UIStretch.Fill(label.rectTransform);
            label.enableAutoSizing = true;
            label.fontSizeMax = TextSize;
            label.fontSizeMin = MinTextSize;
            return label;
        }

        // Cycles "Loading" → "Loading." → "Loading.." → "Loading..." (the text's own trailing dots / ellipsis are
        // stripped first). The four texts are made once, so a change allocates nothing.
        // [PERFORMANCE] Per frame while the loading screen is up: one time compare; a text swap every few tenths of a
        //               second (TMP re-meshes then). Gone with the screen.
        private sealed class Dots : MonoBehaviour
        {
            private TMP_Text _text;
            private string[] _steps;
            private float _seconds, _next;
            private int _step;

            internal static void AddTo(TMP_Text text, float seconds)
            {
                string bare = text.text.TrimEnd('.', '…', ' ');
                var dots = text.gameObject.AddComponent<Dots>();
                dots._text = text;
                dots._seconds = seconds;
                dots._steps = new string[MaxDots + 1];
                for (int i = 0; i <= MaxDots; i++) dots._steps[i] = bare + new string('.', i);
                dots._step = MaxDots; // starts full, as the game's
                text.text = dots._steps[MaxDots];
                dots._next = Time.unscaledTime + seconds;
            }

            private void Update()
            {
                float now = Time.unscaledTime; // also while the game is paused
                if (now < _next) return;
                _next = now + _seconds;
                _step = (_step + 1) % (MaxDots + 1);
                _text.text = _steps[_step];
            }
        }

        // ---- The game's own loading screens ([CHANGED] 2026-11-27, Mistress: Continue / Load show ours too) ---------
        // Our hook component goes on the game's loading screen template once; every loading screen the game makes is a
        // copy of it, so the hook wakes up in each copy, hides the game's picture / icon / texts and builds ours in
        // their place. The game's LoadingUI script stays (its loading logic is untouched); the auto-save note is hidden
        // too (Mistress).
        // [SOURCE] Unity: components on a prefab are copied into each Instantiate (AutoSaveDirector.OpenLoadingUI).
        // [PERFORMANCE] Once per game loading screen; then as for ours (icon animation, dots) while it's up.
        private const string GameBackgroundName = "Background";  // loading screen dump 2026-11-27
        private const string GameLoadingTextName = "LoadingText";
        private const string HolderName = "Slimecow Loading Screen";

        /// <summary>Makes every loading screen the game shows from now on use ours. Call once (Main.Load). Fails soft.</summary>
        public static void HookGameScreens()
        {
            var template = VanillaSprites.LoadingTemplate();
            if (template == null) { Main.Log.Warn("UILoadingScreen: the game's loading screen wasn't found; it stays vanilla."); return; }
            if (template.GetComponent<GameScreenHook>() == null) template.gameObject.AddComponent<GameScreenHook>();
            Main.Log.Debug("UILoadingScreen: hooked the game's loading screen template.");
        }

        private sealed class GameScreenHook : MonoBehaviour
        {
            private void Awake()
            {
                try
                {
                    var ui = GetComponent<LoadingUI>();
                    HideGraphic(transform.Find(GameBackgroundName));
                    HideGraphic(ui != null && ui.bouncySlime != null ? ui.bouncySlime.transform : null);
                    HideGraphic(transform.Find(GameLoadingTextName));
                    HideGraphic(ui != null && ui.tipText != null ? ui.tipText.transform : null);
                    // [CHANGED] Mistress, 2026-11-27: the auto-save note goes too (its shadow, text and cycling icon).
                    HideGraphic(ui != null && ui.autoSavePanel != null ? ui.autoSavePanel.transform : null);

                    UILayerStack.CloseAllNow(); // [CHANGED] 2026-12-04 (Mistress): no window stays open through a load
                    var holder = NewPart(transform, HolderName);
                    UIStretch.Fill(holder);
                    holder.SetSiblingIndex(1); // above the game's (hidden) background
                    Add(holder);
                    Main.Log.Debug("UILoadingScreen: the game's loading screen is showing ours.");
                }
                catch (System.Exception e) { Main.Log.Error("UILoadingScreen: restyling the game's loading screen failed: " + e); }
            }

            // Switches off a part's drawing, its children's too (graphics, animators, the save icon's cycler), but not
            // the objects: the game's LoadingUI switches some of its objects on again by itself, which would bring a
            // hidden object back.
            private static void HideGraphic(Transform part)
            {
                if (part == null) return;
                foreach (var graphic in part.GetComponentsInChildren<Graphic>(true)) graphic.enabled = false;
                foreach (var animator in part.GetComponentsInChildren<Animator>(true)) animator.enabled = false;
                foreach (var cycler in part.GetComponentsInChildren<ImageCycler>(true)) cycler.enabled = false;
            }
        }

        private static RectTransform NewPart(Transform parent, string name)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            return rect;
        }
    }
}
