using TMPro;
using UnityEngine;

namespace SlimecowCore
{
    // [CHANGED] Finds Slime Rancher's own TextMeshPro font for mod UI.
    // [SOURCE] The game's UI uses TMP_Text (seen in the MainMenuUI decompile); fonts are found via Resources.FindObjectsOfTypeAll.
    // [PERFORMANCE] Searches once, then cached. Call at build time, never per frame.

    /// <summary>Lookup for the game's TextMeshPro fonts.</summary>
    public static class GameFonts
    {
        // [CHANGED] The game's TMP fonts by asset name (from the UI dump), for settings with a font dropdown.
        public const string OpenSans = "OpenSans SDF";               // the game's UI font
        public const string FlopDesign = "FLOPDesignFont SDF";       // titles / special
        public const string OpenSansCyrillic = "OpenSans SDF Cyrillic";
        public const string NotoSansCjk = "NotoSansCJKsc-Regular SDF"; // Chinese / Korean
        public const string LiberationSans = "LiberationSans SDF";   // TMP default

        /// <summary>Font asset names, for <see cref="Settings.StringSetting.WithChoices"/>.</summary>
        public static readonly string[] Names = { OpenSans, FlopDesign, OpenSansCyrillic, NotoSansCjk, LiberationSans };

        /// <summary>Display names matching <see cref="Names"/>.</summary>
        public static readonly string[] Labels = { "Open Sans", "FLOP Design", "Open Sans Cyrillic", "Noto Sans CJK", "Liberation Sans" };

        private static TMP_FontAsset _uiFont;

        /// <summary>
        /// Returns the font named <paramref name="name"/>, or, if empty / not found, the font used by the
        /// game's own UI text. Falls back to TMP's default font. Can return null only if TMP has no fonts at all.
        /// </summary>
        public static TMP_FontAsset Get(string name = null)
        {
            if (!string.IsNullOrEmpty(name))
            {
                foreach (var font in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
                    if (font.name == name) return font;
                Main.Log.Warn($"Font '{name}' not found, using the game's UI font.");
            }
            return UiFont();
        }

        private static TMP_FontAsset UiFont()
        {
            if (_uiFont != null) return _uiFont;

            if (Main.Log != null && Main.Log.DebugEnabled)
                foreach (var font in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
                    Main.Log.Debug("Font available: " + font.name);

            var gameText = Object.FindObjectOfType<TMP_Text>();
            _uiFont = gameText != null && gameText.font != null ? gameText.font : TMP_Settings.defaultFontAsset;
            Main.Log.Debug("UI font: " + (_uiFont != null ? _uiFont.name : "none"));
            return _uiFont;
        }
    }
}
