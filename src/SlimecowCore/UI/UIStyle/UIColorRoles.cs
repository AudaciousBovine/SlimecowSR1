using UnityEngine;
using Slimecow.Core.SettingsData;

namespace Slimecow.Core.UI
{
    // [CHANGED] 2026-12-04: new (Mistress: more slime colours; docs/plan.md → "Slime roles": controls name their job, the
    // theme picks the colour). One place mapping a capsule button's job to its colour preset, so trying a colour on a
    // role is a one-line change here and a later theme setting can fill the same roles. Everything else (windows,
    // panels, checkboxes, controls, selected) still names its colour directly for now.
    // [SOURCE] Mistress's slime roles and her trial colours (2026-12-04).
    // [PERFORMANCE] A preset lookup per call; call when building, never per frame.

    /// <summary>The colour for each capsule button role.</summary>
    public static class UIColorRoles
    {
        /// <summary>Everyday actions (open a folder, a link, About / Manage DLC, settings action rows): Rock (trial).</summary>
        public static Color Action => ColorPresetLibrary.Get(ColorPresetLibrary.RockSlime);
        /// <summary>Moving on (Next, Travel To The Range, Create, a dialog's confirm): Gold (trial).</summary>
        public static Color Proceed => ColorPresetLibrary.Get(ColorPresetLibrary.GoldSlime);
        /// <summary>
        /// Stepping back (every window's Back, a dialog's cancel): Rock, the action colour ([CHANGED] 2026-12-04, Mistress:
        /// Back is an action; Tabby tried first).
        /// </summary>
        public static Color Back => ColorPresetLibrary.Get(ColorPresetLibrary.RockSlime);
        /// <summary>Changing something (Edit, its Save): Rad (trial).</summary>
        public static Color Edit => ColorPresetLibrary.Get(ColorPresetLibrary.RadSlime);
        /// <summary>Destroying or resetting (Delete, hold buttons, the Esc key): Boom.</summary>
        public static Color Danger => ColorPresetLibrary.Get(ColorPresetLibrary.BoomSlime);
    }
}
