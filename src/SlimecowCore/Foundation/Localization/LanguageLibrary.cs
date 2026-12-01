using System;
using System.Collections.Generic;

namespace Slimecow.Core.Foundation
{
    // [CHANGED] 2026-11-30: new (Mistress: Localization, docs/plan.md → "Localization"). Our own text by key, in the
    // game's current language. The language follows the game's MessageDirector and switches live (LanguageChanged).
    // [CHANGED] 2026-12-01 (Mistress, option B): the English lives in code next to its key (LanguageEntry, declared in
    // one class per module and area, e.g. Lang/CoreUITexts; settings build theirs). No embedded English file any more:
    // the English files are a template exported from code (ExportTemplate).
    // [CHANGED] 2026-12-01 (slice 4): translations from players' drop-in files and add-on mods (Add / AddJson), Reload.
    // [SOURCE] General i18n practice (key → text tables with an English fallback); BaseUI decompile
    //          (MessageDirector.RegisterBundlesListener: called when the language's bundles are (re)loaded).
    // [PERFORMANCE] Declaring a text: one dictionary insert (startup). Value: one dictionary lookup. LanguageChanged only
    //               fires on a language switch; the export only on request. Nothing per frame.

    /// <summary>Our own text (not the game's), declared with its English and shown in the current language.</summary>
    public static class LanguageLibrary
    {
        /// <summary>The language code of the built-in (English) texts.</summary>
        public const string English = "en";

        private static readonly Dictionary<string, LanguageEntry> Entries = new Dictionary<string, LanguageEntry>();
        private static readonly List<LanguageEntry> InOrder = new List<LanguageEntry>(); // declaration order (export)
        private static readonly Dictionary<string, string> CurrentTexts = new Dictionary<string, string>(); // the language's translations
        private static readonly HashSet<string> Reported = new HashSet<string>();
        private static bool _following;

        /// <summary>The current language's two-letter code (e.g. "en", "de"). English until the game's language is known.</summary>
        public static string Language { get; private set; } = English;

        /// <summary>Every declared text, in declaration order.</summary>
        public static IReadOnlyList<LanguageEntry> All => InOrder;

        /// <summary>
        /// Raised after the language changed (texts on screen refresh, e.g. <c>UILanguageText</c>). Exceptions in
        /// handlers are logged, never thrown.
        /// </summary>
        public static event Action LanguageChanged;

        /// <summary>
        /// Declares a text: its <paramref name="key"/> (module.area.…, e.g. "core.ui.pause.quit_to_menu") and its English.
        /// A key declared twice keeps its first English (logged) and returns that entry.
        /// </summary>
        public static LanguageEntry Text(string key, string english)
        {
            var existing = Find(key);
            if (existing != null)
            {
                Main.Log.Warn($"LanguageLibrary: '{key}' is declared twice; the first English is kept.");
                return existing;
            }
            return Add(key, english);
        }

        /// <summary>
        /// Like <see cref="Text"/>, but a key that already exists is simply returned (no warning): for texts built from
        /// data, e.g. a setting's label or a subtab name used by several settings.
        /// </summary>
        internal static LanguageEntry Ensure(string key, string english) => Find(key) ?? Add(key, english);

        /// <summary>
        /// [CHANGED] 2026-12-01: an English name as one key part: "Other Mods" → "other_mods" (lower case, spaces and
        /// dashes become "_", dots too so the key keeps its parts).
        /// </summary>
        public static string KeyPart(string english) =>
            (english ?? "").Trim().ToLowerInvariant().Replace(' ', '_').Replace('-', '_').Replace('.', '_');

        /// <summary>
        /// The text for an already declared <paramref name="key"/> in the current language. An unknown key returns the
        /// key itself (logged once). Never null.
        /// </summary>
        public static string Get(string key)
        {
            var entry = Find(key);
            if (entry != null) return entry.Value;
            ReportOnce(key, $"LanguageLibrary: no text declared for '{key}'.");
            return key ?? "";
        }

        private static LanguageEntry Find(string key)
        {
            LanguageEntry entry;
            return key != null && Entries.TryGetValue(key, out entry) ? entry : null;
        }

        private static LanguageEntry Add(string key, string english)
        {
            if (string.IsNullOrEmpty(key)) { Main.Log.Warn("LanguageLibrary: a text without a key was ignored."); key = ""; }
            var entry = new LanguageEntry(key, english);
            Entries[key] = entry;
            InOrder.Add(entry);
            return entry;
        }

        // LanguageEntry.Value: the translation, else the English.
        internal static string Translate(LanguageEntry entry)
        {
            string text;
            return CurrentTexts.Count > 0 && CurrentTexts.TryGetValue(entry.Key, out text) ? text : entry.English;
        }

        // LanguageEntry.Format: a broken translation (bad placeholders) falls back to the English.
        internal static string Format(LanguageEntry entry, object[] args)
        {
            string text = entry.Value;
            try { return string.Format(text, args); }
            catch (FormatException) { ReportOnce(entry.Key, $"LanguageLibrary: '{entry.Key}' can't be formatted in '{Language}'; English used."); }
            try { return string.Format(entry.English, args); }
            catch (FormatException) { return entry.English; }
        }

        // Debug only, once per key: a missing or broken text is worth one line, not one per frame or build.
        private static void ReportOnce(string key, string message)
        {
            if (Reported.Add(key ?? "")) Main.Log.Debug(message);
        }

        // ---- Template ----------------------------------------------------------------------------------------------

