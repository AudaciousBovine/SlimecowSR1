using System;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace SlimecowCore.Settings
{
    // [CHANGED] Shared safe JSON file access (was inside SettingsGroup; now also used by ColorPresets).
    // Rules agreed for settings files: atomic writes; an unreadable file is backed up to <file>.bak and left untouched
    // so the player can fix it.
    // [SOURCE] General practice (write to a temp file, then replace); Newtonsoft JObject / JToken.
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

        /// <summary>Writes JSON (indented) by replacing the file atomically. Returns false on failure (logged).</summary>
        public static bool WriteAtomic(string path, JToken json, ModLog log)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                string temp = path + ".tmp";
                File.WriteAllText(temp, json.ToString(Formatting.Indented));
                if (File.Exists(path)) File.Delete(path);
                File.Move(temp, path);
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
