using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace SlimecowCore.Settings
{
    // [CHANGED] Registry of every module's settings group; saves them all when the game quits.
    // [SOURCE] Unity Application.quitting event; config folder = SRML's (persistentDataPath/SRML/Config).
    // [PERFORMANCE] One quit handler. Nothing per frame.

    /// <summary>Entry point for module settings: <c>CoreSettings.For(modId, log)</c>.</summary>
    public static class CoreSettings
    {
        /// <summary>[CHANGED] Id of the "Main Settings" main tab (the game's own options), for ShowIn.</summary>
        public const string MainTab = "slimecow_main";

        /// <summary>[CHANGED] Id of the "Game Settings" main tab (interface, camera), for ShowIn.</summary>
        public const string GameTab = "slimecow_game";

        /// <summary>[CHANGED] Id of the "Controls" main tab, for ShowIn.</summary>
        public const string ControlsTab = "slimecow_controls";

        private static readonly List<SettingsGroup> _groups = new List<SettingsGroup>();
        private static bool _quitHooked;

        /// <summary>SRML's config folder: ...\LocalLow\Monomi Park\Slime Rancher\SRML\Config.</summary>
        public static string ConfigDirectory => Path.Combine(Path.Combine(Application.persistentDataPath, "SRML"), "Config");

        /// <summary>All registered groups (one per module), in registration order. For the settings UI.</summary>
        public static IReadOnlyList<SettingsGroup> Groups => _groups;

        /// <summary>
        /// Creates (or returns) the settings group for a module. Declare its settings, then call Load().
        /// </summary>
        /// <param name="modId">The module's SRML mod id; also the config folder name.</param>
        /// <param name="log">The module's logger.</param>
        public static SettingsGroup For(string modId, ModLog log)
        {
            foreach (var g in _groups)
                if (g.ModId == modId) return g;

            var group = new SettingsGroup(modId, ConfigDirectory, log);
            _groups.Add(group);
            HookQuit();
            return group;
        }

        /// <summary>
        /// [CHANGED] Creates (or returns) a group mirroring the game's own options (settings bound to the game, see
        /// SettingExtensions.Bind). Shown before the mod tabs; saved by the game, not to JSON.
        /// </summary>
        public static SettingsGroup ForGame(string id, string displayName, ModLog log)
        {
            foreach (var g in _groups)
                if (g.ModId == id) return g;

            var group = new SettingsGroup(id, ConfigDirectory, log, gameBacked: true) { DisplayName = displayName };
            _groups.Add(group);
            return group;
        }

        /// <summary>Saves every module's settings. Called on quit, and later when the settings UI closes.</summary>
        public static void SaveAll()
        {
            foreach (var g in _groups) g.Save(); // Save catches and logs its own errors
        }

        /// <summary>
        /// [CHANGED] If a game option changed, saves the game's profile (where vanilla keeps its options), like the
        /// game's Options window does when it closes. [SOURCE] OptionsUI.Close decompile.
        /// </summary>
        // [CHANGED] The game's "Reset Options & Achievements", split in two (Mistress). Each does its half of
        // AutoSaveDirector.ResetProfile, then saves the profile like it does.
        // [SOURCE] AutoSaveDirector.ResetProfile decompile.

        /// <summary>
        /// Resets the game's options (quality, options, input incl. key bindings, language), saves the profile and
        /// re-reads every game-backed setting so open rows show the defaults.
        /// </summary>
        internal static void ResetGameOptions()
        {
            var game = SRSingleton<GameContext>.Instance;
            try
            {
                SRQualitySettings.ResetProfile();
                game.OptionsDirector.ResetProfile();
                game.InputDirector.ResetProfile();
                game.MessageDirector.SetCulture(game.MessageDirector.defaultLang);
                game.AutoSaveDirector.SaveProfile();
            }
            catch (Exception e) { Main.Log.Error("Resetting the game's options failed: " + e); }
            foreach (var g in _groups)
                if (g.IsGameBacked) g.PullFromGame(true);
        }

        /// <summary>True when achievements can be reset (in a game: they live in the SceneContext).</summary>
        internal static bool CanResetAchievements => SRSingleton<SceneContext>.Instance != null;

        /// <summary>Resets the achievements and saves the profile. Does nothing outside a game (logged).</summary>
        internal static void ResetAchievements()
        {
            if (!CanResetAchievements) { Main.Log.Warn("Achievements can only be reset in a game."); return; }
            try
            {
                SRSingleton<SceneContext>.Instance.AchievementsDirector.ResetProfile();
                SRSingleton<GameContext>.Instance.AutoSaveDirector.SaveProfile();
            }
            catch (Exception e) { Main.Log.Error("Resetting achievements failed: " + e); }
        }

        public static void SaveGameProfileIfChanged()
        {
            bool changed = false;
            foreach (var g in _groups)
            {
                if (!g.GameChanged) continue;
                changed = true;
                g.ClearGameChanged();
            }
            if (!changed) return;
            try { SRSingleton<GameContext>.Instance.AutoSaveDirector.SaveProfile(); }
            catch (Exception e) { Main.Log.Error("Saving the game's profile failed: " + e); }
        }

        private static void HookQuit()
        {
            if (_quitHooked) return;
            _quitHooked = true;
            Application.quitting += SaveAll; // lives for the whole game session, so no unregister needed
        }
    }
}
