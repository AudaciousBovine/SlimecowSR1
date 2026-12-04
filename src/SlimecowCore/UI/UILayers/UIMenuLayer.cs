using System;
using UnityEngine;

namespace Slimecow.Core.UI
{
    // [CHANGED] 2026-11-26: new (Mistress's UI layers, docs/plan.md → "UI layers"). One open menu: sits on the root of
    // its own canvas (made by UILayerStack.Open) and is closed through the stack, never destroyed directly.
    // [SOURCE] General desktop window-manager practice.
    // [PERFORMANCE] No Update; only reacts to Close / destroy.

    /// <summary>An open menu layer in the <see cref="UILayerStack"/>. Build menu content under <see cref="Content"/>.</summary>
    public sealed class UIMenuLayer : MonoBehaviour
    {
        /// <summary>The menu's id (one layer per id: opening it again brings it to the front).</summary>
        public string Id { get; internal set; }

        /// <summary>The layer's own canvas (its draw order is set by the stack).</summary>
        public Canvas Canvas { get; internal set; }

        /// <summary>The full-screen area to build the menu in (the canvas root).</summary>
        public RectTransform Content => (RectTransform)transform;

        /// <summary>
        /// [CHANGED] 2026-12-01 (Mistress: texts update live on a language change): true while this layer is being
        /// replaced by a rebuilt copy (its Closed handlers run). Owners then only undo their subscriptions and skip what a
        /// real close does (saving, closing other windows, cancelling a question): the menu stays open.
        /// </summary>
        public bool IsRebuilding { get; internal set; }

        /// <summary>
        /// [CHANGED] 2026-12-02 (Mistress: in the New Game window Q steps back a page): asked first when Menu Back (Q) is
        /// pressed while this layer is on top; returns true when it handled the key (the layer then stays open). Null or
        /// false: the stack closes the layer as usual. Esc always closes. Exceptions are logged; the layer then closes.
        /// </summary>
        public Func<bool> BackOverride;

        /// <summary>How the layer was built (the stack calls it again to rebuild); the canvas it scales like.</summary>
        internal Func<UIMenuLayer, bool> Build;
        internal Canvas ScaleFrom;

        /// <summary>
        /// [CHANGED] 2026-12-04 (Mistress: window placement): the main menu button that opened it (its window opens beside
        /// it), or null. Set by <see cref="UILayerStack.Toggle(string, Action, RectTransform)"/>.
        /// </summary>
        internal RectTransform Opener;
        /// <summary>[CHANGED] 2026-12-04: the layer that was on top when it opened (its window opens as that one's child), or null.</summary>
        internal UIMenuLayer Parent;

        /// <summary>
        /// Raised once when the layer closes (before its objects are destroyed): owners unsubscribe / clean up here.
        /// Exceptions in handlers are logged, never thrown.
        /// </summary>
        public event Action<UIMenuLayer> Closed;

        /// <summary>Closes this layer (same as <see cref="UILayerStack.Close"/>).</summary>
        public void Close() => UILayerStack.Close(this);

        internal void RaiseClosed()
        {
            var handlers = Closed;
            Closed = null;
            if (handlers == null) return;
            try { handlers(this); }
            catch (Exception e) { Main.Log.Error($"UIMenuLayer '{Id}': a Closed handler failed: " + e); }
        }

        // Destroyed some other way (e.g. a scene change took it): the stack forgets it.
        private void OnDestroy() => UILayerStack.Forget(this);
    }
}
