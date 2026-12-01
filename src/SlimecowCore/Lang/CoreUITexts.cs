using Slimecow.Core.Foundation;

namespace Slimecow.Core.Lang
{
    // [CHANGED] 2026-12-01: new (Mistress: one central class per module and area; docs/plan.md → "Localization"). Every
    // text of Core's "ui" area (keys "core.ui.…", template file core/ui.json) with its English. Settings build their own
    // texts (core.ui.settings.<tab>.…) and aren't listed here.
    // [SOURCE] General i18n practice (string tables); our settings declarations (one place, declared once).
    // [PERFORMANCE] One entry per field, created once at startup (Main.PreLoad touches the class).

    /// <summary>Core's interface texts ("core.ui.…").</summary>
    internal static class CoreUITexts
    {
        // Explicit static constructor (CLAUDE.md): the fields initialise when Register touches the class, not earlier.
        static CoreUITexts() { }

        /// <summary>Main.PreLoad: declares every text below (so the template export is complete from the start).</summary>
        internal static void Register() { }

        // ---- Pause menu ---------------------------------------------------------------------------------------------
        internal static readonly LanguageEntry PauseQuitToMenu = LanguageLibrary.Text("core.ui.pause.quit_to_menu", "Quit To Menu");
        internal static readonly LanguageEntry PauseQuitToDesktop = LanguageLibrary.Text("core.ui.pause.quit_to_desktop", "Quit To Desktop");
    }
}
