using UnityEngine;
using UnityEngine.UI;

namespace SlimecowCore
{
    // The language selector, a shared piece (Mistress: it shows up in most menus): the bubble look, bounce and
    // Mistress's white globe instead of the game's dark one (a dark sprite can't be tinted white).
    // For now it styles the game's own main menu dropdown in place (TitleButtons calls it; it sits in the button
    // column, so the buttons' stagger pops it in last). Next step: its own canvas (cloning the game's row, like the
    // old LanguageCorner) so it can show in other menus and be placed on its own.
    // [CHANGED] Restructure (2026-11-26): new; from the old MainMenuStyle (language part). Moved from
    // Foundation/TitleScreen (was TitleLanguage) to UI/UIComponents: it's reused, not title-only. Its popup list and
    // moving it come later.
    // [CHANGED] 2026-11-26: Mistress's white arrow replaces the game's dark one too; globe, arrow and caption follow the
    // bubble padding rule (UIBubbleButton.Pad).
    // [SOURCE] UI dump: standardModePanel/LanguageRow holds a TMP_Dropdown with children "Image" (globe), "Arrow".
    // [PERFORMANCE] Once per startup (called by TitleButtons while styling). The bounce only runs while it moves.

    /// <summary>The language selector (shared across menus).</summary>
    internal static class UILanguageSelector
    {
        private const string GlobeName = "Image"; // the dropdown's globe child (UI dump)
        private const string ArrowName = "Arrow"; // the dropdown's arrow child (UI dump)

        /// <summary>
        /// Bubble look, white globe and bounce on the main menu's language dropdown. Logs and skips if it isn't found.
        /// </summary>
        internal static void ApplyToMainMenu()
        {
            var dropdown = VanillaMainMenu.LanguageDropdown();
            if (dropdown == null)
            {
                Main.Log.Warn("UILanguageSelector: the main menu's language dropdown wasn't found; left as is.");
                return;
            }
            if (!UIBubbleButton.Apply(dropdown)) return;

            var white = ColorPresetLibrary.Get(ColorPresetLibrary.White);
            var globe = SetIcon(dropdown.transform, GlobeName, UISpriteLibrary.IconLanguage, white);
            var arrow = SetIcon(dropdown.transform, ArrowName, UISpriteLibrary.IconDropdownArrow, white);
            UIBubbleButton.Pad(dropdown, dropdown.captionText, globe, arrow); // [CHANGED] the bubble padding rule

            UIBounce.AddTo(dropdown.gameObject);
            Main.Log.Debug("UILanguageSelector: styled.");
        }

        // Puts our white icon on one of the dropdown's own images (the game's are dark). Returns its rect, or null
        // (logged) if the child is missing.
        private static RectTransform SetIcon(Transform dropdown, string child, string sprite, Color tint)
        {
            var part = dropdown.Find(child);
            var image = part != null ? part.GetComponent<Image>() : null;
            if (image == null)
            {
                Main.Log.Warn($"UILanguageSelector: '{child}' wasn't found; the game's one stays.");
                return null;
            }
            UISpriteImage.Set(image, sprite, tint);
            return image.rectTransform;
        }
    }
}
