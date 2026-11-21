using SRML.Console;

namespace Slimecow.Shared
{
    // [CHANGED] Logger wrapper with a mod-name prefix and a debug toggle.
    // [SOURCE] SRML marks static Console.Log obsolete and points to ModEntryPoint.ConsoleInstance.
    // [PERFORMANCE] No-op when uninitialised. Guard expensive Debug strings with `if (Log.DebugEnabled)`.

    /// <summary>
    /// Logs through the mod's SRML ConsoleInstance with a [Prefix] tag.
    /// Call <see cref="Init"/> from the entry point before anything logs; calls before that are dropped.
    /// </summary>
    internal static class Log
    {
        private static Console.ConsoleInstance _console;
        private static string _prefix = "Slimecow";

        /// <summary>When false, <see cref="Debug"/> does nothing. Set from the mod's config.</summary>
        public static bool DebugEnabled;

        /// <param name="console">The mod's ConsoleInstance (from ModEntryPoint).</param>
        /// <param name="prefix">Tag shown before every message, usually the mod name.</param>
        /// <param name="debug">Initial value of <see cref="DebugEnabled"/>.</param>
        public static void Init(Console.ConsoleInstance console, string prefix, bool debug)
        {
            _console = console;
            _prefix = prefix;
            DebugEnabled = debug;
        }

        public static void Debug(string msg)
        {
            if (DebugEnabled) _console?.Log($"[{_prefix}][DEBUG] {msg}");
        }

        public static void Info(string msg) => _console?.Log($"[{_prefix}] {msg}");
        public static void Warn(string msg) => _console?.LogWarning($"[{_prefix}] {msg}");
        public static void Error(string msg) => _console?.LogError($"[{_prefix}] {msg}");
    }
}
