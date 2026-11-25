using System;

namespace SlimecowCore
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
            try { text = bundle.Xlate(key); }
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

        /// <summary>Like <see cref="Get(string, string)"/>, without vanilla's trailing ":" (our rows have none).</summary>
        public static string Label(string key, string fallback)
        {
            string text = Get(key, fallback);
            return text != null ? text.Trim().TrimEnd(':').TrimEnd() : null;
        }
    }
}
