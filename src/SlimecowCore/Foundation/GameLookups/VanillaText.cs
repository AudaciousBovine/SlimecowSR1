using System;

namespace Slimecow.Core.Foundation
{
    // Looks up the game's own translations (its message bundles), so text that mirrors vanilla shows vanilla's
    // wording in every language. Only for text the game already has; our own strings belong to Features/Localization.
    // [CHANGED] Restructure (2026-11-25): moved to Foundation/GameLookups and renamed VanillaText (was GameText;
    // game lookups are Vanilla-prefixed); namespace SlimecowCore; bundle names are named constants (callers typed
    // them by hand); Format can no longer throw on a broken fallback.
    // [SOURCE] OptionsUI / XlateText decompiles: labels are uiBundle.Xlate(key); keys read with the UI dump.
    // [PERFORMANCE] Two dictionary lookups per call; used when UI builds, never per frame. Not cached on purpose, so
    // a language change shows up straight away.

    /// <summary>The game's translated text.</summary>
    public static class VanillaText
    {
        /// <summary>Menus and options ("l.fov", "b.continue", ...).</summary>
        public const string UiBundle = "ui";
        /// <summary>Slime, item and plort names ("l.pink_slime", ...).</summary>
        public const string ActorBundle = "actor";
        /// <summary>Slimepedia titles and pages.</summary>
        public const string PediaBundle = "pedia";
        /// <summary>Achievement names and descriptions.</summary>
        public const string AchieveBundle = "achieve";

        /// <summary>
        /// The translation of <paramref name="key"/> from the UI bundle in the current language, or
        /// <paramref name="fallback"/> when the game isn't ready yet or the key is unknown.
        /// </summary>
        public static string Get(string key, string fallback) => Get(UiBundle, key, fallback);

        /// <summary>
        /// Like <see cref="Get(string, string)"/> from another of the game's bundles (use the *Bundle constants).
        /// Returns <paramref name="fallback"/> when the bundle or key is unknown.
        /// </summary>
        public static string Get(string bundleName, string key, string fallback)
        {
            var director = SRSingleton<GameContext>.Instance != null ? SRSingleton<GameContext>.Instance.MessageDirector : null;
            var bundle = director != null ? director.GetBundle(bundleName) : null;
            if (bundle == null || string.IsNullOrEmpty(key)) return fallback;

            string text;
            // [CHANGED] 2026-11-30: missing keys are checked first, as the game's LoadingUI does: translating one made
            // the game log "Missing translation message" (e.g. counting loading tips).
            // [SOURCE] LoadingUI decompile (Awake: bundle.Exists before Get).
            try
            {
                if (!bundle.Exists(key)) return fallback;
                text = bundle.Xlate(key);
            }
            catch (Exception) { return fallback; }
            // Unknown keys come back as text containing the key itself, so treat those as missing.
            return string.IsNullOrEmpty(text) || text.Contains(key) ? fallback : text;
        }

        /// <summary>
        /// A translated UI text with {0}-style placeholders filled in (e.g. "m.resolution" -> "1920 x 1080").
        /// Uses <paramref name="fallbackFormat"/> when the key is unknown or the game isn't ready; if even that can't be
        /// formatted, returns it unformatted. Never throws.
        /// </summary>
        public static string Format(string key, string fallbackFormat, params object[] args)
        {
            string format = Get(key, fallbackFormat);
            try { return string.Format(format, args); }
            catch (FormatException) { }
            try { return string.Format(fallbackFormat, args); }
            catch (FormatException) { return fallbackFormat; }
        }

        // [CHANGED] 2026-11-27: the loading screen's texts (UILoadingScreen).
        private const string LoadingTipPrefix = "m.loadingtip.";

        /// <summary>
        /// A random loading-screen tip in the current language ("m.loadingtip.N", as the game's LoadingUI picks one), or
        /// null if the game isn't ready or has none.
        /// </summary>
        // [SOURCE] LoadingUI decompile (Awake): counts m.loadingtip.0.. until one is missing, then picks one at random.
        // [PERFORMANCE] One lookup per tip key (a few dozen) per call; call once per loading screen.
        public static string RandomLoadingTip()
        {
            int count = 0;
            while (Get(LoadingTipPrefix + count, null) != null) count++;
            return count > 0 ? Get(LoadingTipPrefix + UnityEngine.Random.Range(0, count), null) : null;
        }

        /// <summary>
        /// The game loading screen's "Loading..." text setup (its XlateTextEllipsize: bundle, key, dot timing), to read
        /// the key from (never add that component ourselves: see UILoadingScreen). Null if the template isn't there.
        /// </summary>
        public static XlateTextEllipsize LoadingTextSetup()
        {
            var context = SRSingleton<GameContext>.Instance;
            var template = context != null && context.UITemplates != null ? context.UITemplates.loadingUI : null;
            return template != null ? template.GetComponentInChildren<XlateTextEllipsize>(true) : null;
        }

        /// <summary>Like <see cref="Get(string, string)"/>, without vanilla's trailing ":" (our rows have none).</summary>
        public static string Label(string key, string fallback)
        {
            string text = Get(key, fallback);
            return text != null ? text.Trim().TrimEnd(':').TrimEnd() : null;
        }
    }
}
