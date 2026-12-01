using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Slimecow.Core.Foundation;

namespace Slimecow.Core.SettingsData
{
    // Registry of every module's settings group; saves them all when the game quits.
    // [CHANGED] Restructure (2026-11-25): renamed from CoreSettings (too close to ModSettings), moved to SettingsData,
    // namespace SlimecowCore. The game-profile actions moved to VanillaOptions; achievement reset is deferred (a
    // feature later, Legacy/Deferred). For / ForGame share one Find; path parts are named constants.
    // [SOURCE] Unity Application.quitting event; config folder = SRML's (persistentDataPath/SRML/Config).
    // [PERFORMANCE] One quit handler. The group list is searched only when a module registers. Nothing per frame.

    /// <summary>Entry point for module settings: <c>SettingsRegistry.For(modId, log)</c>.</summary>
    public static class SettingsRegistry
    {
        /// <summary>Id of the "Main Settings" main tab (the game's own options), for ShowIn.</summary>
        public const string MainTab = "slimecow_main";

        /// <summary>Id of the "Game Settings" main tab (interface, camera), for ShowIn.</summary>
        public const string GameTab = "slimecow_game";

        /// <summary>Id of the "Controls" main tab, for ShowIn.</summary>
        public const string ControlsTab = "slimecow_controls";

        private const string SrmlFolder = "SRML";
        private const string ConfigFolder = "Config";

        private static readonly List<SettingsGroup> _groups = new List<SettingsGroup>();

        /// <summary>
        /// [CHANGED] 2026-11-29: raised when the Settings window opens, before it reads values or builds rows: pages
        /// refresh what they show (e.g. the resolution list). Handlers run in subscription order; one that throws is
        /// logged and the rest still run.
        /// </summary>
        public static event Action Opening;

        /// <summary>
        /// [CHANGED] 2026-11-29 (Mistress): while true, settings with a Slimecow default (see
        /// <see cref="SettingExtensions.WithSlimecowDefault"/>) reset to it instead of the game's. Follows Core's
        /// "Use Slimecow defaults" setting. Changing it redraws every reset arrow.
        /// </summary>
        public static bool UseSlimecowDefaults
        {
            get => _useSlimecowDefaults;
            set
            {
                if (_useSlimecowDefaults == value) return;
                _useSlimecowDefaults = value;
                foreach (var g in _groups)
                    foreach (var s in g.All)
                        if (s.HasSlimecowDefault) s.NotifyDefaultChanged();
            }
        }
        private static bool _useSlimecowDefaults = true;

        /// <summary>Raises <see cref="Opening"/> (the Settings window calls it).</summary>
        internal static void RaiseOpening()
        {
            if (Opening == null) return;
            foreach (Action handler in Opening.GetInvocationList())
            {
                try { handler(); }
                catch (Exception e) { Main.Log.Error("SettingsRegistry: an Opening handler failed: " + e); }
            }
        }
        private static bool _quitHooked;

        /// <summary>SRML's config folder: ...\LocalLow\Monomi Park\Slime Rancher\SRML\Config.</summary>
        /// <remarks>GetFullPath turns Unity's "/" into the system's separator, so logged paths read cleanly.</remarks>
        public static string ConfigDirectory =>
            Path.GetFullPath(Path.Combine(Path.Combine(Application.persistentDataPath, SrmlFolder), ConfigFolder));

        /// <summary>
        /// [CHANGED] 2026-12-01 (Localization slice 2): declares every settings text now (tab names, subtabs, sections,
        /// labels, descriptions, option names; also hidden settings and ShowIn placements), so a language template is
        /// complete even for pages never opened. Normally they're declared on first use.
        /// </summary>
        // [PERFORMANCE] One walk over all settings; only before an export.
        internal static void DeclareAllTexts()
        {
            foreach (var group in _groups)
            {
                _ = group.TabLabel;
                _ = group.TabSettingsLabel;
                foreach (var s in group.All)
                {
                    _ = s.Label;
                    _ = s.Description;
                    if (s is IChoiceSetting choice) _ = choice.OptionNames;
                    group.CategoryLabel(s.Category);
                    group.SectionLabel(s.Section);
                    foreach (var p in s.AlsoShownIn)
                    {
                        var target = Find(p.TabId);
                        if (target == null) continue;
                        target.CategoryLabel(p.Category);
                        target.SectionLabel(p.Section);
                    }
                }
            }
        }

        /// <summary>All registered groups (one per module, plus the game-option pages), in registration order.</summary>
        public static IReadOnlyList<SettingsGroup> Groups => _groups;

        /// <summary>Creates (or returns) the settings group for a module. Declare its settings, then call Load().</summary>
        /// <param name="modId">The module's SRML mod id; also the config folder name.</param>
        /// <param name="log">The module's logger.</param>
        public static SettingsGroup For(string modId, ModLog log)
        {
            var existing = Find(modId);
            if (existing != null) return existing;

            var group = new SettingsGroup(modId, ConfigDirectory, log);
            _groups.Add(group);
            HookQuit();
            return group;
        }

        /// <summary>
        /// Creates (or returns) a group mirroring the game's own options (settings bound to the game, see
        /// <see cref="SettingExtensions.Bind"/>). Shown before the mod tabs; saved by the game, not to JSON.
        /// </summary>
        /// <param name="id">The tab id (e.g. <see cref="MainTab"/>).</param>
        /// <param name="displayName">Main-tab name in the settings menu.</param>
        /// <param name="log">Logger for its settings.</param>
        public static SettingsGroup ForGame(string id, string displayName, ModLog log)
        {
            var existing = Find(id);
            if (existing != null) return existing;

            var group = new SettingsGroup(id, ConfigDirectory, log, gameBacked: true) { DisplayName = displayName };
            _groups.Add(group);
            return group;
        }

        /// <summary>Saves every module's settings. Called on quit and when the settings menu closes.</summary>
        public static void SaveAll()
        {
            foreach (var g in _groups) g.Save(); // Save catches and logs its own errors
        }

        private static SettingsGroup Find(string id)
        {
            foreach (var g in _groups)
                if (g.ModId == id) return g;
            return null;
        }

        private static void HookQuit()
        {
            if (_quitHooked) return;
            _quitHooked = true;
            Application.quitting += SaveAll; // lives for the whole game session, so no unregister needed
        }
    }
}
