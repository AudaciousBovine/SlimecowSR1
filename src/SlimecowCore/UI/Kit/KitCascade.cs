using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace SlimecowCore.UI.Kit
{
    // [CHANGED] Builds a list's items one per frame, each popping in with the button bounce (Mistress: instead of
    // pre-building, "make things animate and pop in one by one"). The build cost is spread over frames and the list
    // looks deliberate. Reusable: Slimepedia grid, Achievements, Save Manager cards, Settings pages.
    // - Items are queued as build functions; the first is built on the next frame, then one per frame (the rhythm is
    //   the build speed, Mistress's choice).
    // - Each built item gets a KitBounce and plays its intro (shown at once when Menu Animations is off, or when the
    //   item is inactive, e.g. filtered out).
    // - Clear() drops what's still queued (e.g. a category switch); Finish() builds the rest at once.
    // [SOURCE] General UI practice (staggered list entrances); KitBounce intro.
    // [PERFORMANCE] One item built per frame while the queue has items; nothing afterwards.

    /// <summary>A one-per-frame build queue with pop-in. Owned by a MonoBehaviour that runs it.</summary>
    public sealed class KitCascade
    {
        private readonly MonoBehaviour _host;
        private readonly Queue<Func<GameObject>> _queue = new Queue<Func<GameObject>>();
        private Coroutine _running;

        /// <param name="host">Runs the cascade (must stay active while it builds).</param>
        public KitCascade(MonoBehaviour host) { _host = host; }

        /// <summary>
        /// [CHANGED] False: items only get the pop-in, no hover / press bounce afterwards (e.g. settings rows, which
        /// aren't buttons). True by default.
        /// </summary>
        public bool HoverBounce = true;

        /// <summary>True while items are still queued.</summary>
        public bool Busy => _queue.Count > 0;

        /// <summary>
        /// Queues an item. <paramref name="build"/> creates it and returns its root (null = nothing to animate).
        /// </summary>
        public void Add(Func<GameObject> build)
        {
            _queue.Enqueue(build);
            if (_running == null && _host != null && _host.isActiveAndEnabled) _running = _host.StartCoroutine(Run());
        }

        /// <summary>Drops everything still queued (already built items stay).</summary>
        public void Clear()
        {
            _queue.Clear();
            if (_running != null && _host != null) _host.StopCoroutine(_running);
            _running = null;
        }

        /// <summary>Builds everything still queued now, without the pop (e.g. when the items are needed at once).</summary>
        public void Finish()
        {
            while (_queue.Count > 0) BuildNext(false);
        }

        private IEnumerator Run()
        {
            yield return null; // the first item on the next frame: the opening frame stays light
            while (_queue.Count > 0)
            {
                BuildNext(true);
                yield return null;
            }
            _running = null;
        }

        private void BuildNext(bool pop)
        {
            var build = _queue.Dequeue();
            try
            {
                var item = build();
                if (item == null || !pop) return;
                var bounce = KitBounce.AddTo(item);
                if (!HoverBounce) bounce.HoverScale = bounce.PressScale = 1f;
                bounce.PlayIntro(0f);
            }
            catch (Exception e) { Main.Log.Error("KitCascade: building an item failed: " + e); }
        }
    }
}
