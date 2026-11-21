namespace Slimecow.Shared
{
    // [CHANGED] Optional PreLoad stage for features (keybinds, new enum values, upgrades).

    /// <summary>
    /// Implement on a feature that must register something during SRML's PreLoad.
    /// Called for every discovered feature regardless of its config, so registrations
    /// (e.g. keybinds in the controls menu) always exist.
    /// </summary>
    internal interface IPreLoadFeature
    {
        void PreLoad();
    }
}
