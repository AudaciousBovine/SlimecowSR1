using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Slimecow.Core.Foundation
{
    // Reads the game's About window prefab (MainMenuUI.creditsUI): its title, the Monomi Park logo, the credits (one
    // section per child of CreditsPanel: a title, then names) and the copyright line. Text with a translation key is
    // looked up through VanillaText (never by adding the game's XlateText to our objects, CLAUDE.md). Nothing is cloned.
    // [CHANGED] 2026-11-29: new (Mistress: our About page); names from the About dump 2026-11-29.
    // [SOURCE] About dump (AboutUI/MainPanel: Title t.about, MPLogo monomipark_logo, CreditsScroll/CreditsPanel/<Section>/
    //          Title + Name(s), CopyrightText l.copyright).
    // [PERFORMANCE] A few Finds and one walk over ~16 sections per call. Call once per About open.

    /// <summary>One credits section: a title and its lines.</summary>
    public sealed class VanillaCreditSection
    {
        /// <summary>The section's title, in the current language when the game translates it.</summary>
        public string Title;
        /// <summary>The names / lines, in order. Never null.</summary>
        public readonly List<string> Lines = new List<string>();
    }

    /// <summary>The game's About window contents.</summary>
    public static class VanillaAbout
    {
        private const string TitlePath = "MainPanel/Title";
        private const string LogoPath = "MainPanel/MPLogo";
        private const string CreditsPath = "MainPanel/CreditsScroll/CreditsPanel";
        private const string CopyrightPath = "MainPanel/CopyrightText";

        /// <summary>
        /// The About window prefab, from the main menu. [CHANGED] 2026-12-04 (Mistress: About is in the Options header,
        /// also in the pause menu): remembered once seen on the main menu (the reference keeps the asset loaded in game).
        /// Null if it was never seen, or Unity unloaded it with the menu.
        /// </summary>
        public static GameObject Prefab()
        {
            var menu = VanillaMainMenu.Menu();
            if (menu != null && menu.creditsUI != null) _prefab = menu.creditsUI;
            return _prefab != null ? _prefab : null; // Unity null: gone with the menu
        }

        private static GameObject _prefab;

        /// <summary>[CHANGED] 2026-12-04: remembers the prefab now (call on the main menu), so About also works in game.</summary>
        internal static void Remember() => Prefab();

        /// <summary>The window's title ("About Slime Rancher"), translated. <paramref name="fallback"/> if not found.</summary>
        public static string Title(string fallback) => TextAt(TitlePath, fallback);

        /// <summary>The copyright line, translated. <paramref name="fallback"/> if not found.</summary>
        public static string Copyright(string fallback) => TextAt(CopyrightPath, fallback);

        /// <summary>The Monomi Park logo sprite (the game's). Null if not found.</summary>
        public static Sprite Logo()
        {
            var part = Part(LogoPath);
            var image = part != null ? part.GetComponent<Image>() : null;
            return image != null ? image.sprite : null;
        }

        /// <summary>The credits, section by section in the game's order. Empty if not found (never null).</summary>
        public static List<VanillaCreditSection> Credits()
        {
            var sections = new List<VanillaCreditSection>();
            var panel = Part(CreditsPath);
            if (panel == null) return sections;
            foreach (Transform child in panel)
            {
                var texts = child.GetComponentsInChildren<TMP_Text>(true); // title first, then names (columns in order)
                if (texts.Length == 0) continue;
                var section = new VanillaCreditSection { Title = Translated(texts[0]) };
                for (int i = 1; i < texts.Length; i++)
                    foreach (var line in texts[i].text.Split('\n'))
                        if (line.Trim().Length > 0) section.Lines.Add(line.Trim());
                sections.Add(section);
            }
            return sections;
        }

        private static string TextAt(string path, string fallback)
        {
            var part = Part(path);
            var text = part != null ? part.GetComponent<TMP_Text>() : null;
            return text != null ? Translated(text) : fallback;
        }

        // The text in the current language: its translation key when it has one, else the text as written.
        private static string Translated(TMP_Text text)
        {
            var xlate = text.GetComponent<XlateText>();
            return xlate != null && !string.IsNullOrEmpty(xlate.key) ? VanillaText.Get(xlate.key, text.text) : text.text;
        }

        private static Transform Part(string path)
        {
            var prefab = Prefab();
            var part = prefab != null ? prefab.transform.Find(path) : null;
            if (part == null) Main.Log.Warn($"VanillaAbout: '{path}' wasn't found in the game's About window.");
            return part;
        }
    }
}
