namespace SlimecowCore
{
    // [CHANGED] Feature contract, now public Core API (was internal Shared source).

    /// <summary>One self-contained tweak. Owns its patches and config entries.</summary>
    public interface IFeature
    {
        string Name { get; }

        /// <summary>Read from this feature's own config entries.</summary>
        bool ConfigEnabled { get; }

        /// <summary>False = toggling only takes effect after a game restart.</summary>
        bool AppliesLive { get; }

        bool IsEnabled { get; }

        /// <summary>Called once by the registry, before anything else.</summary>
        /// <param name="harmonyIdPrefix">e.g. "slimecow.ecology"; the feature appends its own name.</param>
        /// <param name="log">The owning module's logger.</param>
        void Init(string harmonyIdPrefix, ModLog log);

        void Enable();
        void Disable();
    }
}
