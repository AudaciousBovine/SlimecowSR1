using System;

namespace SlimecowCore.Settings
{
    // [CHANGED] Looks up the game's own translations (its "ui" message bundle), so settings that mirror vanilla
    // options show vanilla's text in every language. The future Slimecow translation system builds on this.
    // [SOURCE] OptionsUI / XlateText decompiles: labels are uiBundle.Xlate(key); keys read with the UI dump.
    // [PERFORMANCE] A dictionary lookup per call; called when the settings UI builds, never per frame.

    /// <summary>The game's translated UI text.</summary>
    public static class GameText
    {
        private const string UiBundle = "ui";

        /// <summary>
        /// The translation of <paramref name="key"/> in the current language, or <paramref name="fallback"/> when the
        /// game isn't ready yet or the key is unknown.
        /// </summary>
        public static string Get(string key, string fallback) => Get(UiBundle, key, fallback);

        /// <summary>
        /// [CHANGED] Like <see cref="Get(string, string)"/> from another of the game's bundles (e.g. "actor" for item and
        /// slime names, "pedia" for Slimepedia titles).
        /// </summary>
        public static string Get(string bundleName, string key, string fallback)
        {
            var director = SRSingleton<GameContext>.Instance != null ? SRSingleton<GameContext>.Instance.MessageDirector : null;
            var bundle = director != null ? director.GetBundle(bundleName) : null;
            if (bundle == null || string.IsNullOrEmpty(key)) return fallback;

            string text;
            try { text = bundle.Xlate(key); }
            catch (Exception) { return fallback; }
            return string.IsNullOrEmpty(text) || text.Contains(key) ? fallback : text;
        }

        /// <summary>
        /// [CHANGED] A translated text with {0}-style placeholders filled in (e.g. "m.resolution" → "1920 x 1080").
        /// Uses <paramref name="fallbackFormat"/> when the key is unknown or the game isn't ready.
        /// </summary>
        public static string Format(string key, string fallbackFormat, params object[] args)
        {
            string format = Get(key, fallbackFormat);
            try { return string.Format(format, args); }
            catch (FormatException) { return string.Format(fallbackFormat, args); }
        }

        /// <summary>Like <see cref="Get"/>, without vanilla's trailing ":" (labels in our rows have none).</summary>
        public static string Label(string key, string fallback)
        {
            string text = Get(key, fallback);
            return text != null ? text.Trim().TrimEnd(':').TrimEnd() : null;
        }
    }
}
