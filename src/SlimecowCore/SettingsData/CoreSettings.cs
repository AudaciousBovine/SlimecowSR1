using System;
using System.IO;
using Slimecow.Core.Foundation;
using Slimecow.Core.Lang;
using Slimecow.Core.UI;

namespace Slimecow.Core.SettingsData
{
    // Core's settings group (SRML/Config/slimecow_core/settings.json) and Core-wide settings. Each feature / screen
    // declares its own settings next to its code, in this group (e.g. the FPS counter's), so removing it removes them.
    // [CHANGED] Restructure (2026-11-25): renamed from ModSettings (modules name theirs after themselves), moved to
    // SettingsData. Only the group and Debug logging remain here; the other settings come back with their owners.
    // Settings not declared yet stay in the file untouched (the group keeps unknown keys).
    // [PERFORMANCE] Static fields, created once; reading .Value is a field read.

    internal static class CoreSettings
    {
        /// <summary>Core's SRML mod id; also its settings folder name.</summary>
        internal const string ModId = "slimecow_core";

        /// <summary>Subtab for troubleshooting settings.</summary>
        internal const string DebugTab = "Debug";

        // Explicit static constructor: removes `beforefieldinit`, so the fields below initialise exactly on first use
        // (after Main.Log exists) instead of whenever the runtime likes (Mono did it before PreLoad ran).
        static CoreSettings() { }

        // Group must be declared first: static fields initialise in order.
        internal static readonly SettingsGroup Group = SettingsRegistry.For(ModId, Main.Log);

        /// <summary>Core tab subtab for general settings.</summary>
        internal const string GeneralTab = "General";

        /// <summary>[CHANGED] 2026-12-01: the "Title Screen" header under General (Core and Main Settings), Mistress.</summary>
        internal const string TitleScreenSection = "Title Screen";

        /// <summary>
        /// [CHANGED] 2026-11-29 (Mistress): the reset arrows and Reset Options use Slimecow's defaults (a few overrides of
        /// the game's, set where each option is declared). On by default.
        /// </summary>
        internal static readonly BoolSetting UseSlimecowDefaults = Group.Bool("useSlimecowDefaults", true,
            "Use Slimecow defaults", "Resetting an option (its arrow, or Reset Options) uses Slimecow's defaults instead of the game's. Only a few options differ.",
            GeneralTab);

        internal static readonly BoolSetting DebugLogging = Group.Bool("debugLogging", false,
            "Debug logging", "Extra log lines for troubleshooting.", DebugTab);

        /// <summary>
        /// [CHANGED] 2026-12-01 (Mistress, Localization): writes every Slimecow text's English, one file per module and
        /// area, to SRML/Config/slimecow_core/Lang/template/ (the template for translators).
        /// </summary>
        internal static readonly ActionSetting ExportLanguageTemplate = Group.Action("exportLanguageTemplate", ExportTemplate,
            "Export Language Template", "Writes every Slimecow text in English to SRML/Config/slimecow_core/Lang/template/, one file per module and area, for translators.",
            DebugTab);

        /// <summary>
        /// [CHANGED] 2026-12-01 (Mistress: its own button): opens SRML/Config/slimecow_core/Lang/ (translations and the
        /// exported template) in the file browser.
        /// </summary>
        internal static readonly ActionSetting OpenLanguageFolder = Group.Action("openLanguageFolder", OpenLangFolder,
            "Open Language Folder", "Opens the folder with the language files and the exported template.", DebugTab);

        /// <summary>
        /// [CHANGED] 2026-12-01 (Mistress, slice 4): re-reads the language files, so translators see changes without a
        /// restart (menus show them when they next open).
        /// </summary>
        internal static readonly ActionSetting ReloadLanguageFiles = Group.Action("reloadLanguageFiles", ReloadLanguage,
            "Reload Language Files", "Reads the language files again, so changes show without restarting. Open menus update when they next open.",
            DebugTab);

        /// <summary>
        /// [CHANGED] 2026-12-01 (Mistress, slice 5): writes the game's own texts (current language) to
        /// Lang/template/game/&lt;bundle&gt;.json in our key format, for overriding them.
        /// </summary>
        internal static readonly ActionSetting ExportGameTexts = Group.Action("exportGameTexts", ExportGame,
            "Export Game Texts", "Writes the game's own texts in the current language to SRML/Config/slimecow_core/Lang/template/game/, one file per kind (menus, Slimepedia, mail, …), ready to copy and change.",
            DebugTab);

        /// <summary>
        /// [CHANGED] 2026-12-02 (Mistress: which icons can we use): exports every loaded game sprite as PNGs with a gallery
        /// (VanillaIconExport) and opens the folder. Press on the main menu and in game for both.
        /// </summary>
        internal static readonly ActionSetting ExportGameIcons = Group.Action("exportGameIcons", ExportIcons,
            "Export Game Icons", "Saves every icon the game has loaded right now as a PNG in SRML/Config/slimecow_core/Exports/, in \"Main Menu\" or \"In Game\" depending on where you press it, with index.html to browse them.",
            DebugTab);

