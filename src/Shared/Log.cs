using SRML.Console;

namespace Slimecow.Shared
{
    // [CHANGED] Logger wrapper with a debug toggle. No own prefix: SRML's ConsoleInstance already tags lines
    // with the mod name ("[SlimecowEcology] [INFO] ...").
    // [SOURCE] SRML marks static Console.Log obsolete and points to ModEntryPoint.ConsoleInstance.
    // [PERFORMANCE] No-op when uninitialised. Guard expensive Debug strings with `if (Log.DebugEnabled)`.

    /// <summary>
    /// Logs through the mod's SRML ConsoleInstance.
    /// Call <see cref="Init"/> from the entry point before anything logs; calls before that are dropped.
    /// </summary>
    internal static class Log
    {
        private static Console.ConsoleInstance _console;

        /// <summary>When false, <see cref="Debug"/> does nothing. Set from the mod's config.</summary>
        public static bool DebugEnabled;

        /// <param name="console">The mod's ConsoleInstance (from ModEntryPoint).</param>
        /// <param name="debug">Initial value of <see cref="DebugEnabled"/>.</param>
        public static void Init(Console.ConsoleInstance console, bool debug)
        {
            _console = console;
            DebugEnabled = debug;
            Debug("Debug logging enabled."); // [CHANGED] one-time confirmation that the config toggle was read
        }

        public static void Debug(string msg)
        {
            if (DebugEnabled) _console?.Log("[DEBUG] " + msg);
        }

        public static void Info(string msg) => _console?.Log(msg);
        public static void Warn(string msg) => _console?.LogWarning(msg);
        public static void Error(string msg) => _console?.LogError(msg);
    }
}
