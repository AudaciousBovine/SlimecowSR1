using System;
using Newtonsoft.Json.Linq;

namespace Slimecow.Core.SettingsData
{
    // [CHANGED] Restructure (2026-11-25): split out of SettingTypes.cs; dead IsBound / LoadInitial removed; the doc
    // no longer describes its look (the settings menu decides that).

    /// <summary>
    /// A clickable action shown with the settings (e.g. open the vanilla Options window). Stores nothing, is never
    /// "changed" and has no default to reset to.
    /// </summary>
    public sealed class ActionSetting : Setting
    {
        private readonly Action _onClick;

        /// <param name="key">Unique key (not stored, but used to find the entry).</param>
        /// <param name="onClick">What clicking does. Null = nothing.</param>
        /// <param name="label">Display label. Null or empty = the key.</param>
        /// <param name="description">Tooltip text. Null = none.</param>
        /// <param name="category">Subtab. Null = none.</param>
        public ActionSetting(string key, Action onClick, string label, string description, string category)
            : base(key, label, description, category)
        {
            _onClick = onClick;
        }

        /// <summary>Runs the action. Exceptions are caught and logged.</summary>
        public void Invoke()
        {
            try { _onClick?.Invoke(); }
            catch (Exception e) { Log?.Error($"Setting '{Key}': action failed: {e}"); }
        }

        internal override bool Stored => false;
        public override bool IsDefault => true;
        public override void Reset() { }
        internal override bool PullFromGame(bool notify) => false;
        internal override JToken ToJson() => JValue.CreateNull();
        internal override bool TryLoad(JToken token, out string error) { error = null; return true; }
        internal override void ResetSilently() { }
    }
}