        /// <summary>
        /// [CHANGED] 2026-12-03 (Mistress: pick the game's sounds by ear): exports every loaded sound cue with its clips as
        /// WAV and a listening page (VanillaSoundExport) and opens the folder.
        /// </summary>
        internal static readonly ActionSetting ExportGameSounds = Group.Action("exportGameSounds", ExportSounds,
            "Export Game Sounds", "Saves every sound the game has loaded right now in SRML/Config/slimecow_core/Exports/, in \"Main Menu\" or \"In Game\" depending on where you press it: the clips as WAV files, with index.html to listen to them.",
            DebugTab);

        // [CHANGED] 2026-12-02 (Mistress's folders): Exports/Main Menu or Exports/In Game (was Icons/).
        private const string ExportsFolder = "Exports", MainMenuFolder = "Main Menu", InGameFolder = "In Game";
        private const string SoundsFolder = "Sounds"; // [CHANGED] 2026-12-03: inside the place's folder

        // [CHANGED] 2026-12-03: shared by the icon and sound exports.
        private static string ExportFolder()
        {
            bool onMenu = UnityEngine.SceneManagement.SceneManager.GetSceneByName(VanillaTitle.SceneName).isLoaded;
            return Path.GetFullPath(Path.Combine(SettingsRegistry.ConfigDirectory, ModId, ExportsFolder,
                                                 onMenu ? MainMenuFolder : InGameFolder));
        }

        private static void ExportSounds()
        {
            string folder = Path.Combine(ExportFolder(), SoundsFolder);
            int cues;
            int clips;
            try
            {
                Directory.CreateDirectory(folder);
                cues = VanillaSoundExport.Export(folder, out clips);
            }
            catch (Exception e)
            {
                Main.Log.Error("CoreSettings: the sound export failed: " + e);
                cues = clips = 0;
            }
            if (cues == 0)
            {
                UIToast.Show(CoreUITexts.ExportFailedTitle.Value, CoreUITexts.ExportFailed.Value, UISpriteLibrary.IconRevert, UIToastStyle.Warning);
                return;
            }
            UIToast.Show(CoreUITexts.ExportSoundsDoneTitle.Value, CoreUITexts.ExportSoundsDone.Format(cues, clips, folder),
                         UISpriteLibrary.IconCheckmark, UIToastStyle.Success);
            FolderOpener.Open(folder);
        }

        private static void ExportIcons()
        {
            string folder = ExportFolder();
            int written = VanillaIconExport.Export(folder);
            if (written == 0)
            {
                UIToast.Show(CoreUITexts.ExportFailedTitle.Value, CoreUITexts.ExportFailed.Value, UISpriteLibrary.IconRevert, UIToastStyle.Warning);
                return;
            }
            UIToast.Show(CoreUITexts.ExportIconsDoneTitle.Value, CoreUITexts.ExportIconsDone.Format(written, folder),
                         UISpriteLibrary.IconCheckmark, UIToastStyle.Success);
            FolderOpener.Open(folder);
        }

        private const string LangFolder = "Lang", TemplateFolder = "template";

        private static void ExportGame()
        {
            string folder = Path.Combine(LangDirectory, TemplateFolder);
            int written = LanguageLibrary.ExportGameTexts(folder, out int files);
            if (written == 0)
            {
                UIToast.Show(CoreUITexts.ExportFailedTitle.Value, CoreUITexts.ExportFailed.Value, UISpriteLibrary.IconRevert, UIToastStyle.Warning);
                return;
            }
            UIToast.Show(CoreUITexts.ExportGameDoneTitle.Value, CoreUITexts.ExportGameDone.Format(written, files, Path.Combine(folder, "game")),
                         UISpriteLibrary.IconCheckmark, UIToastStyle.Success);
        }

        private static void ReloadLanguage()
        {
            int texts = LanguageLibrary.Reload();
            UIToast.Show(CoreUITexts.ReloadDoneTitle.Value, CoreUITexts.ReloadDone.Format(texts, LanguageLibrary.Language),
                         UISpriteLibrary.IconCheckmark, UIToastStyle.Success);
        }

        /// <summary>SRML/Config/slimecow_core/Lang: players' language files (&lt;language&gt;/…) and the template.</summary>
        internal static string LangDirectory => Path.GetFullPath(Path.Combine(SettingsRegistry.ConfigDirectory, ModId, LangFolder));

        private static void OpenLangFolder() => FolderOpener.Open(LangDirectory);

        // [CHANGED] 2026-12-01 (Mistress): feedback (a toast), so it's clear it worked. The folder opens with its own button.
        private static void ExportTemplate()
        {
            SettingsRegistry.DeclareAllTexts(); // pages never opened too
            string folder = Path.Combine(LangDirectory, TemplateFolder);
            int written = LanguageLibrary.ExportTemplate(folder);
            if (written == 0)
            {
                UIToast.Show(CoreUITexts.ExportFailedTitle.Value, CoreUITexts.ExportFailed.Value, UISpriteLibrary.IconRevert, UIToastStyle.Warning);
                return;
            }
            UIToast.Show(CoreUITexts.ExportDoneTitle.Value, CoreUITexts.ExportDone.Format(written, folder),
                         UISpriteLibrary.IconCheckmark, UIToastStyle.Success);
        }
    }
}
