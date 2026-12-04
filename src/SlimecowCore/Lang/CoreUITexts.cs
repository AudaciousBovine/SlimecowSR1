using Slimecow.Core.Foundation;

namespace Slimecow.Core.Lang
{
    // [CHANGED] 2026-12-01: new (Mistress: one central class per module and area; docs/plan.md → "Localization"). Every
    // text of Core's "ui" area (keys "core.ui.<screen>.<name>", template file core/ui.json) with its English. Settings
    // build their own texts (core.ui.settings.<tab>.…); built-in colour preset names build theirs (core.ui.colors.…).
    // Texts marked "fallback" stand in for the game's own text when it's missing (the game's translation wins).
    // [SOURCE] General i18n practice (string tables); our settings declarations (one place, declared once).
    // [PERFORMANCE] One entry per field, created once at startup (Main.PreLoad touches the class).

    /// <summary>Core's interface texts ("core.ui.…").</summary>
    internal static class CoreUITexts
    {
        // Explicit static constructor (CLAUDE.md): the fields initialise when Register touches the class, not earlier.
        static CoreUITexts() { }

        /// <summary>Main.PreLoad: declares every text below (so the template export is complete from the start).</summary>
        internal static void Register() { }

        private static LanguageEntry T(string key, string english) => LanguageLibrary.Text("core.ui." + key, english);

        // ---- Shared ---------------------------------------------------------------------------------------------------
        /// <summary>The colour dropdowns' last option (a colour matching no preset).</summary>
        internal static readonly LanguageEntry CommonCustom = T("common.custom", "Custom");
        /// <summary>[CHANGED] 2026-12-02: every window's footer Back button (Mistress).</summary>
        internal static readonly LanguageEntry CommonBack = T("common.back", "Back");

        // ---- Title screen ---------------------------------------------------------------------------------------------
        /// <summary>{0} = the game's version, {1} = SRML's (two spaces between, Mistress).</summary>
        internal static readonly LanguageEntry TitleVersion = T("title.version", "Slime Rancher v {0}  SRML v {1}");
        /// <summary>[CHANGED] 2026-12-01: the title screen's Play button (Mistress).</summary>
        internal static readonly LanguageEntry TitlePlay = T("title.play", "Play");

