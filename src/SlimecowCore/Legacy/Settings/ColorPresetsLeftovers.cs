// [TEMPORARY] Restructure (2026-11-26): the full old ColorPresets, kept for the parts that haven't come back yet.
// Back already (SettingsData/ColorPresets): ColorPreset (+ Group, Hidden), ColorPresetLibrary built-ins + Get(name).
// Built-ins: the "Basic" colours were dropped (Mistress: not the game's); the vanilla ones kept, "Slime Pink" (EA6191)
// renamed "Bubble Pink"; slime colours added.
// Still waiting here: the player's own presets file (Load / Save / Delete, color_presets.json, read-only on an
// unreadable file, Changed event) and the picker lookups (IndexOf / IndexFor / IndexOfName / SameColor): they return
// with the colour picker. Not compiled (Legacy/). Delete this file once those are back.

using System.Collections.Generic;
using SlimecowCore.UI.Kit;
using UnityEngine;

namespace SlimecowCore.Settings
{
    // [CHANGED] Named colours offered by every colour setting's preset dropdown (Mistress's colour picker design).
    // Built-ins live in code; the player's own presets are saved to a JSON file.
    // [SOURCE] Game tints from UiStyle (read from the game's UI); basics are general practice.
    // [PERFORMANCE] A small static list; IndexOf is a linear scan of ~15 entries, run only when a colour changes.

    /// <summary>A named colour.</summary>
    public sealed class ColorPreset
    {
        public string Name { get; }
        public Color Color { get; }
        /// <summary>True for presets defined in code (cannot be deleted).</summary>
        public bool BuiltIn { get; }

        public ColorPreset(string name, Color color, bool builtIn)
        {
            Name = name;
            Color = color;
            BuiltIn = builtIn;
        }
    }

    /// <summary>The colour presets shared by all colour settings.</summary>
    public static class ColorPresets
    {
        private static readonly List<ColorPreset> _all = new List<ColorPreset>
        {
            BuiltIn("White", Color.white),
            BuiltIn("Black", Color.black),
            BuiltIn("Slime Pink", UiStyle.Pink),
            BuiltIn("Window Blue", UiStyle.WindowBlue),
            BuiltIn("Panel Blue", UiStyle.PanelBlue),
            BuiltIn("Tab Green", UiStyle.TabIdle),
            BuiltIn("Tab Yellow", UiStyle.TabSelected),
            BuiltIn("Dropdown Blue", UiStyle.DropdownBlue),
            BuiltIn("Red", new Color32(0xE5, 0x39, 0x35, 0xFF)),
            BuiltIn("Orange", new Color32(0xFB, 0x8C, 0x00, 0xFF)),
            BuiltIn("Yellow", new Color32(0xFF, 0xEB, 0x3B, 0xFF)),
            BuiltIn("Green", new Color32(0x43, 0xA0, 0x47, 0xFF)),
            BuiltIn("Cyan", new Color32(0x00, 0xBC, 0xD4, 0xFF)),
            BuiltIn("Purple", new Color32(0x8E, 0x24, 0xAA, 0xFF)),
            BuiltIn("Grey", new Color32(0x9E, 0x9E, 0x9E, 0xFF)),
        };

        // ---- User presets ------------------------------------------------------------------------------------------
        // [CHANGED] Saved to SRML/Config/slimecow_core/color_presets.json as { "name": "#RRGGBB[AA]" }, written on
        // every save / delete. Unreadable file: backed up, built-ins only, never overwritten this session.
        private const string FileName = "color_presets.json";
        private const string AutoNamePrefix = "Custom ";
        private static bool _readOnly;

        /// <summary>Fires after a user preset was saved or deleted (dropdowns rebuild their lists).</summary>
        public static event System.Action Changed;

        private static string FilePath =>
            System.IO.Path.Combine(System.IO.Path.Combine(CoreSettings.ConfigDirectory, ModSettings.ModId), FileName);

