using System;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Slimecow.Core.Foundation
{
    // Shared safe JSON file access for settings, colour presets, save info and profiles.
    // Rules agreed for these files: atomic writes; an unreadable file is backed up to <file>.bak and left untouched
    // so the player can fix it.
    // [CHANGED] Restructure (2026-11-25): moved to Foundation/Files, namespace SlimecowCore (one namespace). Writes now
    // swap the file in one step with File.Replace (the old delete-then-move left no file if the game died in between).
    // [SOURCE] General practice (write to a temp file, then replace); .NET File.Replace; Newtonsoft JObject / JToken.
    // [PERFORMANCE] File I/O: call on load and save only, never per frame.

    /// <summary>Result of <see cref="JsonFile.TryRead"/>.</summary>
    public enum JsonReadResult
    {
        /// <summary>The file was read and parsed.</summary>
        Ok,
        /// <summary>The file doesn't exist.</summary>
        Missing,
        /// <summary>The file exists but couldn't be read or parsed; it was backed up to .bak.</summary>
        Unreadable
    }

    /// <summary>Reads and writes JSON object files safely.</summary>
    public static class JsonFile
    {
        /// <summary>
        /// Reads a JSON object file. <paramref name="json"/> is never null (empty when not Ok). On Unreadable the file
        /// is copied to "&lt;path&gt;.bak" and an error is logged; callers should then not overwrite it this session.
        /// </summary>
        /// <param name="path">Full path of the file.</param>
        /// <param name="log">Where errors go. May be null (nothing logged).</param>
        /// <param name="json">The parsed object, or an empty one when the result isn't Ok.</param>
        public static JsonReadResult TryRead(string path, ModLog log, out JObject json)
        {
            json = new JObject();
            if (!File.Exists(path)) return JsonReadResult.Missing;
            try
            {
                json = JObject.Parse(File.ReadAllText(path));
                return JsonReadResult.Ok;
            }
            catch (Exception e)
            {
                try { File.Copy(path, path + ".bak", true); } catch { /* best effort */ }
                string name = Path.GetFileName(path);
                log?.Error($"{name} is unreadable ({e.Message}); backed up to {name}.bak. The file is left untouched " +
                           "so it can be fixed.");
                return JsonReadResult.Unreadable;
            }
        }

        /// <summary>
        /// Writes JSON (indented) through a temp file, then swaps it in, so a crash mid-write never leaves a half file.
        /// Creates the folder if needed. Returns false on failure (logged).
        /// </summary>
        /// <param name="path">Full path of the file.</param>
        /// <param name="json">What to write.</param>
        /// <param name="log">Where errors go. May be null (nothing logged).</param>
        public static bool WriteAtomic(string path, JToken json, ModLog log)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                string temp = path + ".tmp";
                File.WriteAllText(temp, json.ToString(Formatting.Indented));
                if (File.Exists(path)) File.Replace(temp, path, null); // one-step swap, no backup copy
                else File.Move(temp, path);
                return true;
            }
            catch (Exception e)
            {
                log?.Error($"Could not save {path}: {e.Message}");
                return false;
            }
        }
    }
}
