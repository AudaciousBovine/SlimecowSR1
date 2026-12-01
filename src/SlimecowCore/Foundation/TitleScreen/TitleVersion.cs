using TMPro;
using UnityEngine;
using Slimecow.Core.UI;

namespace Slimecow.Core.Foundation
{
    // The title screen's version line (Mistress, 2026-11-29): one line in the bottom-right corner, "Slime Rancher v 1.4.4
    // SRML v 0.2.1b" (two spaces between), white, 24. The game's own two-line text is hidden: SRML rewrites it after
    // we run, so changing it in place didn't hold. Fades in with the title transition, as the game's did.
    // [CHANGED] 2026-11-29: new; replaces VanillaTitle.VersionOnOneLine.
    // [SOURCE] The game's watermark text (its version, read before hiding it); SRML.Main.VERSION_STRING (reflection).
    // [PERFORMANCE] One label per main menu load (on the title canvas: it goes with the scene). Nothing per frame.

    /// <summary>The title screen's one-line version text.</summary>
    internal static class TitleVersion
    {
        private const string Format = "Slime Rancher v {0}  SRML v {1}"; // two spaces (Mistress)
        private const float TextSize = 24f;            // Mistress
        private const float RightMargin = 40f;         // like the language selector
        private const float BottomMargin = 12f;
        private const float LineHeight = 32f;

        /// <summary>The label of the current menu load (the title transition fades it in). Null before Apply / when gone.</summary>
        internal static GameObject Label { get; private set; }

        /// <summary>Top of the line from the bottom edge (the language selector sits above it).</summary>
        internal const float Top = BottomMargin + LineHeight;

        private const string SrmlMainType = "SRML.Main";        // internal in SRML
        private const string SrmlVersionField = "VERSION_STRING";
        private const string Unknown = "?";
        private static string _srmlVersion;

        // SRML's version. SRML.Main is internal, and SRML writes its watermark line only after we run, so its field is
        // read by reflection, once (then cached).
        // [SOURCE] SRML.dll (reflection, 2026-11-29): SRML.Main.VERSION_STRING.
        private static string SrmlVersion()
        {
            if (_srmlVersion != null) return _srmlVersion;
            try
            {
                var type = typeof(SRML.SRModLoader).Assembly.GetType(SrmlMainType);
                var field = type != null ? type.GetField(SrmlVersionField,
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static) : null;
                _srmlVersion = field != null ? field.GetValue(null) as string : null;
            }
            catch (System.Exception e) { Main.Log.Warn("TitleVersion: SRML's version couldn't be read: " + e.Message); }
            if (string.IsNullOrEmpty(_srmlVersion)) _srmlVersion = Unknown;
            return _srmlVersion;
        }

        /// <summary>Hides the game's version text and puts ours in the corner. Call on every main menu load. Fails soft.</summary>
        internal static void Apply()
        {
            try
            {
                var canvas = VanillaTitle.TitleCanvas();
                if (canvas == null) { Main.Log.Warn("TitleVersion: the title canvas wasn't found; the game's version text stays."); return; }
                string game = VanillaTitle.GameVersion(); // read before the game's text is hidden
                HideGameText(VanillaTitle.VersionText());

                var label = UILabel.Add(canvas.transform, string.Format(Format, game, SrmlVersion()), TextSize,
                                        UILabel.TextOnDark, TextAlignmentOptions.BottomRight);
                label.name = "Slimecow Version";
                var rect = label.rectTransform;
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 0f);
                rect.sizeDelta = new Vector2(0f, LineHeight);
                rect.anchoredPosition = new Vector2(-RightMargin, BottomMargin);
                label.overflowMode = TextOverflowModes.Overflow; // one line, growing to the left
                Label = label.gameObject;
            }
            catch (System.Exception e) { Main.Log.Error("TitleVersion: failed: " + e); }
        }

        // [CHANGED] 2026-11-30: only its text is switched off; the object stays active. SRML finds it by
        // GameObject.Find("TitleUI/Watermark") (skips inactive objects) and threw a NullReferenceException on every main
        // menu load while it was hidden with SetActive(false).
        // [SOURCE] SRML ModMenuUIHandler.OnMainMenuLoaded decompile.
        private static void HideGameText(GameObject mark)
        {
            var text = mark != null ? mark.GetComponent<TMP_Text>() : null;
            if (text != null) text.enabled = false;
            else if (mark != null) mark.SetActive(false); // no text component (the game changed): hide it as before
        }
    }
}