        // ---- Career profiles ([CHANGED] 2026-12-01) --------------------------------------------------------------------
        internal static readonly LanguageEntry CareerHeader = T("career.header", "Career Profile");
        internal static readonly LanguageEntry CareerMenuTitle = T("career.menu_title", "Career Profiles");
        /// <summary>[CHANGED] 2026-12-04: the Career menu's create card (was the "Create New" footer button).</summary>
        internal static readonly LanguageEntry CareerCreateCard = T("career.create_card", "Create New"); // [CHANGED] 2026-12-04 (Mistress)
        /// <summary>[CHANGED] 2026-12-04: the Edit button and the window it opens.</summary>
        internal static readonly LanguageEntry CareerEdit = T("career.edit", "Edit");
        internal static readonly LanguageEntry CareerEditTitle = T("career.edit_title", "Edit Career Profile");
        internal static readonly LanguageEntry CareerSave = T("career.save", "Save");
        /// <summary>[CHANGED] 2026-12-04: the edit window's Reset Achievements.</summary>
        internal static readonly LanguageEntry CareerResetAchievements = T("career.reset_achievements", "Reset Achievements");
        internal static readonly LanguageEntry CareerResetAchievementsTip = T("career.reset_achievements_tip",
            "Hold to clear this profile's achievements and their progress. Steam's achievements stay.");
        internal static readonly LanguageEntry CareerResetDone = T("career.reset_done", "Achievements reset");
        /// <summary>{0} = the profile's name.</summary>
        internal static readonly LanguageEntry CareerResetDoneText = T("career.reset_done_text", "{0} starts over");
        internal static readonly LanguageEntry CareerResetFailed = T("career.reset_failed", "Achievements not reset");
        internal static readonly LanguageEntry CareerResetFailedText = T("career.reset_failed_text", "Only the current profile can be reset, on the main menu; the log has the details.");
        internal static readonly LanguageEntry CareerCreateTitle = T("career.create_title", "New Career Profile");
        internal static readonly LanguageEntry CareerFirstName = T("career.first_name", "First Name");
        /// <summary>[CHANGED] 2026-12-03: {0} = the number; a new profile's first name to start with (Mistress).</summary>
        internal static readonly LanguageEntry CareerDefaultFirstName = T("career.default_first_name", "Rancher {0}");
        internal static readonly LanguageEntry CareerLastName = T("career.last_name", "Last Name (Optional)");
        internal static readonly LanguageEntry CareerProfileName = T("career.profile_name", "Profile Name");
        /// <summary>[CHANGED] 2026-12-04 (Mistress): the Career Create icon's header (was "Icon"; the Earth contact is gone).</summary>
        internal static readonly LanguageEntry CareerSticker = T("career.sticker", "Career Sticker");
        internal static readonly LanguageEntry CareerCreate = T("career.create", "Create");
        internal static readonly LanguageEntry CareerCurrent = T("career.current", "Current");
        /// <summary>{0} = earned, {1} = all.</summary>
        internal static readonly LanguageEntry CareerAchievementsTip = T("career.achievements_tip", "Achievements: {0} of {1}");
        internal static readonly LanguageEntry CareerAchievementsLater = T("career.achievements_later", "Achievements: not tracked for this profile yet");
        /// <summary>{0} = number of saves.</summary>
        internal static readonly LanguageEntry CareerSavesTip = T("career.saves_tip", "Saves: {0}");
        /// <summary>[CHANGED] 2026-12-02: the new game intro's skip hint.</summary>
        internal static readonly LanguageEntry IntroSkipHint = T("intro.skip_hint", "Hold Any Key To Skip");
        /// <summary>[CHANGED] 2026-12-02 (slice 6): the achievement popup's header when a ranch earns one its career has.</summary>
        internal static readonly LanguageEntry RanchAchievementHeader = T("career.ranch_achievement", "Ranch Achievement");
        // [CHANGED] 2026-12-02 (slice 3c): deleting a profile.
        internal static readonly LanguageEntry CareerDelete = T("career.delete", "Delete");
        internal static readonly LanguageEntry CareerDeleteTitle = T("career.delete_title", "Delete Career Profile");
        /// <summary>{0} = profile name, {1} = number of saves.</summary>
        internal static readonly LanguageEntry CareerDeleteMessage = T("career.delete_message", "Delete \"{0}\"?\nSaves: {1}");
        internal static readonly LanguageEntry CareerDeleteWarning = T("career.delete_warning", "Delete Saves Forever removes its saves for good.");
        internal static readonly LanguageEntry CareerDeleteMove = T("career.delete_move", "Delete and Keep Saves");
        internal static readonly LanguageEntry CareerDeleteMoveTip = T("career.delete_move_tip", "Deletes the profile and moves its saves to the Beatrix career.");
        internal static readonly LanguageEntry CareerDeleteAll = T("career.delete_all", "Delete Saves Forever");
        internal static readonly LanguageEntry CareerDeleteProfile = T("career.delete_profile", "Delete Profile");
        internal static readonly LanguageEntry CareerDeleted = T("career.deleted", "Profile deleted");
        /// <summary>{0} = profile name, {1} = number of saves moved.</summary>
        internal static readonly LanguageEntry CareerDeletedMoved = T("career.deleted_moved", "{0}: {1} saves moved to Beatrix");
        /// <summary>{0} = profile name.</summary>
        internal static readonly LanguageEntry CareerDeletedGone = T("career.deleted_gone", "{0} is gone");
        internal static readonly LanguageEntry CareerDeleteFailed = T("career.delete_failed", "Profile not deleted");
        internal static readonly LanguageEntry CareerDeleteFailedText = T("career.delete_failed_text", "Its saves couldn't be moved or deleted; the log has the details.");

        // ---- New Game window ([CHANGED] 2026-12-02) ---------------------------------------------------------------------
        internal static readonly LanguageEntry NewGameTitle = T("new_game.title", "New Game");
        internal static readonly LanguageEntry NewGameContract = T("new_game.page.contract", "Contract Selection");
        internal static readonly LanguageEntry NewGameRancherInfo = T("new_game.page.rancher_info", "Rancher Information");
        internal static readonly LanguageEntry NewGameBagCheckIn = T("new_game.page.bag_check_in", "Bag Check-In");
        internal static readonly LanguageEntry NewGameSummary = T("new_game.page.summary", "Trip Summary");
        /// <summary>[CHANGED] 2026-12-02: the shared icon picker's title (save slots, career profiles).</summary>
        internal static readonly LanguageEntry IconPickerTitle = T("icon_picker.title", "Choose an Icon");
        internal static readonly LanguageEntry NewGameNext = T("new_game.next", "Next");
        /// <summary>The Summary's start button (Mistress).</summary>
        internal static readonly LanguageEntry NewGameStart = T("new_game.start", "Travel To The Range");

