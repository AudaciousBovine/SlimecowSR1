using SRML.Console;

namespace SlimecowCore
{
    // [CHANGED] Per-module logger instance (was the static Shared Log). Each module creates its own, so lines keep
    // the module's SRML tag and each module has its own debug toggle.
    // [SOURCE] SRML marks static Console.Log obsolete and points to ModEntryPoint.ConsoleInstance.
    // [PERFORMANCE] Debug is a no-op when disabled. Guard expensive Debug strings with `if (log.DebugEnabled)`.

    /// <summary>Logs through one module's SRML ConsoleInstance (SRML already tags lines with the mod name).</summary>
    public sealed class ModLog
    {
        private readonly Console.ConsoleInstance _console;

        /// <summary>When false, <see cref="Debug"/> does nothing. Usually set from the module's config.</summary>
        public bool DebugEnabled;

        /// <param name="console">The module's ConsoleInstance (from ModEntryPoint). May be null: logging is then dropped.</param>
        /// <param name="debug">Initial value of <see cref="DebugEnabled"/>.</param>
        public ModLog(Console.ConsoleInstance console, bool debug)
        {
            _console = console;
            DebugEnabled = debug;
            Debug("Debug logging enabled.");
        }

        public void Debug(string msg)
        {
            if (DebugEnabled) _console?.Log("[DEBUG] " + msg);
        }

        public void Info(string msg) => _console?.Log(msg);
        public void Warn(string msg) => _console?.LogWarning(msg);
        public void Error(string msg) => _console?.LogError(msg);
    }
}
