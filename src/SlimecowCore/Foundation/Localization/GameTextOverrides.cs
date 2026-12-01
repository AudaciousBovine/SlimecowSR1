using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Slimecow.Core.Foundation
{
    // [CHANGED] 2026-12-01: new (Mistress: Localization slice 5, our files can change the game's own text too: dialogue,
    // mail, Slimepedia, menus). Entries "game.<bundle>.<key>" of the current language (players' files, then add-on mods;
    // LanguageLibrary) are written into the game's loaded bundle (MessageBundle → ResourceBundle.dict). The game's own text
    // is remembered, so an override removed from a file is undone on the next reload. The game's text components already
    // on screen read their text before our bundles listener runs, so the active ones are refreshed once afterwards.
    // Not SRML's TranslationPatcher: it has no language (a text there replaces the game's in every language).
    // [SOURCE] Reflection on Assembly-CSharp (MessageBundle.bundle, ResourceBundle.dict / GetKeys, XlateText.UpdateText)
    //          and SRML.dll (TranslationPatcher: its bundle list, no language parameter).
    // [PERFORMANCE] Per language switch / bundle reload / Reload: one pass over the current texts (only "game." keys do
    //               work), one dictionary write each, one FindObjectsOfType<XlateText> for the refresh. Nothing per frame.

    /// <summary>Applies our "game.&lt;bundle&gt;.&lt;key&gt;" texts to the game's own text bundles.</summary>
    internal static class GameTextOverrides
    {
        /// <summary>The key start that marks a game text: "game.&lt;bundle&gt;.&lt;the game's key&gt;".</summary>
        internal const string Prefix = "game.";

        /// <summary>The game's text bundles (the same list SRML's TranslationPatcher knows).</summary>
        internal static readonly string[] Bundles = { "ui", "pedia", "actor", "mail", "achieve", "tutorial", "exchange", "global" };

        // The game's own texts we replaced, per loaded bundle (null = the key didn't exist): restored before re-applying.
        private static readonly Dictionary<ResourceBundle, Dictionary<string, string>> Originals =
            new Dictionary<ResourceBundle, Dictionary<string, string>>();
        private static readonly HashSet<string> Reported = new HashSet<string>();

        /// <summary>
        /// Undoes earlier overrides, then writes every "game." entry of <paramref name="texts"/> into its bundle of
        /// <paramref name="director"/>, and refreshes the game's texts on screen. Never throws (logged).
        /// </summary>
        internal static void Apply(MessageDirector director, IDictionary<string, string> texts)
        {
            if (director == null) return;
            try
            {
                Restore();
                int applied = 0;
                foreach (var pair in texts)
                    if (pair.Key.StartsWith(Prefix, StringComparison.Ordinal) && Write(director, pair.Key, pair.Value)) applied++;
                if (applied > 0 || Originals.Count > 0) RefreshOnScreen();
                if (applied > 0) Main.Log.Debug($"GameTextOverrides: {applied} game texts replaced.");
            }
            catch (Exception e) { Main.Log.Error("GameTextOverrides: applying failed: " + e); }
        }

        // Puts back what the game had (harmless for a bundle the game has since reloaded: nothing reads that copy).
        private static void Restore()
        {
            foreach (var bundle in Originals)
                foreach (var pair in bundle.Value)
                {
                    if (pair.Value == null) bundle.Key.dict.Remove(pair.Key);
                    else bundle.Key.dict[pair.Key] = pair.Value;
                }
            Originals.Clear();
        }

        // "game.mail.m.title.intro" → bundle "mail", key "m.title.intro".
        private static bool Write(MessageDirector director, string fullKey, string text)
        {
            int dot = fullKey.IndexOf('.', Prefix.Length);
            if (dot < 0 || dot == fullKey.Length - 1) { ReportOnce(fullKey, $"GameTextOverrides: '{fullKey}' has no game key; skipped."); return false; }
            string bundleName = fullKey.Substring(Prefix.Length, dot - Prefix.Length);
            string key = fullKey.Substring(dot + 1);
            var resources = BundleTexts(director, bundleName);
            if (resources == null) { ReportOnce(fullKey, $"GameTextOverrides: the game has no '{bundleName}' texts ('{fullKey}' skipped)."); return false; }

            if (!Originals.TryGetValue(resources, out var originals)) Originals[resources] = originals = new Dictionary<string, string>();
            if (!originals.ContainsKey(key)) originals[key] = resources.dict.TryGetValue(key, out var before) ? before : null;
            resources.dict[key] = text;
            return true;
        }

        private static ResourceBundle BundleTexts(MessageDirector director, string bundleName)
        {
            try
            {
                var bundle = director.GetBundle(bundleName);
                return bundle != null ? bundle.bundle : null;
            }
            catch (Exception) { return null; }
        }

        // The game's text components already showing read their text before us: ask the active ones to read again.
        private static void RefreshOnScreen()
        {
            foreach (var text in UnityEngine.Object.FindObjectsOfType<XlateText>())
            {
                try { text.UpdateText(); }
                catch (Exception e) { ReportOnce("refresh", "GameTextOverrides: refreshing a game text failed: " + e.Message); }
            }
        }

        private static void ReportOnce(string key, string message)
        {
            if (Reported.Add(key)) Main.Log.Debug(message);
        }

        // ---- Export ---------------------------------------------------------------------------------------------------

        /// <summary>
        /// Writes the game's texts in the current language, one file per bundle, as <c>&lt;directory&gt;/game/&lt;bundle&gt;.json</c>
        /// with our keys ("game.&lt;bundle&gt;.&lt;key&gt;", sorted), ready to copy into a language folder and edit. Our own
        /// overrides are undone while reading, so it's the game's text. Returns how many texts were written (logged).
        /// </summary>
        internal static int Export(MessageDirector director, string directory, IDictionary<string, string> texts, out int files)
        {
            files = 0;
            if (director == null) return 0;
            int written = 0;
            Restore(); // the game's own text
            try
            {
                foreach (var name in Bundles)
                {
                    var resources = BundleTexts(director, name);
                    if (resources == null) { Main.Log.Warn($"GameTextOverrides: the game's '{name}' texts weren't found; not exported."); continue; }
                    var keys = new List<string>(resources.dict.Keys);
                    keys.Sort(StringComparer.Ordinal);
                    var json = new JObject();
                    foreach (var key in keys) json[Prefix + name + "." + key] = resources.dict[key];
                    string path = Path.GetFullPath(Path.Combine(Path.Combine(directory, "game"), name + ".json"));
                    if (!JsonFile.WriteAtomic(path, json, Main.Log)) continue;
                    written += keys.Count;
                    files++;
                }
            }
            finally { Apply(director, texts); } // our overrides back
            Main.Log.Info($"Game texts: {written} texts in {files} files written to {Path.GetFullPath(directory)}.");
            return written;
        }
    }
}
