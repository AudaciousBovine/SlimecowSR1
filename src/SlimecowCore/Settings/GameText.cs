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
        public static string Get(string key, string fallback)
        {
            var director = SRSingleton<GameContext>.Instance != null ? SRSingleton<GameContext>.Instance.MessageDirector : null;
            var bundle = director != null ? director.GetBundle(UiBundle) : null;
            if (bundle == null || string.IsNullOrEmpty(key)) return fallback;

            string text;
            try { text = bundle.Xlate(key); }
            catch (Exception) { return fallback; }
            return string.IsNullOrEmpty(text) || text.Contains(key) ? fallback : text;
        }

        /// <summary>Like <see cref="Get"/>, without vanilla's trailing ":" (labels in our rows have none).</summary>
        public static string Label(string key, string fallback)
        {
            string text = Get(key, fallback);
            return text != null ? text.Trim().TrimEnd(':').TrimEnd() : null;
        }
    }
}
