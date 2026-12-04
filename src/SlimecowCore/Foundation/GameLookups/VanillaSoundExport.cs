using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Slimecow.Core.Foundation
{
    // [CHANGED] 2026-12-03: new (Mistress: pick the game's sounds by ear). A debug export of every sound cue the game has
    // loaded where it's pressed (main menu or in game; the caller picks the folder):
    //   sounds.json: each cue with its bus, its UITemplates field (clickCue …) if it is one, and its clips;
    //   Clips/<clip>.wav: the clips Unity can read (decompressed on load and loaded; compressed / streamed ones, e.g. most
    //   music, are listed without a file);
    //   index.html: a listening page (UITemplates' cues first, then every cue; a player per clip);
    //   on the main menu also how its buttons click (their components and click listeners), for replacing that sound.
    // An export overwrites the earlier one in the same folder.
    // [SOURCE] SECTR_AudioCue decompile (AudioClips → ClipData.Clip, Bus); Unity AudioClip.GetData (only for clips
    //          decompressed on load: checked first, so no error is logged); the standard 16-bit PCM WAV header;
    //          VanillaIconExport (folder layout, gallery).
    // [PERFORMANCE] Debug only, on demand: one GetData + WAV write per clip (a few seconds). Nothing at startup or per frame.

    /// <summary>Exports the game's loaded sound cues with a listening page. Call <see cref="Export"/> from a debug button.</summary>
    internal static class VanillaSoundExport
    {
        private const string ClipsFolder = "Clips", ListFile = "sounds.json", PageFile = "index.html";

        /// <summary>
        /// Writes every loaded cue to <paramref name="folder"/> (see the file comment). Returns how many cues were listed
        /// (0: nothing loaded or it failed, logged). <paramref name="clipsWritten"/>: WAV files written.
        /// </summary>
        public static int Export(string folder, out int clipsWritten)
        {
            clipsWritten = 0;
            var cues = VanillaSounds.AllLoaded();
            if (cues.Length == 0) { Main.Log.Warn("VanillaSoundExport: no sound cues are loaded."); return 0; }

            var fields = new Dictionary<string, SECTR_AudioCue>();
            VanillaSounds.TemplateCues(fields);
            var fieldOf = new Dictionary<SECTR_AudioCue, string>();
            foreach (var pair in fields) fieldOf[pair.Value] = pair.Key;

            string clipFolder = Path.Combine(folder, ClipsFolder);
            if (Directory.Exists(clipFolder)) Directory.Delete(clipFolder, true); // the earlier export's clips
            Directory.CreateDirectory(clipFolder);

            var written = new Dictionary<AudioClip, string>(); // clips shared by cues: written once
            var taken = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            int unreadable = 0;
            var list = new JArray();
            Array.Sort(cues, (a, b) => string.Compare(a.name, b.name, StringComparison.OrdinalIgnoreCase));
            foreach (var cue in cues)
            {
                if (cue == null) continue;
                var clips = new JArray();
                if (cue.AudioClips != null)
                    foreach (var data in cue.AudioClips)
                    {
                        var clip = data?.Clip;
                        if (clip == null) continue;
                        if (!written.TryGetValue(clip, out var file))
                        {
                            file = WriteClip(clipFolder, clip, taken);
                            written[clip] = file;
                            if (file == null) unreadable++;
                            else clipsWritten++;
                        }
                        clips.Add(new JObject
                        {
                            ["name"] = clip.name, ["seconds"] = Math.Round(clip.length, 2),
                            ["file"] = file == null ? null : ClipsFolder + "/" + file,
                        });
                    }
                fieldOf.TryGetValue(cue, out var field);
                list.Add(new JObject
                {
                    ["name"] = cue.name, ["bus"] = cue.Bus != null ? cue.Bus.name : null,
                    ["uiTemplatesField"] = field, ["loops"] = cue.Loops, ["clips"] = clips,
                });
            }

            var root = new JObject { ["cues"] = list };
            var buttons = MenuButtons();
            if (buttons != null) root["mainMenuButtons"] = buttons;
            File.WriteAllText(Path.Combine(folder, ListFile), root.ToString());
            File.WriteAllText(Path.Combine(folder, PageFile), Page(list, buttons), Encoding.UTF8);
            Main.Log.Info($"VanillaSoundExport: {list.Count} cues listed in {folder}, {clipsWritten} clips written " +
                          $"({unreadable} can't be read: compressed or streamed).");
            return list.Count;
        }

        // ---- Clips --------------------------------------------------------------------------------------------------

        // The clip as a 16-bit PCM WAV; null (nothing written) when Unity can't hand out its samples.
        private static string WriteClip(string folder, AudioClip clip, HashSet<string> taken)
        {
            if (clip.loadType != AudioClipLoadType.DecompressOnLoad || clip.loadState != AudioDataLoadState.Loaded) return null;
            var samples = new float[clip.samples * clip.channels];
            try { if (!clip.GetData(samples, 0)) return null; }
            catch (Exception e) { Main.Log.Debug($"VanillaSoundExport: '{clip.name}' couldn't be read: {e.Message}"); return null; }

            string file = UniqueName(clip.name, taken);
            using (var stream = new FileStream(Path.Combine(folder, file), FileMode.Create))
            using (var writer = new BinaryWriter(stream))
            {
                int dataBytes = samples.Length * 2;
                writer.Write(Encoding.ASCII.GetBytes("RIFF"));
                writer.Write(36 + dataBytes);
                writer.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
                writer.Write(16);                                 // fmt chunk size
                writer.Write((short)1);                           // PCM
                writer.Write((short)clip.channels);
                writer.Write(clip.frequency);
                writer.Write(clip.frequency * clip.channels * 2); // bytes per second
                writer.Write((short)(clip.channels * 2));         // block align
                writer.Write((short)16);                          // bits per sample
                writer.Write(Encoding.ASCII.GetBytes("data"));
                writer.Write(dataBytes);
                foreach (float s in samples) writer.Write((short)(Mathf.Clamp(s, -1f, 1f) * short.MaxValue));
            }
            return file;
        }

        private static string UniqueName(string name, HashSet<string> taken)
        {
            var clean = new StringBuilder(name.Length);
            foreach (char c in string.IsNullOrEmpty(name) ? "unnamed" : name)
                clean.Append(Array.IndexOf(Path.GetInvalidFileNameChars(), c) >= 0 ? '_' : c);
            string candidate = clean + ".wav";
            for (int i = 2; !taken.Add(candidate); i++) candidate = clean + "_" + i + ".wav";
            return candidate;
        }

        // ---- Main menu buttons ---------------------------------------------------------------------------------------

        // How the main menu's buttons click: each button's components and click listeners. Null off the main menu.
        private static JArray MenuButtons()
        {
            var menu = VanillaMainMenu.Menu();
            if (menu == null) return null;
            var list = new JArray();
            foreach (var button in menu.GetComponentsInChildren<Button>(true))
            {
                var components = new JArray();
                foreach (var component in button.GetComponents<Component>())
                {
                    if (component == null || component is Transform || component is CanvasRenderer) continue;
                    components.Add(component.GetType().Name);
                }
                var listeners = new JArray();
                for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
                {
                    var target = button.onClick.GetPersistentTarget(i);
                    listeners.Add((target != null ? target.GetType().Name : "?") + "." + button.onClick.GetPersistentMethodName(i));
                }
                list.Add(new JObject { ["button"] = button.name, ["components"] = components, ["onClick"] = listeners });
            }
            return list;
        }

        // ---- Listening page -----------------------------------------------------------------------------------------

        private static string Page(JArray cues, JArray buttons)
        {
            var html = new StringBuilder();
            html.Append("<!doctype html><html><head><meta charset=\"utf-8\"><title>Slime Rancher sounds</title><style>")
                .Append("body{font-family:sans-serif;background:#2b2e5c;color:#fff;margin:16px}h2{margin-top:32px}")
                .Append(".cue{background:#3c4078;border-radius:8px;padding:8px 12px;margin:6px 0}")
                .Append(".cue b{font-size:15px}small{color:#bbb}.clip{display:flex;align-items:center;gap:8px;margin-top:4px}")
                .Append("audio{height:32px}table{border-collapse:collapse}td{padding:4px 8px;border-bottom:1px solid #555;font-size:13px}")
                .Append("</style></head><body><h1>Slime Rancher sounds (").Append(cues.Count).Append(" cues)</h1>");

            html.Append("<h2>UI templates</h2>");
            foreach (var cue in cues) if (cue["uiTemplatesField"].Type == JTokenType.String) Cue(html, cue);
            html.Append("<h2>All cues</h2>");
            foreach (var cue in cues) Cue(html, cue);

            if (buttons != null)
            {
                html.Append("<h2>Main menu buttons</h2><table>");
                foreach (var b in buttons)
                    html.Append("<tr><td>").Append(Escape((string)b["button"])).Append("</td><td>")
                        .Append(Escape(string.Join(", ", b["components"].ToObject<string[]>()))).Append("</td><td>")
                        .Append(Escape(string.Join(", ", b["onClick"].ToObject<string[]>()))).Append("</td></tr>");
                html.Append("</table>");
            }
            return html.Append("</body></html>").ToString();
        }

        private static void Cue(StringBuilder html, JToken cue)
        {
            html.Append("<div class=\"cue\"><b>").Append(Escape((string)cue["name"])).Append("</b> <small>");
            if (cue["uiTemplatesField"].Type == JTokenType.String)
                html.Append("UITemplates.").Append(Escape((string)cue["uiTemplatesField"])).Append(" · ");
            html.Append("bus ").Append(Escape((string)cue["bus"] ?? "none"));
            if ((bool)cue["loops"]) html.Append(" · loops");
            html.Append("</small>");
            foreach (var clip in cue["clips"])
            {
                html.Append("<div class=\"clip\">");
                if (clip["file"].Type == JTokenType.String)
                    html.Append("<audio controls preload=\"none\" src=\"").Append(Escape((string)clip["file"])).Append("\"></audio>");
                else html.Append("<small>(can't be exported)</small>");
                html.Append(Escape((string)clip["name"])).Append(" <small>").Append((double)clip["seconds"]).Append(" s</small></div>");
            }
            html.Append("</div>");
        }

        private static string Escape(string text) =>
            (text ?? "").Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");
    }
}
