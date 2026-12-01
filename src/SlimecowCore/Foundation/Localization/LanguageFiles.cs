using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Newtonsoft.Json.Linq;

namespace Slimecow.Core.Foundation
{
    // [CHANGED] 2026-11-30: new (Mistress: Localization, docs/plan.md → "Localization"). Reads language files: flat JSON
    // objects of "key": "text". Embedded files now (each module's Lang/en.json); players' drop-in files come in slice 4.
    // [SOURCE] General i18n practice (flat key → text tables); Newtonsoft JObject as in JsonFile.
    // [PERFORMANCE] One parse per file, once per language (startup / a language switch). Never per frame.

    /// <summary>Reads language files (key → text) for <see cref="LanguageLibrary"/>.</summary>
    internal static class LanguageFiles
    {
        /// <summary>
        /// Reads the embedded language file <paramref name="resource"/> of <paramref name="assembly"/> into
        /// <paramref name="into"/> (keys already there are kept: first one wins). Returns how many entries were added.
        /// Fails soft: a missing or broken file is logged and adds nothing; entries that aren't text are skipped (logged).
        /// </summary>
        internal static int ReadEmbedded(Assembly assembly, string resource, Dictionary<string, string> into)
        {
            try
            {
                using (var stream = assembly.GetManifestResourceStream(resource))
                {
                    if (stream == null) { Main.Log.Warn($"LanguageFiles: '{resource}' isn't embedded in {assembly.GetName().Name}."); return 0; }
                    using (var reader = new StreamReader(stream))
                        return AddEntries(JObject.Parse(reader.ReadToEnd()), resource, into);
                }
            }
            catch (Exception e)
            {
                Main.Log.Error($"LanguageFiles: reading '{resource}' failed: {e.Message}");
                return 0;
            }
        }

        private static int AddEntries(JObject json, string source, Dictionary<string, string> into)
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
                    Main.Log.Warn($"LanguageFiles: '{pair.Key}' in '{source}' is already defined; the first one is kept.");
                    continue;
                }
                into[pair.Key] = (string)pair.Value;
                added++;
            }
            return added;
        }
    }
}
