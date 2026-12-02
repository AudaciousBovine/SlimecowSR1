using System;
using System.Collections.Generic;
using HarmonyLib;
using TMPro;
using Slimecow.Core.Lang;
using Achievement = AchievementsDirector.Achievement;
using BoolStat = AchievementsDirector.BoolStat;
using EnumStat = AchievementsDirector.EnumStat;
using IntStat = AchievementsDirector.IntStat;

namespace Slimecow.Core.SaveData
{
    // [CHANGED] 2026-12-02: new (Mistress, Career slice 6: Ranch achievements). Earns achievements per ranch with the
    // game's own goals:
    // - Counters: every achievement goal reads the career's counters from one model (ProfileAchievesModel's int / bool /
    //   enum dictionaries) or the per-save game model. When the game changes a career counter (AddToStat, SetStat,
    //   MaybeUpdateMaxStat, ResetStat), the same game method runs once more with the ranch's copy swapped in, so the
    //   ranch copy follows the game's own rules (adding, keeping the highest, daily resets, game-mode limits).
    // - Checks: the game queues the achievements a change affects and checks them in LateUpdate, only those the career
    //   lacks. Before it clears the queue we copy it; after, each queued achievement the ranch lacks is checked with the
    //   game's own tracker (Reached) while the ranch's counters are swapped in. Same game-mode rule as the game's award.
    // - Earned: stored in the ranch (RanchAchievements), +1 for the career's times earned (AchievementCounts), and when
    //   the career already had it, the game's own popup with a "Ranch Achievement" header (Mistress, option A; the look
    //   changes later). A new career earn shows the game's popup as usual.
    // Patches, because the game has no achievement events or hooks; none touches what the game itself awards.
    // [SOURCE] AchievementsDirector (AddToStat / SetStat / MaybeUpdateMaxStat / ResetStat / LateUpdate / AwardAchievement /
    //          MaybePopupNext), its Tracker classes, AchievementAwardUI.OnBundleAvailable (reflection, 2026-12-02).
    // [PERFORMANCE] Per career counter change: the game's own update once more on small dictionaries (no allocation).
    //               Per game check (end of a frame with queued achievements): one Reached per queued achievement the
    //               ranch lacks. Lists reused; nothing on frames without changes.

    /// <summary>Earns achievements per ranch, by the game's own goals.</summary>
    internal static class RanchAchievementTracker
    {
        private const string HarmonyId = "slimecow.core.ranchachievements";

        private static bool _mirroring;                 // the ranch counters are swapped in
        private static Dictionary<IntStat, int> _careerInts;
        private static Dictionary<BoolStat, bool> _careerBools;
        private static Dictionary<EnumStat, HashSet<Enum>> _careerEnums;

        private static readonly List<Achievement> Pending = new List<Achievement>();   // the game's queue, copied
        private static readonly List<bool> CareerHad = new List<bool>();               // per pending: career already had it
        private static readonly HashSet<Achievement> RanchPopups = new HashSet<Achievement>(); // popups to relabel

        /// <summary>Installs the patches (whole session). Call once from Main.PreLoad.</summary>
        internal static void Init()
        {
            var harmony = new Harmony(HarmonyId);
            foreach (var type in typeof(RanchAchievementTracker).GetNestedTypes(System.Reflection.BindingFlags.NonPublic))
                if (type.IsDefined(typeof(HarmonyPatch), false)) harmony.CreateClassProcessor(type).Patch();
            Main.Log.Debug("RanchAchievementTracker: patched.");
        }

        // ---- Swapping the ranch's counters in and out ---------------------------------------------------------------

        private static bool SwapIn(AchievementsDirector director)
        {
            var model = director?.profileAchievesModel;
            if (_mirroring || model == null || !RanchAchievements.Active) return false;
            _careerInts = model.intStatDict;
            _careerBools = model.boolStatDict;
            _careerEnums = model.enumStatDict;
            model.intStatDict = RanchAchievements.Ints;
            model.boolStatDict = RanchAchievements.Bools;
            model.enumStatDict = RanchAchievements.Enums;
            _mirroring = true;
            return true;
        }

        private static void SwapOut(AchievementsDirector director)
        {
            var model = director.profileAchievesModel;
            model.intStatDict = _careerInts;
            model.boolStatDict = _careerBools;
            model.enumStatDict = _careerEnums;
            _careerInts = null;
            _careerBools = null;
            _careerEnums = null;
            _mirroring = false;
        }

        // ---- Mirroring the career's counter changes (each runs the game's method once more on the ranch's copy) -----

        [HarmonyPatch(typeof(AchievementsDirector), nameof(AchievementsDirector.AddToStat), typeof(IntStat), typeof(int))]
        private static class AddIntPatch
        {
            private static void Postfix(AchievementsDirector __instance, IntStat stat, int amount)
            {
                if (!SwapIn(__instance)) return;
                try { __instance.AddToStat(stat, amount); }
                catch (Exception e) { Main.Log.Error("RanchAchievementTracker: mirroring a counter failed: " + e); }
                finally { SwapOut(__instance); }
            }
        }

        [HarmonyPatch(typeof(AchievementsDirector), nameof(AchievementsDirector.AddToStat), typeof(EnumStat), typeof(Enum))]
        private static class AddEnumPatch
        {
            private static void Postfix(AchievementsDirector __instance, EnumStat stat, Enum val)
            {
                if (!SwapIn(__instance)) return;
                try { __instance.AddToStat(stat, val); }
                catch (Exception e) { Main.Log.Error("RanchAchievementTracker: mirroring a counter failed: " + e); }
                finally { SwapOut(__instance); }
            }
        }

