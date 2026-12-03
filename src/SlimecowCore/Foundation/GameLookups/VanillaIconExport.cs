using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Slimecow.Core.Foundation
{
    // [CHANGED] 2026-12-02: new (Mistress: which icons are there to use, so she knows which art to add). A debug export of
    // every sprite the game has loaded, as PNGs in folders by kind:
    //   Identifiable/ (vacpack items: slimes, plorts, food, resources … by game id; the save stickers use these),
    //   Gadgets/, Upgrades/, Toys/ (by id), Other/ (everything else loaded: menu and UI art, by sprite name);
    // plus icons.json (the list as data) and index.html (a gallery to browse). Only what's loaded where it's pressed: on
    // the main menu or in game (the pause menu); the caller picks the folder per place (Exports/Main Menu, Exports/In
    // Game). In game has more (e.g. the Secret Styles: DLC art loads with a save).
    // Game textures aren't readable, so each texture is drawn once into a RenderTexture and its sprites read from there.
    // [SOURCE] LookupDirector's definition dictionaries (by reflection: vacItemDict / gadgetDefinitionDict /
    //          upgradeDefinitionDict / toyDict, each holding its icon), so no GetIcon call logs a missing icon; Unity's
    //          Graphics.Blit + ReadPixels (the usual way to save a non-readable texture).
    // [PERFORMANCE] Debug only, on demand: one blit per texture, one PNG encode per sprite (a few seconds for a few
    //               thousand). Nothing at startup or per frame.

    /// <summary>Exports the game's loaded icons. Call <see cref="Export"/> from a debug button.</summary>
    internal static class VanillaIconExport
    {
        private const string OtherFolder = "Other";

        private struct Job
        {
            public Sprite Sprite;
            public string Folder;
            public string Name;
        }

        /// <summary>
        /// Writes every loaded sprite to <paramref name="folder"/>. An earlier export there is kept and added to (press it
        /// on the main menu and in game to get both); the same name is written again. Returns how many icons were written
        /// now (0: nothing, logged).
        /// </summary>
        public static int Export(string folder)
        {
            var jobs = new List<Job>();
            var seen = new HashSet<Sprite>();
            CollectDefinitions(jobs, seen);
            foreach (var sprite in Resources.FindObjectsOfTypeAll<Sprite>())
                if (sprite != null && seen.Add(sprite)) jobs.Add(new Job { Sprite = sprite, Folder = OtherFolder, Name = sprite.name });
            // One blit per texture: sprites of the same texture (atlas) one after another.
            jobs.Sort((a, b) => a.Sprite.texture.GetInstanceID().CompareTo(b.Sprite.texture.GetInstanceID()));

            Directory.CreateDirectory(folder);
            var list = new JArray();
            var taken = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            Texture2D current = null;
            RenderTexture target = null;
            int failed = 0;
            try
            {
                foreach (var job in jobs)
                {
                    var texture = job.Sprite.texture;
                    if (texture == null) { failed++; continue; }
                    if (texture != current)
                    {
                        if (target != null) RenderTexture.ReleaseTemporary(target);
                        target = RenderTexture.GetTemporary(texture.width, texture.height, 0, RenderTextureFormat.ARGB32);
                        Graphics.Blit(texture, target);
                        current = texture;
                    }
                    string file = Write(folder, job, target, taken);
                    if (file == null) { failed++; continue; }
                    var rect = SpriteRect(job.Sprite);
                    list.Add(new JObject
                    {
                        ["name"] = job.Name, ["folder"] = job.Folder, ["file"] = file,
                        ["width"] = (int)rect.width, ["height"] = (int)rect.height, ["texture"] = texture.name,
                    });
                }
            }
            finally
            {
                if (target != null) RenderTexture.ReleaseTemporary(target);
            }

            int written = list.Count;
            var all = MergeEarlier(folder, list);
            File.WriteAllText(Path.Combine(folder, ListFile), all.ToString());
            File.WriteAllText(Path.Combine(folder, "index.html"), Gallery(all), Encoding.UTF8);
            Main.Log.Info($"VanillaIconExport: {written} icons written to {folder} ({failed} couldn't be read; {all.Count} listed in all).");
            return written;
        }

        private const string ListFile = "icons.json";

        // The earlier export's entries this one didn't write again (their PNGs are still there).
        private static JArray MergeEarlier(string folder, JArray now)
        {
            var files = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var item in now) files.Add((string)item["file"]);
            var all = new JArray(now);
            try
            {
                string path = Path.Combine(folder, ListFile);
                if (!File.Exists(path)) return all;
                foreach (var item in JArray.Parse(File.ReadAllText(path)))
                    if (item is JObject entry && !files.Contains((string)entry["file"] ?? "")
                        && File.Exists(Path.Combine(folder, (string)entry["file"] ?? ""))) all.Add(entry);
            }
            catch (Exception e) { Main.Log.Warn("VanillaIconExport: the earlier icons.json couldn't be read; listing this export only: " + e.Message); }
            return all;
        }

        // The definition lists first, so their sprites are named by game id (and not repeated under Other).
        private static void CollectDefinitions(List<Job> jobs, HashSet<Sprite> seen)
        {
            var lookup = SRSingleton<GameContext>.Instance != null ? SRSingleton<GameContext>.Instance.LookupDirector : null;
            if (lookup == null) { Main.Log.Warn("VanillaIconExport: no LookupDirector; only the loaded sprites go to Other."); return; }
            foreach (var pair in lookup.vacItemDict) Add(jobs, seen, pair.Value != null ? pair.Value.icon : null, "Identifiable", pair.Key.ToString());
            foreach (var pair in lookup.gadgetDefinitionDict) Add(jobs, seen, pair.Value != null ? pair.Value.icon : null, "Gadgets", pair.Key.ToString());
            foreach (var pair in lookup.upgradeDefinitionDict) Add(jobs, seen, pair.Value != null ? pair.Value.icon : null, "Upgrades", pair.Key.ToString());
            foreach (var pair in lookup.toyDict) Add(jobs, seen, pair.Value != null ? pair.Value.icon : null, "Toys", pair.Key.ToString());
        }

        private static void Add(List<Job> jobs, HashSet<Sprite> seen, Sprite sprite, string folder, string name)
        {
            if (sprite == null) return;
            seen.Add(sprite);
            jobs.Add(new Job { Sprite = sprite, Folder = folder, Name = name });
        }

        // Reads the sprite's part of the drawn texture and saves it; returns its path relative to the export folder, or null.
        private static string Write(string folder, Job job, RenderTexture source, HashSet<string> taken)
        {
            Texture2D copy = null;
            var previous = RenderTexture.active;
            try
            {
                var rect = SpriteRect(job.Sprite);
                int w = Mathf.Max(1, (int)rect.width), h = Mathf.Max(1, (int)rect.height);
                RenderTexture.active = source;
                copy = new Texture2D(w, h, TextureFormat.RGBA32, false);
                copy.ReadPixels(new Rect(rect.x, rect.y, w, h), 0, 0);
                copy.Apply();
                string relative = UniquePath(job.Folder, job.Name, taken);
                string path = Path.Combine(folder, relative);
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllBytes(path, copy.EncodeToPNG());
                return relative.Replace('\\', '/');
            }
            catch (Exception e)
            {
                Main.Log.Debug($"VanillaIconExport: '{job.Name}' couldn't be read: {e.Message}");
                return null;
            }
            finally
            {
                RenderTexture.active = previous;
                if (copy != null) UnityEngine.Object.Destroy(copy);
            }
        }

        // Where the sprite sits in its texture (atlas sprites: their packed place; tightly packed ones: their rect).
        private static Rect SpriteRect(Sprite sprite)
        {
            try { return sprite.textureRect; }
            catch (Exception) { return sprite.rect; }
        }

        private static string UniquePath(string folder, string name, HashSet<string> taken)
        {
            var clean = new StringBuilder(name.Length);
            foreach (char c in string.IsNullOrEmpty(name) ? "unnamed" : name)
                clean.Append(Array.IndexOf(Path.GetInvalidFileNameChars(), c) >= 0 ? '_' : c);
            string baseName = Path.Combine(folder, clean.ToString());
            string candidate = baseName + ".png";
            for (int i = 2; !taken.Add(candidate); i++) candidate = baseName + "_" + i + ".png";
            return candidate;
        }

        // A plain gallery: one section per folder, a grid of icons with name and size.
        private static string Gallery(JArray list)
        {
            var html = new StringBuilder();
            html.Append("<!doctype html><html><head><meta charset=\"utf-8\"><title>Slime Rancher icons</title><style>")
                .Append("body{font-family:sans-serif;background:#2b2e5c;color:#fff;margin:16px}h2{margin-top:32px}")
                .Append(".grid{display:flex;flex-wrap:wrap;gap:8px}figure{margin:0;width:136px;background:#3c4078;border-radius:8px;padding:6px;text-align:center}")
                .Append("img{max-width:120px;max-height:120px;image-rendering:auto;background:repeating-conic-gradient(#555 0 25%,#666 0 50%) 0/16px 16px}")
                .Append("figcaption{font-size:11px;word-break:break-all}small{color:#bbb}</style></head><body>")
                .Append("<h1>Slime Rancher icons (").Append(list.Count).Append(")</h1>");
            foreach (var folder in new[] { "Identifiable", "Gadgets", "Upgrades", "Toys", OtherFolder })
            {
                html.Append("<h2>").Append(folder).Append("</h2><div class=\"grid\">");
                foreach (var item in list)
                {
                    if ((string)item["folder"] != folder) continue;
                    string name = Escape((string)item["name"]);
                    html.Append("<figure><img loading=\"lazy\" src=\"").Append(Escape((string)item["file"])).Append("\" title=\"")
                        .Append(name).Append("\"><figcaption>").Append(name).Append("<br><small>")
                        .Append((int)item["width"]).Append('×').Append((int)item["height"]).Append("</small></figcaption></figure>");
                }
                html.Append("</div>");
            }
            return html.Append("</body></html>").ToString();
        }

        private static string Escape(string text) =>
            (text ?? "").Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");
    }
}
