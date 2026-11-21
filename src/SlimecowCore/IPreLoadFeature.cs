namespace SlimecowCore
{
    // [CHANGED] Optional PreLoad stage for features (keybinds, new enum values, upgrades). Public Core API.

    /// <summary>
    /// Implement on a feature that must register something during SRML's PreLoad.
    /// Called for every discovered feature regardless of its config, so registrations
    /// (e.g. keybinds in the controls menu) always exist.
    /// </summary>
    public interface IPreLoadFeature
    {
        void PreLoad();
    }
}