        // ---- Save slot options (the New Game "Contract"; [CHANGED] 2026-12-02) ----------------------------------------
        // Names / descriptions marked fallback stand in for the game's own; the rest are placeholders (Mistress) until
        // game mode and difficulty are decoupled.
        internal static readonly LanguageEntry SlotColumnGameMode = T("save_slot.column.game_mode", "Game Mode");
        internal static readonly LanguageEntry SlotColumnDifficulty = T("save_slot.column.difficulty", "Difficulty");
        internal static readonly LanguageEntry SlotColumnGameplay = T("save_slot.column.gameplay", "Gameplay");
        internal static readonly LanguageEntry SlotStory = T("save_slot.story", "Story");
        /// <summary>Fallback for the game's "m.desc.gamemode_classic".</summary>
        internal static readonly LanguageEntry SlotStoryDescription = T("save_slot.story.description",
            "Live the life of a Slime Rancher and explore the wonders of the Far, Far Range at your own pace.");
        /// <summary>Fallback for the game's "m.gamemode_time_limit_v2".</summary>
        internal static readonly LanguageEntry SlotRush = T("save_slot.rush", "Rush");
        /// <summary>Fallback for the game's "m.desc.gamemode_time_limit_v2".</summary>
        internal static readonly LanguageEntry SlotRushDescription = T("save_slot.rush.description",
            "A race against the clock to earn as many newbucks as possible!");
        internal static readonly LanguageEntry SlotRushLocked = T("save_slot.rush.locked", "Rush is always played on Adventure.");
        /// <summary>Fallback for the game's "m.gamemode_casual".</summary>
        internal static readonly LanguageEntry SlotCasual = T("save_slot.casual", "Casual");
        /// <summary>Fallback for the game's "m.desc.gamemode_casual".</summary>
        internal static readonly LanguageEntry SlotCasualDescription = T("save_slot.casual.description",
            "A relaxed take on Adventure Mode without any threat of tarr slimes.");
        /// <summary>Fallback for the game's "m.gamemode_classic".</summary>
        internal static readonly LanguageEntry SlotAdventure = T("save_slot.adventure", "Adventure");
        internal static readonly LanguageEntry SlotAdventureDescription = T("save_slot.adventure.description",
            "The Range as it was meant to be: tarr slimes and feral slimes are a real threat.");
        internal static readonly LanguageEntry SlotVanilla = T("save_slot.vanilla", "Vanilla");
        internal static readonly LanguageEntry SlotVanillaDescription = T("save_slot.vanilla.description",
            "No extra rules: the game as it comes.");
        internal static readonly LanguageEntry SlotLineTimeLimit = T("save_slot.line.time_limit", "Time limit");
        internal static readonly LanguageEntry SlotLineTarr = T("save_slot.line.tarr", "Tarr slimes");
        internal static readonly LanguageEntry SlotLineExtraRules = T("save_slot.line.extra_rules", "Extra rules");
        internal static readonly LanguageEntry SlotValueOn = T("save_slot.value.on", "On");
        internal static readonly LanguageEntry SlotValueOff = T("save_slot.value.off", "Off");
        internal static readonly LanguageEntry SlotValueNone = T("save_slot.value.none", "None");
        /// <summary>The (greyed in v1) button that opens the modifiers pop-up.</summary>
        internal static readonly LanguageEntry SlotAddModifier = T("save_slot.add_modifier", "Add Modifier");
        // [CHANGED] 2026-12-02: the Rancher Information page.
        /// <summary>{0} = the number (Mistress: "Ranch 1", "Ranch 2", …).</summary>
        internal static readonly LanguageEntry SlotDefaultName = T("save_slot.default_name", "Ranch {0}");
        /// <summary>Fallback for the game's "e.max_length" ({0} = 24).</summary>
        internal static readonly LanguageEntry SlotNameLength = T("save_slot.name_length",
            "Game names must be between 1 and {0} characters in length.");
        /// <summary>Fallback for the game's "e.game_name_exists".</summary>
        internal static readonly LanguageEntry SlotNameTaken = T("save_slot.name_taken", "A game of that name already exists.");
        internal static readonly LanguageEntry SlotIcon = T("save_slot.icon", "Trip Sticker");
        internal static readonly LanguageEntry SlotName = T("save_slot.name", "Trip Name");
        internal static readonly LanguageEntry SlotRancher = T("save_slot.rancher", "Rancher Name");
        internal static readonly LanguageEntry SlotEmergencyContact = T("save_slot.emergency_contact", "Emergency Contact");
        internal static readonly LanguageEntry SlotContactPerk = T("save_slot.contact_perk", "Emergency Contact Perk");
        internal static readonly LanguageEntry SlotSevenZee = T("save_slot.contact.7zee", "7Zee Emergency Contact Services");
        internal static readonly LanguageEntry SlotPerkNone = T("save_slot.perk.none", "None");
        internal static readonly LanguageEntry SlotMedicalHistory = T("save_slot.medical_history", "Medical History");
        /// <summary>{0} = the max health ([TEMPORARY] fixed 100; later the value a new game sets).</summary>
        internal static readonly LanguageEntry SlotHealth = T("save_slot.health", "Health {0}");
        // [CHANGED] 2026-12-02: the Bag Check-In page.
        internal static readonly LanguageEntry SlotStartingFunds = T("save_slot.starting_funds", "Starting Funds");
        internal static readonly LanguageEntry SlotEquipment = T("save_slot.equipment", "Equipment");
        internal static readonly LanguageEntry SlotBagDescription = T("save_slot.bag_description",
            "Standard Issue Equipment and Starting Funds for Ranchers.");
        internal static readonly LanguageEntry SlotItemVacpack = T("save_slot.item.vacpack", "Vacpack");
        internal static readonly LanguageEntry SlotItemSlimepedia = T("save_slot.item.slimepedia", "Slimepedia");
        internal static readonly LanguageEntry SlotItemBoots = T("save_slot.item.boots", "Standard Issue Boots");
        // [CHANGED] 2026-12-02: the Summary page's starting entries.
        internal static readonly LanguageEntry SlotStartingHealth = T("save_slot.starting_health", "Starting Health");
        internal static readonly LanguageEntry SlotStartingEquipment = T("save_slot.starting_equipment", "Starting Equipment");
        internal static readonly LanguageEntry SlotStandardIssue = T("save_slot.standard_issue", "Standard Issue");
        internal static readonly LanguageEntry SlotColumnModifiers = T("save_slot.column.modifiers", "Modifiers");
        internal static readonly LanguageEntry SlotDescription = T("save_slot.description", "Description");
        internal static readonly LanguageEntry SlotSelections = T("save_slot.selections", "Selections");