        /// <summary>
        /// Writes every declared text's English into <paramref name="directory"/>, one file per module and area
        /// (<c>&lt;module&gt;/&lt;area&gt;.json</c>, from the key's first two parts), as the template for translators.
        /// Returns how many texts were written (0 if it failed; logged).
        /// </summary>
        public static int ExportTemplate(string directory) => LanguageFiles.WriteTemplate(directory, InOrder);

        // ---- Translations ([CHANGED] 2026-12-01, slice 4) ------------------------------------------------------------
        // The current language's texts: players' drop-in files first (alphabetical, first wins), then add-on mods' entries
        // for keys the files don't have (Mistress: the player wins). Rebuilt on a language switch, a reload, or an add for
        // the current language.

        private static readonly Dictionary<string, List<Dictionary<string, string>>> AddOns =
            new Dictionary<string, List<Dictionary<string, string>>>(); // language → add-on mods' entries, in add order
        private static string _folder; // SRML/Config/slimecow_core/Lang (players' files: <folder>/<language>/…)
        private static MessageDirector _director; // [CHANGED] 2026-12-01 (slice 5): the game's texts, for "game." keys
        private static bool _loaded;

        /// <summary>
        /// Adds translations from an add-on mod: <paramref name="entries"/> (key → text) for <paramref name="language"/>
        /// (the game's two-letter code, e.g. "de"). A player's file wins over them; between mods, the first to add a key
        /// wins. Call any time (PreLoad or later); the current language updates at once. Null / empty is ignored.
        /// </summary>
        public static void Add(string language, IDictionary<string, string> entries)
        {
            if (string.IsNullOrEmpty(language) || entries == null || entries.Count == 0) return;
            string code = language.ToLowerInvariant();
            if (!AddOns.TryGetValue(code, out var list)) AddOns[code] = list = new List<Dictionary<string, string>>();
            list.Add(new Dictionary<string, string>(entries));
            Main.Log.Debug($"LanguageLibrary: {entries.Count} '{code}' texts added by a mod.");
            if (code == Language && _loaded) Reload();
        }

        /// <summary>
        /// Like <see cref="Add"/>, from a JSON object of "key": "text" (e.g. a mod's own embedded language file). Returns
        /// false (logged) if the JSON can't be read; entries that aren't text are skipped (logged).
        /// </summary>
        public static bool AddJson(string language, string json)
        {
            try
            {
                var entries = new Dictionary<string, string>();
                LanguageFiles.AddEntries(Newtonsoft.Json.Linq.JObject.Parse(json ?? ""), "a mod's " + language + " JSON", entries);
                Add(language, entries);
                return true;
            }
            catch (Exception e)
            {
                Main.Log.Error($"LanguageLibrary: a mod's '{language}' JSON can't be read: {e.Message}");
                return false;
            }
        }

        /// <summary>
        /// [CHANGED] 2026-12-01 (slice 5): writes the game's own texts in the current language to
        /// <c>&lt;directory&gt;/game/&lt;bundle&gt;.json</c> with our keys ("game.&lt;bundle&gt;.&lt;key&gt;"), for translators to
        /// copy and override. Returns how many texts were written (0 if the game's texts aren't available; logged);
        /// <paramref name="files"/> = how many files.
        /// </summary>
        public static int ExportGameTexts(string directory, out int files) =>
            GameTextOverrides.Export(_director, directory, CurrentTexts, out files);

        /// <summary>
        /// Re-reads the current language's texts (players' files, then add-on mods) and refreshes what's on screen. For
        /// translators: changes show without a restart. Returns how many translated texts there are now.
        /// </summary>
        public static int Reload()
        {
            CurrentTexts.Clear();
            int fromFiles = _folder != null ? LanguageFiles.ReadFolder(System.IO.Path.Combine(_folder, Language), CurrentTexts) : 0;
            int fromMods = 0;
            if (AddOns.TryGetValue(Language, out var lists))
                foreach (var entries in lists)
                    foreach (var pair in entries)
                        if (!CurrentTexts.ContainsKey(pair.Key)) { CurrentTexts[pair.Key] = pair.Value; fromMods++; }
            _loaded = true;
            GameTextOverrides.Apply(_director, CurrentTexts); // [CHANGED] 2026-12-01 (slice 5): "game." keys into the game's texts
            Reported.Clear(); // report broken texts of the new set once again
            Main.Log.Debug($"LanguageLibrary: language '{Language}': {fromFiles} texts from files, {fromMods} from mods.");
            RaiseLanguageChanged();
            return CurrentTexts.Count;
        }

        // ---- Following the game's language --------------------------------------------------------------------------

        /// <summary>
        /// Main.Load: follows the game's language from now on (whole session), reading players' files from
        /// <paramref name="folder"/>/&lt;language&gt;/. Safe to call twice.
        /// </summary>
        internal static void FollowGameLanguage(string folder)
        {
            if (_following) return;
            _folder = folder;
            var director = SRSingleton<GameContext>.Instance != null ? SRSingleton<GameContext>.Instance.MessageDirector : null;
            if (director == null) { Main.Log.Warn("LanguageLibrary: the game's MessageDirector wasn't found; staying English."); return; }
            _director = director;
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
                if (code == Language && _loaded)
                {
                    GameTextOverrides.Apply(director, CurrentTexts); // the game reloaded its texts: ours again
                    return;
                }
                Language = code;
                Reload();
            }
            catch (Exception e) { Main.Log.Error("LanguageLibrary: following the game's language failed: " + e); }
        }

        private static void RaiseLanguageChanged()
        {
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
