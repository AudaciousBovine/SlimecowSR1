using System;
using System.Collections.Generic;
using UnityEngine;

namespace SlimecowCore.UI.Kit
{
    // [CHANGED] Staggered entrance (Mistress): plays the intro of every active KitBounce below this object, in hierarchy
    // order (top to bottom in a column), each StepSeconds after the previous. Reusable for any group (menu columns,
    // the language selector, later e.g. save cards). See KitBounce.cs for the motion itself.
    // [SOURCE] General UI practice (staggered list entrances).
    // [PERFORMANCE] Play: one GetComponentsInChildren into a reused list; the motion is KitBounce's (only while moving).

    /// <summary>Plays the intros of the <see cref="KitBounce"/>s below it, one after another.</summary>
    public sealed class KitStagger : MonoBehaviour
    {
        /// <summary>Delay between two elements.</summary>
        public float StepSeconds = UiStyle.StaggerStep;
        /// <summary>Delay before the first element.</summary>
        public float StartDelay;
        /// <summary>Play whenever this object becomes active (e.g. each time the pause menu opens).</summary>
        public bool PlayOnEnable = true;

        private static readonly List<KitBounce> Items = new List<KitBounce>(); // reused
        private static readonly Predicate<KitBounce> IsSwitchedOff = b => !b.enabled || !b.gameObject.activeSelf;

        /// <summary>Adds a stagger to <paramref name="go"/> once (returns the existing one if present).</summary>
        public static KitStagger AddTo(GameObject go)
        {
            var stagger = go.GetComponent<KitStagger>();
            return stagger != null ? stagger : go.AddComponent<KitStagger>();
        }

        private void OnEnable() { if (PlayOnEnable) Play(); }

        /// <summary>Plays the entrance now (elements show at once when motion is off).</summary>
        public void Play()
        {
            // [CHANGED] Include objects still being switched on (Play may run from this object's OnEnable before its
            // children count as active); skip ones that are switched off themselves (hidden buttons, filtered tiles).
            GetComponentsInChildren(true, Items);
            Items.RemoveAll(IsSwitchedOff);
            if (Main.Log.DebugEnabled) Main.Log.Debug($"KitStagger '{name}': playing {Items.Count} intros."); // [CHANGED] diagnosis
            float delay = StartDelay;
            foreach (var item in Items)
            {
                item.PlayIntro(delay);
                delay += StepSeconds;
            }
            Items.Clear();
        }
    }
}
