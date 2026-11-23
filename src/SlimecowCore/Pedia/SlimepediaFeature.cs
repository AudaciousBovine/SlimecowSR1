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

        // [CHANGED] The map opens in the device (Mistress).
        // [SOURCE] Map decompile: the map key (Map.Update) and map data nodes (MapDataEntry, with the zone to reveal) both
        //          call Map.OpenMap(zone); the map key / close key call Map.CloseMap. No event or API for either, so
        //          prefixes on these two single entry points.
        // [PERFORMANCE] Only when the map is opened / closed.
        [HarmonyPatch(typeof(Map), nameof(Map.OpenMap))]
        private static class OpenMapPatch
        {
            // Opens the device on its Map tab; the game's own map if that fails (fail soft).
            private static bool Prefix(Map __instance, ZoneDirector.Zone unlockedZone)
            {
                try
                {
                    // Queued before the device borrows the map: its refresh plays the reveal, as vanilla's OpenMap does.
                    if (unlockedZone != ZoneDirector.Zone.NONE) __instance.mapUI.AddZoneToReveal(unlockedZone);
                    if (PediaWindow.OpenOnMap()) return false;
                    if (unlockedZone != ZoneDirector.Zone.NONE) __instance.mapUI.zonesToReveal.Remove(unlockedZone); // the original adds it
                    return true;
                }
                catch (Exception e)
                {
                    Main.Log.Error("Slimepedia: opening the map in the device failed, using the game's map: " + e);
                    return true;
                }
            }
        }

        [HarmonyPatch(typeof(Map), nameof(Map.CloseMap))]
        private static class CloseMapPatch
        {
            // While the device shows the map, the map / close key closes the device (which gives the map back).
            private static bool Prefix()
            {
                try
                {
                    if (PediaMap.Borrowing == null || PediaWindow.Current == null) return true;
                    PediaWindow.Current.Close();
                    return false;
                }
                catch (Exception e)
                {
                    Main.Log.Error("Slimepedia: closing the device from the map key failed: " + e);
                    return true;
                }
            }
        }
    }
}
