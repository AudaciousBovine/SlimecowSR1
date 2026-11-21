namespace Slimecow.Shared
{
    // [CHANGED] Feature contract (scaffold).

    /// <summary>One self-contained tweak. Owns its patches and config entries.</summary>
    internal interface IFeature
    {
        string Name { get; }

        /// <summary>Read from this feature's own config entries.</summary>
        bool ConfigEnabled { get; }

        /// <summary>False = toggling only takes effect after a game restart.</summary>
        bool AppliesLive { get; }

        bool IsEnabled { get; }

        /// <summary>Called once by the registry, before Enable.</summary>
        void Init(string harmonyIdPrefix);

        void Enable();
        void Disable();
    }
}
