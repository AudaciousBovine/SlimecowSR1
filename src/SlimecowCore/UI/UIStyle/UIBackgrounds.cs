using System;
using UnityEngine;

namespace Slimecow.Core.UI
{
    // Which background picture to show (Mistress, 2026-11-27): every loading screen and every title visit shows a
    // random one. Picks a library name only; the caller loads it (UISpriteLibrary.LoadUncached) and frees it
    // (UISpriteLibrary.FreeWith / Free).
    // [CHANGED] 2026-11-27: loading screens are random too (Mistress; was the time of day). ForTimeOfDay stays for
    // the coming Options setting.
    // [CHANGED] 2026-11-27: new; the rules come back from the old MenuBackgrounds (Legacy/UI/MenuScene.cs): Day Sync
    // hours and Random without a repeat. Random now covers all 12 pictures, Gadgets included (Mistress).
    // [SOURCE] Our old MenuBackgrounds.
    // [PERFORMANCE] A clock read or one random number per pick; no allocations. Nothing per frame.

    /// <summary>Picks background pictures by name.</summary>
    public static class UIBackgrounds
    {
        // Local clock (Mistress): dawn 06–10, day 10–17, dusk 17–21, night 21–06.
        private const int DawnStart = 6, DayStart = 10, DuskStart = 17, NightStart = 21;

        private static string _lastRandom; // Random never repeats the previous pick

        /// <summary>The Home picture for the computer's current local time. Never null.</summary>
        public static string ForTimeOfDay()
        {
            int hour = DateTime.Now.Hour;
            if (hour >= DawnStart && hour < DayStart) return UISpriteLibrary.BgHomeDawn;
            if (hour >= DayStart && hour < DuskStart) return UISpriteLibrary.BgHomeDay;
            if (hour >= DuskStart && hour < NightStart) return UISpriteLibrary.BgHomeDusk;
            return UISpriteLibrary.BgHomeNight;
        }

        /// <summary>A random picture from all the backgrounds, never the same as the previous pick. Never null.</summary>
        public static string Random()
        {
            var all = UISpriteLibrary.Backgrounds;
            string pick;
            do pick = all[UnityEngine.Random.Range(0, all.Length)];
            while (pick == _lastRandom && all.Length > 1);
            _lastRandom = pick;
            return pick;
        }
    }
}