        /// <summary>Loads the user presets (Core PreLoad). Invalid entries are skipped with a warning.</summary>
        internal static void Load()
        {
            var result = JsonFile.TryRead(FilePath, Main.Log, out var json);
            _readOnly = result == JsonReadResult.Unreadable;
            if (result != JsonReadResult.Ok) return;

            foreach (var entry in json)
            {
                string name = entry.Key?.Trim();
                if (string.IsNullOrEmpty(name) || IsBuiltInName(name) || Find(name) >= 0
                    || entry.Value.Type != Newtonsoft.Json.Linq.JTokenType.String
                    || !ColorSetting.TryParseHex((string)entry.Value, out var color))
                {
                    Main.Log.Warn($"{FileName}: skipped invalid entry '{entry.Key}'.");
                    continue;
                }
                _all.Add(new ColorPreset(name, color, false));
            }
            Main.Log.Debug($"Loaded {_all.Count - BuiltInCount} colour presets.");
        }

        /// <summary>
        /// Saves <paramref name="color"/> as a user preset. Empty name = "Custom N". An existing user preset with that
        /// name is overwritten. Returns false (nothing saved) for a built-in's name. <paramref name="savedName"/> is the
        /// name used.
        /// </summary>
        public static bool Save(string name, Color color, out string savedName)
        {
            savedName = string.IsNullOrEmpty(name?.Trim()) ? NextAutoName() : name.Trim();
            if (IsBuiltInName(savedName)) return false;

            int index = Find(savedName);
            var preset = new ColorPreset(savedName, color, false);
            if (index >= 0) _all[index] = preset;
            else _all.Add(preset);
            WriteFile();
            RaiseChanged();
            return true;
        }

        /// <summary>Deletes a user preset by name. Built-ins and unknown names: false.</summary>
        public static bool Delete(string name)
        {
            int index = Find(name);
            if (index < 0 || _all[index].BuiltIn) return false;
            _all.RemoveAt(index);
            WriteFile();
            RaiseChanged();
            return true;
        }

        private static int BuiltInCount
        {
            get { int n = 0; foreach (var p in _all) if (p.BuiltIn) n++; return n; }
        }

        private static int Find(string name)
        {
            for (int i = 0; i < _all.Count; i++)
                if (string.Equals(_all[i].Name, name, System.StringComparison.OrdinalIgnoreCase)) return i;
            return -1;
        }

        private static bool IsBuiltInName(string name)
        {
            int i = Find(name);
            return i >= 0 && _all[i].BuiltIn;
        }

        private static string NextAutoName()
        {
            for (int n = 1; ; n++)
                if (Find(AutoNamePrefix + n) < 0) return AutoNamePrefix + n;
        }

        private static void WriteFile()
        {
            if (_readOnly)
            {
                Main.Log.Warn($"{FileName} was unreadable at startup, so it is not overwritten (preset changes this " +
                              "session are not saved). Fix or delete the file and restart.");
                return;
            }
            var json = new Newtonsoft.Json.Linq.JObject();
            foreach (var p in _all)
                if (!p.BuiltIn) json[p.Name] = ColorSetting.ToHex(p.Color);
            JsonFile.WriteAtomic(FilePath, json, Main.Log);
        }

        private static void RaiseChanged()
        {
            try { Changed?.Invoke(); }
            catch (System.Exception e) { Main.Log.Error("ColorPresets: change handler failed: " + e); }
        }

        /// <summary>All presets, built-ins first, then the user's in save order.</summary>
        public static IReadOnlyList<ColorPreset> All => _all;

        /// <summary>Index of the first preset with exactly this colour (compared as 8-bit RGBA), or -1.</summary>
        public static int IndexOf(Color color)
        {
            for (int i = 0; i < _all.Count; i++)
                if (SameColor(_all[i].Color, color)) return i;
            return -1;
        }

        /// <summary>
        /// [CHANGED] Index to show for a colour: <paramref name="current"/> if that preset has this colour (keeps a
        /// chosen preset selected when two share a colour), else <see cref="IndexOf"/>.
        /// </summary>
        public static int IndexFor(Color color, int current) =>
            current >= 0 && current < _all.Count && SameColor(_all[current].Color, color) ? current : IndexOf(color);

        /// <summary>[CHANGED] Index of the preset with this name (case-insensitive), or -1.</summary>
        public static int IndexOfName(string name) => Find(name);

        /// <summary>True if both colours are equal as 8-bit RGBA.</summary>
        public static bool SameColor(Color a, Color b)
        {
            Color32 x = a, y = b;
            return x.r == y.r && x.g == y.g && x.b == y.b && x.a == y.a;
        }

        private static ColorPreset BuiltIn(string name, Color color) => new ColorPreset(name, color, true);
    }
}