        [HarmonyPatch(typeof(AchievementsDirector), nameof(AchievementsDirector.SetStat), typeof(BoolStat))]
        private static class SetBoolPatch
        {
            private static void Postfix(AchievementsDirector __instance, BoolStat stat)
            {
                if (!SwapIn(__instance)) return;
                try { __instance.SetStat(stat); }
                catch (Exception e) { Main.Log.Error("RanchAchievementTracker: mirroring a counter failed: " + e); }
                finally { SwapOut(__instance); }
            }
        }

        [HarmonyPatch(typeof(AchievementsDirector), nameof(AchievementsDirector.MaybeUpdateMaxStat))]
        private static class MaxPatch
        {
            private static void Postfix(AchievementsDirector __instance, IntStat stat, int val)
            {
                if (!SwapIn(__instance)) return;
                try { __instance.MaybeUpdateMaxStat(stat, val); }
                catch (Exception e) { Main.Log.Error("RanchAchievementTracker: mirroring a counter failed: " + e); }
                finally { SwapOut(__instance); }
            }
        }

        [HarmonyPatch(typeof(AchievementsDirector), nameof(AchievementsDirector.ResetStat))]
        private static class ResetPatch
        {
            private static void Postfix(AchievementsDirector __instance, IntStat stat)
            {
                if (!SwapIn(__instance)) return;
                try { __instance.ResetStat(stat); }
                catch (Exception e) { Main.Log.Error("RanchAchievementTracker: mirroring a counter failed: " + e); }
                finally { SwapOut(__instance); }
            }
        }

        // ---- The ranch check, right after the game's ------------------------------------------------------------------

        [HarmonyPatch(typeof(AchievementsDirector), nameof(AchievementsDirector.LateUpdate))]
        private static class CheckPatch
        {
            // The game clears its queue when it checks: copy it first.
            private static void Prefix(AchievementsDirector __instance)
            {
                Pending.Clear();
                CareerHad.Clear();
                var queue = __instance.postUpdateAchievementChecks;
                if (!RanchAchievements.Active || queue == null || queue.Count == 0) return;
                foreach (var achievement in queue)
                {
                    if (RanchAchievements.Earned.Contains(achievement)) continue;
                    Pending.Add(achievement);
                    CareerHad.Add(__instance.HasAchievement(achievement));
                }
            }

            private static void Postfix(AchievementsDirector __instance)
            {
                if (Pending.Count == 0) return;
                if (__instance.postUpdateAchievementChecks.Count > 0) { Pending.Clear(); return; } // the game skipped this frame: so do we
                for (int i = 0; i < Pending.Count; i++)
                {
                    try { if (Allowed(__instance, Pending[i]) && ReachedByRanch(__instance, Pending[i])) Earn(__instance, Pending[i], CareerHad[i]); }
                    catch (Exception e) { Main.Log.Error($"RanchAchievementTracker: checking {Pending[i]} failed: {e}"); }
                }
                Pending.Clear();
            }
        }

        // The game's rule (AwardAchievement): a game mode may list achievements it excludes; no list = all allowed.
        // [CHANGED] 2026-12-02: it's an exclusion list (first version read it as allowed, so nothing was ever earned).
        private static bool Allowed(AchievementsDirector director, Achievement achievement)
        {
            var mode = SRSingleton<SceneContext>.Instance?.GameModel?.currGameMode;
            if (mode == null) return false;
            return !(director.GAME_MODE_ACHIEVEMENTS.TryGetValue(mode.Value, out var excluded) && excluded.Contains(achievement));
        }

        private static bool ReachedByRanch(AchievementsDirector director, Achievement achievement)
        {
            if (!director.trackers.TryGetValue(achievement, out var tracker) || !SwapIn(director)) return false;
            try { return tracker.Reached(); }
            finally { SwapOut(director); }
        }

        private static void Earn(AchievementsDirector director, Achievement achievement, bool careerHad)
        {
            RanchAchievements.Earned.Add(achievement);
            AchievementCounts.Add(CareerLibrary.Current, achievement);
            Main.Log.Debug($"RanchAchievementTracker: the ranch earned {achievement}{(careerHad ? " (career had it: ranch popup)" : "")}.");
            if (!careerHad) return; // the game's own popup shows for a new career earn
            RanchPopups.Add(achievement);
            director.MaybeShowPopup(achievement);
        }

        // ---- The popup's header for a ranch earn ------------------------------------------------------------------------

        // Runs when the popup fills in its texts (also on a language change): the header becomes "Ranch Achievement". The
        // header is the popup's other text (not its title); the game's translation on it is switched off, so it stays.
        [HarmonyPatch(typeof(AchievementAwardUI), nameof(AchievementAwardUI.OnBundleAvailable))]
        private static class PopupPatch
        {
            private static void Postfix(AchievementAwardUI __instance)
            {
                try
                {
                    if (!RanchPopups.Contains(__instance.idEntry)) return;
                    foreach (var text in __instance.GetComponentsInChildren<TMP_Text>(true))
                    {
                        if (text == __instance.titleText) continue;
                        foreach (var xlate in text.GetComponents<XlateText>()) xlate.enabled = false;
                        text.text = CoreUITexts.RanchAchievementHeader.Value;
                        RanchPopups.Remove(__instance.idEntry);
                        return;
                    }
                    Main.Log.Warn("RanchAchievementTracker: the achievement popup has no header text; shown unchanged.");
                }
                catch (Exception e) { Main.Log.Error("RanchAchievementTracker: relabelling the popup failed: " + e); }
            }
        }
    }
}
