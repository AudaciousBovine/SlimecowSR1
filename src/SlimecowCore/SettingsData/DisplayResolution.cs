using System.Collections.Generic;
using UnityEngine;
using Slimecow.Core.Foundation;
using Slimecow.Core.UI;

namespace Slimecow.Core.SettingsData
{
    // Resolution + Fullscreen for Main Settings → Video → Display (Mistress). Both are pending choices until Apply: then
    // the game switches, and our dialog asks to keep it; no answer within 15 s (or Revert / Esc) restores the previous
    // mode, like vanilla. The rows' "default" is what's applied now, so their reset arrows show (and undo) unapplied
    // changes. Not bound to the game: re-reading the game's options (after any other change) would otherwise throw the
    // pending choice away.
    // [CHANGED] Restructure (2026-11-29, slice 3d-3): moved from Legacy/Settings, namespace SlimecowCore. The list is
    // rebuilt on SettingsRegistry.Opening (subscribed in Init) instead of being called by the old window; the
    // question is UIConfirmDialog; labels through VanillaText.
    // [SOURCE] OptionsUI decompile (resolution list: Screen.resolutions without repeats, 800×600 and up plus the
    //          current size; OnApplyResolution → OptionsDirector.SetScreenResolution; CreateConfirmResolutionDialog),
    //          ConfirmResolutionUI (15 s countdown).
    // [PERFORMANCE] The list is built when the settings window opens. Nothing per frame (the dialog counts down).

    /// <summary>Screen resolution choices, Apply and the keep / revert confirmation.</summary>
    internal static class DisplayResolution
    {
        private const int MinWidth = 800, MinHeight = 600; // vanilla's list filter
        private const float ConfirmSeconds = 15f;          // vanilla's ConfirmResolutionUI countdown
        private const char Separator = 'x';                // the value: "1920x1080"
        private const string LabelKey = "m.resolution";    // the game's "{0} x {1}" text
        private const string LabelFallback = "{0} × {1}";
        private const string ConfirmTitle = "Keep these display settings?";
        private const string ConfirmMessage = "Your previous display settings come back in {0} seconds.";
        private const string KeepText = "Keep";
        private const string RevertText = "Revert";

        private static OptionsDirector Options => SRSingleton<GameContext>.Instance.OptionsDirector;

        /// <summary>Rebuilds the list each time the Settings window opens. Call once (Main.PreLoad).</summary>
        internal static void Init() => SettingsRegistry.Opening += Refresh; // whole session, so no unregister

        // The resolution list, and the current mode as default + value.
        private static void Refresh()
        {
            int width = Screen.width, height = Screen.height;
            var values = new List<string>();
            var labels = new List<string>();
            int lastW = 0, lastH = 0;
            foreach (var r in Screen.resolutions)
            {
                if (r.width == lastW && r.height == lastH) continue; // same size at another refresh rate
                lastW = r.width;
                lastH = r.height;
                bool current = r.width == width && r.height == height;
                if (!current && (r.width < MinWidth || r.height < MinHeight)) continue;
                values.Add(Key(r.width, r.height));
                labels.Add(Label(r.width, r.height));
            }
            if (!values.Contains(Key(width, height))) // e.g. a windowed size not in the list
            {
                values.Add(Key(width, height));
                labels.Add(Label(width, height));
            }
            MainSettings.Resolution.WithChoices(values.ToArray(), labels.ToArray());
            MainSettings.Resolution.SetDefaultAndValue(Key(width, height));
            // Vanilla's fullscreen is already borderless (FullScreenWindow; probe 2026-11-22), so a checkbox is enough.
            MainSettings.Fullscreen.SetDefaultAndValue(Screen.fullScreen);
        }

        /// <summary>Applies the pending choice and asks to keep it (reverts on no answer).</summary>
        internal static void Apply()
        {
            var resolution = MainSettings.Resolution;
            var fullscreen = MainSettings.Fullscreen;
            if (resolution.IsDefault && fullscreen.IsDefault) return; // nothing changed
            if (!TryParse(resolution.Value, out int width, out int height) ||
                !TryParse(resolution.Default, out int oldWidth, out int oldHeight))
            {
                Main.Log.Warn($"DisplayResolution: can't read '{resolution.Value}' / '{resolution.Default}'.");
                return;
            }

            string newKey = resolution.Value, oldKey = resolution.Default;
            bool newFull = fullscreen.Value, oldFull = fullscreen.Default;
            SetScreen(width, height, newFull);

            void Keep()
            {
                resolution.SetDefaultAndValue(newKey);
                fullscreen.SetDefaultAndValue(newFull);
            }

            void Revert()
            {
                SetScreen(oldWidth, oldHeight, oldFull);
                resolution.SetDefaultAndValue(oldKey);
                fullscreen.SetDefaultAndValue(oldFull);
            }

            var settings = UILayerStack.Find(UISettingsMenu.LayerId);
            UIConfirmDialog.Show(ConfirmTitle, ConfirmMessage, KeepText, RevertText, Keep, Revert, ConfirmSeconds,
                                 settings != null ? settings.Canvas : null);
        }

        // Through the game's own call, so the game stores it in its profile (saved when the window closes).
        private static void SetScreen(int width, int height, bool fullscreen)
        {
            Options.SetScreenResolution(width, height, fullscreen);
            MainSettings.Group.MarkGameChanged();
        }

        private static string Key(int width, int height) => width.ToString() + Separator + height;

        private static string Label(int width, int height) => VanillaText.Format(LabelKey, LabelFallback, width, height);

        private static bool TryParse(string key, out int width, out int height)
        {
            width = height = 0;
            int i = key != null ? key.IndexOf(Separator) : -1;
            return i > 0 && int.TryParse(key.Substring(0, i), out width) && int.TryParse(key.Substring(i + 1), out height);
        }
    }
}
