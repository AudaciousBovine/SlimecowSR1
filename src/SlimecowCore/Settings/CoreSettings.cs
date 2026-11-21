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

        /// <summary>Saves every module's settings. Called on quit, and later when the settings UI closes.</summary>
        public static void SaveAll()
        {
            foreach (var g in _groups) g.Save(); // Save catches and logs its own errors
        }

        private static void HookQuit()
        {
            if (_quitHooked) return;
            _quitHooked = true;
            Application.quitting += SaveAll; // lives for the whole game session, so no unregister needed
        }
    }
}
