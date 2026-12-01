using System;
using System.Collections.Generic;
using System.Reflection;

namespace Slimecow.Core.Foundation
{
    // [CHANGED] 2026-11-30: new (Mistress: Localization, docs/plan.md → "Localization"). Our own text by key, in the
    // game's current language: current language → English → the key itself. Each module registers its embedded English
    // file in PreLoad; the language follows the game's MessageDirector and switches live with it (LanguageChanged).
    // Slice 1: English only (translations from drop-in files and add-on mods come in slice 4).
    // [SOURCE] General i18n practice (key → text tables with an English fallback); BaseUI decompile
    //          (MessageDirector.RegisterBundlesListener: called when the language's bundles are (re)loaded).
    // [PERFORMANCE] Files read once per language; Get is one or two dictionary lookups. LanguageChanged only fires on a
    //               language switch. Nothing per frame.

    /// <summary>Our own text (not the game's) by key, in the current language.</summary>
    public static class LanguageLibrary
    {
        /// <summary>The language code of the built-in (English) texts.</summary>
        public const string English = "en";

        private static readonly Dictionary<string, string> EnglishTexts = new Dictionary<string, string>();
        private static readonly Dictionary<string, string> CurrentTexts = new Dictionary<string, string>(); // the language's translations
        private static readonly HashSet<string> ReportedMissing = new HashSet<string>();
        private static bool _following;

        /// <summary>The current language's two-letter code (e.g. "en", "de"). English until the game's language is known.</summary>
        public static string Language { get; private set; } = English;

        /// <summary>
        /// Raised after the language changed (texts on screen refresh, e.g. <c>UILanguageText</c>). Exceptions in
        /// handlers are logged, never thrown.
        /// </summary>
        public static event Action LanguageChanged;

        /// <summary>
        /// Adds a module's built-in English file (embedded <paramref name="resource"/> in <paramref name="assembly"/>).
        /// Call in PreLoad. Keys already registered keep their first text (logged). Fails soft (logged).
        /// </summary>
        public static void Register(Assembly assembly, string resource)
        {
            if (assembly == null || string.IsNullOrEmpty(resource)) return;
            int added = LanguageFiles.ReadEmbedded(assembly, resource, EnglishTexts);
            Main.Log.Debug($"LanguageLibrary: {added} English texts from '{resource}'.");
        }

        /// <summary>
        /// The text for <paramref name="key"/> in the current language, else English, else the key itself (a missing
        /// key is logged once, in debug). Never null.
        /// </summary>
        public static string Get(string key)
        {
            if (string.IsNullOrEmpty(key)) return "";
            string text;
            if (CurrentTexts.TryGetValue(key, out text)) return text;
            if (EnglishTexts.TryGetValue(key, out text)) return text;
            if (ReportedMissing.Add(key)) Main.Log.Debug($"LanguageLibrary: no text for '{key}'.");
            return key;
        }

        /// <summary>
        /// <see cref="Get"/> with <c>{0}</c>-style placeholders filled in from <paramref name="args"/> (translators
        /// may move them). If the text can't be formatted (a broken translation), the English text is used; failing
        /// that, the text as it is. Never throws.
        /// </summary>
        public static string Format(string key, params object[] args)
        {
            string text = Get(key);
            try { return string.Format(text, args); }
            catch (FormatException) { }
            string english;
            if (EnglishTexts.TryGetValue(key ?? "", out english))
            {
                try { return string.Format(english, args); }
                catch (FormatException) { }
            }
            return text;
        }

        /// <summary>Main.Load: follows the game's language from now on (whole session). Safe to call twice.</summary>
        internal static void FollowGameLanguage()
        {
            if (_following) return;
            var director = SRSingleton<GameContext>.Instance != null ? SRSingleton<GameContext>.Instance.MessageDirector : null;
            if (director == null) { Main.Log.Warn("LanguageLibrary: the game's MessageDirector wasn't found; staying English."); return; }
            _following = true;
            director.RegisterBundlesListener(OnBundlesAvailable);
            OnBundlesAvailable(director); // the language may already be loaded
        }

        // The game (re)loaded its texts: the language may have changed. Never throws (CLAUDE.md: a throwing bundle
        // listener broke the game's profile load).
        private static void OnBundlesAvailable(MessageDirector director)
        {
            try
            {
                string code = director != null ? director.GetCulture().TwoLetterISOLanguageName.ToLowerInvariant() : English;
                if (code == Language) return;
                SetLanguage(code);
            }
            catch (Exception e) { Main.Log.Error("LanguageLibrary: following the game's language failed: " + e); }
        }

        private static void SetLanguage(string code)
        {
            Language = code;
            CurrentTexts.Clear(); // [CHANGED] slice 4 fills it from drop-in files and add-on mods
            Main.Log.Debug($"LanguageLibrary: language '{code}' ({CurrentTexts.Count} translated texts).");
            var handlers = LanguageChanged;
            if (handlers == null) return;
            foreach (Action handler in handlers.GetInvocationList())
            {
                try { handler(); }
                catch (Exception e) { Main.Log.Error("LanguageLibrary: a LanguageChanged handler failed: " + e); }
            }
        }
    }
}
