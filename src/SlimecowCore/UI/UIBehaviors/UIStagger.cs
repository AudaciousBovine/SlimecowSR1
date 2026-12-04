using System;
using System.Collections.Generic;
using UnityEngine;

namespace Slimecow.Core.UI
{
    // Staggered entrance (Mistress): plays the intro of every UIBounce below this object, in hierarchy order (top to
    // bottom in a column), each StepSeconds after the previous. For elements that already exist (menu columns, the
    // language selector, ...); lists we build ourselves get the one-per-frame cascade instead (comes back later).
    // [CHANGED] Restructure (2026-11-26): was KitStagger; namespace SlimecowCore. PlayOnEnable is now off by default
    // (AddComponent runs OnEnable at once, before the caller can switch it off); Hide added, so elements already on
    // screen can wait hidden for the entrance.
    // [SOURCE] General UI practice (staggered list entrances).
    // [PERFORMANCE] Play / Hide: one GetComponentsInChildren into a reused list. The motion is UIBounce's (only while
    //               moving).

    /// <summary>Plays the intros of the <see cref="UIBounce"/>s below it, one after another.</summary>
    public sealed class UIStagger : MonoBehaviour
    {
        /// <summary>Default delay between two elements (Mistress: 0.04 s, steady at any frame rate).</summary>
        public const float DefaultStepSeconds = 0.04f;

        /// <summary>Delay between two elements.</summary>
        public float StepSeconds = DefaultStepSeconds;
        /// <summary>Delay before the first element.</summary>
        public float StartDelay;
        /// <summary>Play whenever this object becomes active (e.g. each time a pause menu opens). Off by default.</summary>
        public bool PlayOnEnable;

        private static readonly List<UIBounce> Items = new List<UIBounce>(); // reused

        // ---- Entrance order ([CHANGED] 2026-12-03, Mistress: footer and header buttons first, then tabs, then the body) --
        /// <summary>Pops in first (after the element the stagger is on): a window's header and footer buttons.</summary>
        public const int GroupFrame = 0;
        /// <summary>Pops in second: tabs.</summary>
        public const int GroupTabs = 1;
        /// <summary>Pops in last: everything else (the default).</summary>
        public const int GroupBody = 2;

        /// <summary>
        /// [CHANGED] 2026-12-03: every bounce at or below <paramref name="go"/> pops in with <paramref name="group"/>
        /// (<see cref="GroupFrame"/>, <see cref="GroupTabs"/>; unmarked = <see cref="GroupBody"/>), keeping hierarchy
        /// order within a group. The nearest mark above an element wins. Null-safe.
        /// </summary>
        public static void MarkGroup(GameObject go, int group)
        {
            if (go == null) return;
            var mark = go.GetComponent<GroupMark>();
            if (mark == null) mark = go.AddComponent<GroupMark>();
            mark.Group = group;
        }

        private sealed class GroupMark : MonoBehaviour
        {
            internal int Group;
        }

        // Reused: each item's group, then the sorted order.
        private static readonly List<int> Groups = new List<int>();
        private static readonly List<UIBounce> Sorted = new List<UIBounce>();
        private static readonly Predicate<UIBounce> IsSwitchedOff = b => !b.enabled || !b.gameObject.activeSelf;

        /// <summary>Adds a stagger to <paramref name="go"/> once (returns the existing one if present). Null-safe.</summary>
        public static UIStagger AddTo(GameObject go)
        {
            if (go == null) return null;
            var stagger = go.GetComponent<UIStagger>();
            return stagger != null ? stagger : go.AddComponent<UIStagger>();
        }

        private void OnEnable() { if (PlayOnEnable) Play(); }

        /// <summary>Hides every element in its intro start state until <see cref="Play"/>.</summary>
        public void Hide()
        {
            Collect();
            foreach (var item in Items) item.HideForIntro();
            Items.Clear();
        }

        /// <summary>
        /// Plays the entrance now (elements show at once when motion is off). Returns the delay the next element would
        /// get ([CHANGED] so a piece outside this object, e.g. the language selector, can follow in step).
        /// </summary>
        public float Play()
        {
            Collect();
            if (Main.Log.DebugEnabled) Main.Log.Debug($"UIStagger '{name}': playing {Items.Count} intros.");
            float delay = StartDelay;
            SortByGroup();
            foreach (var item in Items)
            {
                item.PlayIntro(delay); // a click during it hurries it (UIBounce.HurrySeconds)
                delay += StepSeconds;
            }
            Items.Clear();
            return delay;
        }

        // Stable: the stagger's own element first, then groups in order, hierarchy order inside each.
        // [PERFORMANCE] Per Play: one parent walk per element (stops at this object), reused lists, no sort allocation.
        private void SortByGroup()
        {
            Groups.Clear();
            bool any = false;
            foreach (var item in Items)
            {
                int group = item.transform == transform ? -1 : GroupOf(item.transform);
                if (group != GroupBody && group != -1) any = true;
                Groups.Add(group);
            }
            if (!any) { Groups.Clear(); return; } // nothing marked: hierarchy order as before
            Sorted.Clear();
            for (int g = -1; g <= GroupBody; g++)
                for (int i = 0; i < Items.Count; i++)
                    if (Groups[i] == g) Sorted.Add(Items[i]);
            Items.Clear();
            Items.AddRange(Sorted);
            Sorted.Clear();
            Groups.Clear();
        }

        private int GroupOf(Transform t)
        {
            for (; t != null && t != transform; t = t.parent)
            {
                var mark = t.GetComponent<GroupMark>();
                if (mark != null) return Mathf.Clamp(mark.Group, GroupFrame, GroupBody);
            }
            return GroupBody;
        }

        // Includes objects still being switched on (Play may run from this object's OnEnable before its children count
        // as active); skips ones that are switched off themselves (hidden buttons, filtered tiles).
        private void Collect()
        {
            GetComponentsInChildren(true, Items);
            Items.RemoveAll(IsSwitchedOff);
        }
    }
}
