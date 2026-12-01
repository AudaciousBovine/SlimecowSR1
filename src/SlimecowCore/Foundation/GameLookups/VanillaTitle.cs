using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Slimecow.Core.Foundation
{
    // Finds the game's title-screen objects in the MainMenu scene by name, through the scene's top-level objects
    // (a handful; no scan of everything).
    // [CHANGED] Restructure (2026-11-26): new (Mistress); names from the old MenuButtons.
    // [SOURCE] UI dump: TitleUI (canvas, sorting -1) holds TitleImage (the logo, sprite logoTitle 2000×764) and
    //          Watermark (version text); both direct children.
    // [PERFORMANCE] One GetRootGameObjects (allocates a small array) and one Transform.Find per call. Call once per
    //               menu load and keep the result, never per frame.

    /// <summary>The game's title-screen objects (main menu).</summary>
    public static class VanillaTitle
    {
        /// <summary>The game's main menu scene.</summary>
        public const string SceneName = "MainMenu";
        private const string TitleCanvasName = "TitleUI";
        private const string LogoName = "TitleImage";
        private const string VersionTextName = "Watermark"; // UI dump: TitleUI/Watermark
        private const string VersionMarker = "v "; // "Slime Rancher v 1.4.4" (its first line; SRML's is the second)

        /// <summary>The TitleUI canvas (logo + version text). Null if the main menu scene isn't loaded or it changed.</summary>
        public static Canvas TitleCanvas()
        {
            var scene = SceneManager.GetSceneByName(SceneName);
            if (!scene.isLoaded) return null;
            foreach (var root in scene.GetRootGameObjects())
                if (root.name == TitleCanvasName) return root.GetComponent<Canvas>();
            return null;
        }

        /// <summary>The game's logo image on <see cref="TitleCanvas"/>. Null if not found.</summary>
        public static Image Logo()
        {
            var canvas = TitleCanvas();
            var logo = canvas != null ? canvas.transform.Find(LogoName) : null;
            return logo != null ? logo.GetComponent<Image>() : null;
        }

        /// <summary>
        /// [CHANGED] 2026-11-29: the game's version as the title screen shows it (e.g. "1.4.4", from the watermark's first
        /// line). Unity's Application.version is stale in 1.4.4 (it says 1.4.3), so this is the one to show. Falls back
        /// to Application.version when the watermark isn't found or reads differently.
        /// </summary>
        public static string GameVersion()
        {
            var mark = VersionText();
            var text = mark != null ? mark.GetComponentInChildren<TMPro.TMP_Text>(true) : null;
            if (text != null)
            {
                // The first "v " is the game's (SRML's follows, on the next line or, joined, after it): its number runs to
                // the next space or line break.
                string all = text.text;
                int at = all.IndexOf(VersionMarker, System.StringComparison.Ordinal);
                if (at >= 0)
                {
                    int start = at + VersionMarker.Length;
                    int end = all.IndexOfAny(VersionEnds, start);
                    string version = (end < 0 ? all.Substring(start) : all.Substring(start, end - start)).Trim();
                    if (version.Length > 0) return version;
                }
            }
            return Application.version;
        }

        private static readonly char[] VersionEnds = { ' ', '\n', '\r' };

        /// <summary>[CHANGED] The version text ("Slime Rancher v…", "SRML v…") on <see cref="TitleCanvas"/>. Null if not found.</summary>
        public static GameObject VersionText()
        {
            var canvas = TitleCanvas();
            var mark = canvas != null ? canvas.transform.Find(VersionTextName) : null;
            return mark != null ? mark.gameObject : null;
        }
    }
}
