using SRML.Console;

namespace Slimecow.Core.Foundation
{
    // Per-module logger instance. Each module creates its own, so lines keep the module's SRML tag and each module has
    // its own debug toggle.
    // [CHANGED] Restructure (2026-11-25): moved to Foundation/Logging; dropped the constructor's "Debug logging
    // enabled." line (it never printed: the logger was always created with debug off); doc comments added.
    // [SOURCE] SRML marks static Console.Log obsolete and points to ModEntryPoint.ConsoleInstance.
    // [PERFORMANCE] Debug is a no-op when disabled. Guard expensive Debug strings with `if (log.DebugEnabled)`.

    /// <summary>Logs through one module's SRML ConsoleInstance (SRML already tags lines with the mod name).</summary>
    public sealed class ModLog
    {
        private readonly Console.ConsoleInstance _console;

        /// <summary>When false, <see cref="Debug"/> does nothing. Usually set from the module's settings.</summary>
        public bool DebugEnabled;

        /// <param name="console">The module's ConsoleInstance (from ModEntryPoint). May be null: logging is then dropped.</param>
        /// <param name="debug">Initial value of <see cref="DebugEnabled"/>.</param>
        public ModLog(Console.ConsoleInstance console, bool debug)
        {
            _console = console;
            DebugEnabled = debug;
        }

        /// <summary>Logs a "[DEBUG]" line, only while <see cref="DebugEnabled"/> is true.</summary>
        /// <param name="msg">The message. Build expensive strings only after checking <see cref="DebugEnabled"/>.</param>
        public void Debug(string msg)
        {
            if (DebugEnabled) _console?.Log("[DEBUG] " + msg);
        }

        /// <summary>Logs a normal info line.</summary>
        public void Info(string msg) => _console?.Log(msg);

        /// <summary>Logs a warning: something failed soft and was worked around.</summary>
        public void Warn(string msg) => _console?.LogWarning(msg);

        /// <summary>Logs an error: something failed and a feature may not work.</summary>
        public void Error(string msg) => _console?.LogError(msg);
    }
}