        // ---- Loading screen -------------------------------------------------------------------------------------------
        internal static readonly LanguageEntry LoadingText = T("loading.text", "Loading..."); // fallback

        // ---- Pause menu -----------------------------------------------------------------------------------------------
        internal static readonly LanguageEntry PauseQuitToMenu = T("pause.quit_to_menu", "Quit To Menu");
        internal static readonly LanguageEntry PauseQuitToDesktop = T("pause.quit_to_desktop", "Quit To Desktop");

        // ---- Settings window ------------------------------------------------------------------------------------------
        internal static readonly LanguageEntry SettingsTitle = T("settings.title", "Options");
        /// <summary>[CHANGED] 2026-12-04: header buttons (the game's own label wins where it has one).</summary>
        internal static readonly LanguageEntry SettingsAbout = T("settings.about", "About");
        internal static readonly LanguageEntry SettingsManageDlc = T("settings.manage_dlc", "Manage DLC");
        /// <summary>{0} = the tab as "… Settings" (e.g. "Reset Core Settings").</summary>
        internal static readonly LanguageEntry SettingsReset = T("settings.reset", "Reset {0}");
        /// <summary>{0} = the tab's name.</summary>
        internal static readonly LanguageEntry SettingsResetTooltip = T("settings.reset_tooltip", "Hold to reset every option on {0} to its default.");
        internal static readonly LanguageEntry LegendRebind = T("settings.legend.rebind", "Rebind");
        internal static readonly LanguageEntry LegendClear = T("settings.legend.clear", "Clear");
        internal static readonly LanguageEntry LegendCancel = T("settings.legend.cancel", "Cancel");
        internal static readonly LanguageEntry KeySlotPressKey = T("settings.press_key", "Press a key…"); // fallback

        // ---- Language template export (Core → Debug) ------------------------------------------------------------------
        internal static readonly LanguageEntry ExportDoneTitle = T("export.done_title", "Language template exported");
        /// <summary>{0} = number of texts, {1} = the folder.</summary>
        internal static readonly LanguageEntry ExportDone = T("export.done", "{0} texts written to {1}");
        internal static readonly LanguageEntry ExportFailedTitle = T("export.failed_title", "Export failed");
        internal static readonly LanguageEntry ExportFailed = T("export.failed", "Nothing was written. The log says why.");

