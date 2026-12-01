using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json.Linq;

namespace Slimecow.Core.Foundation
{
    // [CHANGED] 2026-11-30: new (Mistress: Localization, docs/plan.md → "Localization"). Language files: flat JSON objects
    // of "key": "text", one per module and area (<module>/<area>.json).
    // [CHANGED] 2026-12-01 (Mistress, option B): writes the English template from the declared texts (the English lives
    // in code now; the embedded en.json is gone). Reading players' drop-in files comes in slice 4.
    // [SOURCE] General i18n practice (flat key → text tables); JsonFile (safe write).
    // [PERFORMANCE] Only on request (the export button). Never per frame.

    /// <summary>Reads and writes language files for <see cref="LanguageLibrary"/>.</summary>
    internal static class LanguageFiles
    {
        private const string Extension = ".json";
        private const string NoArea = "other"; // a key with fewer than two parts

        /// <summary>
        /// Writes <paramref name="entries"/>' English into <paramref name="directory"/>, one file per module and area
        /// (the key's first two parts: "core.ui.pause.x" → core/ui.json), sorted by key (so a screen's texts sit
        /// together). Returns how many texts were written; failures are logged per file.
        /// </summary>
        internal static int WriteTemplate(string directory, IReadOnlyList<LanguageEntry> entries)
        {
            var sorted = new List<LanguageEntry>(entries);
            sorted.Sort((a, b) => string.CompareOrdinal(a.Key, b.Key));
            var files = new Dictionary<string, JObject>(); // relative path → its texts
            foreach (var entry in sorted)
            {
                string path = RelativePath(entry.Key);
                JObject json;
                if (!files.TryGetValue(path, out json)) files[path] = json = new JObject();
                json[entry.Key] = entry.English;
            }

            int written = 0;
            foreach (var pair in files)
            {
                string path = Path.GetFullPath(Path.Combine(directory, pair.Key));
                if (JsonFile.WriteAtomic(path, pair.Value, Main.Log)) written += pair.Value.Count;
            }
            Main.Log.Info($"Language template: {written} texts in {files.Count} files written to {Path.GetFullPath(directory)}.");
            return written;
        }

        // ---- Reading translations ([CHANGED] 2026-12-01, slice 4) -----------------------------------------------------

        /// <summary>
        /// Reads every <c>*.json</c> under <paramref name="languageDirectory"/> (any subfolder) into
        /// <paramref name="into"/>, files in alphabetical order of their path, the first text for a key winning (a later
        /// one is logged in debug). A broken file is logged by name and skipped; entries that aren't text are skipped
        /// (logged). Returns how many texts were added. A missing folder adds nothing.
        /// </summary>
        // [PERFORMANCE] Once per language switch / reload: a directory walk and one parse per file.
        internal static int ReadFolder(string languageDirectory, Dictionary<string, string> into)
        {
            if (!Directory.Exists(languageDirectory)) return 0;
            string[] files;
            try { files = Directory.GetFiles(languageDirectory, "*" + Extension, SearchOption.AllDirectories); }
            catch (System.Exception e) { Main.Log.Error($"LanguageFiles: couldn't list '{languageDirectory}': {e.Message}"); return 0; }
            System.Array.Sort(files, System.StringComparer.OrdinalIgnoreCase);

            int added = 0;
            foreach (var file in files)
            {
                string name = file.Substring(languageDirectory.Length).TrimStart('\\', '/');
                JObject json;
                try { json = JObject.Parse(File.ReadAllText(file)); }
                catch (System.Exception e) { Main.Log.Error($"LanguageFiles: '{name}' can't be read ({e.Message}); skipped."); continue; }
                added += AddEntries(json, name, into);
            }
            return added;
        }

        /// <summary>
        /// Adds a JSON object's "key": "text" entries to <paramref name="into"/> (keys already there are kept; a clash
        /// is logged in debug). <paramref name="source"/> names it in the log. Returns how many were added.
        /// </summary>
        internal static int AddEntries(JObject json, string source, Dictionary<string, string> into)
        {
            int added = 0;
            foreach (var pair in json)
            {
                if (pair.Value == null || pair.Value.Type != JTokenType.String)
                {
                    Main.Log.Warn($"LanguageFiles: '{pair.Key}' in '{source}' isn't text; skipped.");
                    continue;
                }
                if (into.ContainsKey(pair.Key))
                {
                    if (Main.Log.DebugEnabled) Main.Log.Debug($"LanguageFiles: '{pair.Key}' in '{source}' ignored (an earlier file has it).");
                    continue;
                }
                into[pair.Key] = (string)pair.Value;
                added++;
            }
            return added;
        }

        // "core.ui.pause.x" → core\ui.json; "x" → other.json.
        private static string RelativePath(string key)
        {
            var parts = key.Split('.');
            return parts.Length < 3 ? NoArea + Extension : Path.Combine(parts[0], parts[1] + Extension);
        }
    }
}
