using System;
using HarmonyLib;
using UnityEngine;

namespace SlimecowCore.Pedia
{
    // [CHANGED] Slimecow's Slimepedia (Mistress): the rancher's interface device replaces the game's Slimepedia window.
    // [SOURCE] PediaDirector decompile: every opening (the Slimepedia key in PediaDirector.Update, the "new entry"
    //          popups, the ranch house terminal) goes through ShowPedia(id), which instantiates pediaPanelPrefab and
    //          stores it in pediaUiObject (IsPediaOpen). There is no event or API for it, so a Harmony prefix on that
    //          single method is the least invasive hook (approved by Mistress).
    // [PERFORMANCE] Only when the Slimepedia opens.

    /// <summary>Opens <see cref="PediaWindow"/> instead of the game's Slimepedia. Always on (no vanilla fallback).</summary>
    internal sealed class SlimepediaFeature : FeatureBase
    {
        public override string Name => "Slimepedia";
        public override bool ConfigEnabled => true; // Mistress: no "use vanilla" setting

        [HarmonyPatch(typeof(PediaDirector), nameof(PediaDirector.ShowPedia))]
        private static class ShowPediaPatch
        {
            // Opens ours and tells the director it's open; on any failure the game's own window opens (fail soft).
            private static bool Prefix(PediaDirector __instance, PediaDirector.Id pediaId, ref GameObject __result)
            {
                try
                {
                    var window = PediaWindow.Open(pediaId);
                    if (window == null) return true;
                    __instance.pediaUiObject = window.gameObject;
                    __result = window.gameObject;
                    return false;
                }
                catch (Exception e)
                {
                    Main.Log.Error("Slimepedia: opening the device failed, using the game's window: " + e);
                    return true;
                }
            }
        }
    }
}