        internal static readonly LanguageEntry ExportIconsDoneTitle = T("export.icons_done_title", "Game icons exported");
        /// <summary>{0} = icons, {1} = folder.</summary>
        internal static readonly LanguageEntry ExportIconsDone = T("export.icons_done", "{0} icons written to {1}");
        internal static readonly LanguageEntry ExportSoundsDoneTitle = T("export.sounds_done_title", "Game sounds exported");
        /// <summary>{0} = cues, {1} = clips written, {2} = folder.</summary>
        internal static readonly LanguageEntry ExportSoundsDone = T("export.sounds_done", "{0} sounds listed, {1} clips written to {2}");
        internal static readonly LanguageEntry ExportGameDoneTitle = T("export.game_done_title", "Game texts exported");
        /// <summary>{0} = number of texts, {1} = number of files, {2} = the folder.</summary>
        internal static readonly LanguageEntry ExportGameDone = T("export.game_done", "{0} texts in {1} files written to {2}");
        internal static readonly LanguageEntry ReloadDoneTitle = T("export.reload_title", "Language files reloaded");
        /// <summary>{0} = number of translated texts, {1} = the language code.</summary>
        internal static readonly LanguageEntry ReloadDone = T("export.reload", "{0} translated texts for '{1}'");

        // ---- Display confirmation ---------------------------------------------------------------------------------------
        internal static readonly LanguageEntry DisplayConfirmTitle = T("display.confirm_title", "Keep these display settings?");
        /// <summary>{0} = seconds left.</summary>
        internal static readonly LanguageEntry DisplayConfirmMessage = T("display.confirm_message", "Your previous display settings come back in {0} seconds.");
        internal static readonly LanguageEntry DisplayKeep = T("display.keep", "Keep");
        internal static readonly LanguageEntry DisplayRevert = T("display.revert", "Revert");
        /// <summary>{0} = width, {1} = height (fallback).</summary>
        internal static readonly LanguageEntry DisplayResolution = T("display.resolution", "{0} × {1}");

        // ---- Colour picker --------------------------------------------------------------------------------------------
        internal static readonly LanguageEntry ColorPickerSave = T("colorpicker.save", "Save");
        internal static readonly LanguageEntry ColorPickerDelete = T("colorpicker.delete", "Delete");
        internal static readonly LanguageEntry ColorPickerRed = T("colorpicker.red", "R");
        internal static readonly LanguageEntry ColorPickerGreen = T("colorpicker.green", "G");
        internal static readonly LanguageEntry ColorPickerBlue = T("colorpicker.blue", "B");
        internal static readonly LanguageEntry ColorPickerAlpha = T("colorpicker.alpha", "A");

        // ---- Mods menu ------------------------------------------------------------------------------------------------
        /// <summary>{0} = number of mods.</summary>
        internal static readonly LanguageEntry ModsTitle = T("mods.title", "Mods ({0})");
        /// <summary>{0} = author, {1} = version, {2} = dependencies (one line each).</summary>
        internal static readonly LanguageEntry ModsDetails = T("mods.details", "Author: {0}\nVersion: {1}\nDependencies: {2}");
        internal static readonly LanguageEntry ModsNoDependencies = T("mods.no_dependencies", "None");
        internal static readonly LanguageEntry ModsNoDescription = T("mods.no_description", "No description.");
        internal static readonly LanguageEntry ModsOpenModsFolder = T("mods.open_mods_folder", "Open Mods Folder");
        internal static readonly LanguageEntry ModsOpenConfigFolder = T("mods.open_config_folder", "Open Config Folder");

        // ---- About ----------------------------------------------------------------------------------------------------
        internal static readonly LanguageEntry AboutTitle = T("about.title", "About Slime Rancher"); // fallback
        internal static readonly LanguageEntry AboutCopyright = T("about.copyright", "Slime Rancher is developed by Monomi Park."); // fallback
        /// <summary>{0} = the game's version.</summary>
        internal static readonly LanguageEntry AboutVersion = T("about.version", "Version: {0}");
        internal static readonly LanguageEntry AboutPrivacy = T("about.privacy", "Unity privacy info"); // fallback
        internal static readonly LanguageEntry AboutForum = T("about.forum", "Forum");
        internal static readonly LanguageEntry AboutSupport = T("about.support", "Support");

        // ---- Manage DLC -----------------------------------------------------------------------------------------------
        internal static readonly LanguageEntry DlcTitle = T("dlc.title", "Manage DLC"); // fallback
        internal static readonly LanguageEntry DlcLoading = T("dlc.loading", "Loading…");
        internal static readonly LanguageEntry DlcInstalled = T("dlc.installed", "Installed"); // fallback
        internal static readonly LanguageEntry DlcViewInStore = T("dlc.view_in_store", "View in Store"); // fallback
        /// <summary>{0} = the DLC pack's name (fallback).</summary>
        internal static readonly LanguageEntry DlcIncludedIn = T("dlc.included_in", "Included in {0}");
    }
}
