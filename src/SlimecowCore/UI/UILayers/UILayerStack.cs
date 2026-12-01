using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using Slimecow.Core.Foundation;

namespace Slimecow.Core.UI
{
    // [CHANGED] 2026-11-26: new (Mistress's UI layers, docs/plan.md → "UI layers"). Menus are layers stacked on top of
    // what's open; nothing below is hidden or blocked. Opening puts a layer on top (or brings it to the front if it's
    // already open), clicking a lower layer brings it to the front, Esc (the game's cancel action) closes the top one.
    // [SOURCE] General desktop window-manager practice; BaseUI decompile (Esc = SRInput.PauseActions.cancel).
    // [PERFORMANCE] Draw orders are only rewritten when a layer opens, closes or comes to the front. A watcher runs per
    //               frame only while a layer is open: one key read, plus (with 2+ layers) one mouse-button read; on a
    //               press, one EventSystem raycast into reused buffers. No allocations per frame.
    //               [CHANGED] 2026-11-30: Changed is raised per open / close (GetInvocationList allocates a little:
    //               fine at that rate).

    /// <summary>The stack of open menu layers.</summary>
    public static class UILayerStack
    {
        private const string HostName = "Slimecow Layer Stack";
        private static readonly List<UIMenuLayer> Layers = new List<UIMenuLayer>(); // bottom → top
        private static Watcher _watcher;

        /// <summary>The top layer, or null when none is open.</summary>
        public static UIMenuLayer Top => Layers.Count > 0 ? Layers[Layers.Count - 1] : null;

        /// <summary>Number of open layers.</summary>
        public static int Count => Layers.Count;

        /// <summary>
        /// [CHANGED] 2026-11-30: raised after a layer opens or closes (not when one only comes to the front), e.g. for
        /// PauseScreen's Esc guard. Exceptions in handlers are logged, never thrown.
        /// </summary>
        public static event Action Changed;

        /// <summary>[CHANGED] 2026-11-30: closes every open layer, top first (e.g. when the game unpauses).</summary>
        public static void CloseAll()
        {
            while (Layers.Count > 0) Close(Top);
        }

        /// <summary>
        /// Opens the menu <paramref name="id"/> on top. If it's already open, brings it to the front and returns it
        /// (<paramref name="build"/> isn't called). Otherwise makes a layer canvas scaled like
        /// <paramref name="scaleFrom"/> (a game canvas; may be null) and calls <paramref name="build"/> to fill it;
        /// if that returns false or throws, the layer is removed again (logged) and null returned.
        /// </summary>
        public static UIMenuLayer OpenLayer(string id, Func<UIMenuLayer, bool> build, Canvas scaleFrom)
        {
            var existing = Find(id);
            if (existing != null) { BringToFront(existing); return existing; }

            var canvas = UILayerCanvas.Create("Slimecow Layer " + id, UIBand.Layers, scaleFrom);
            var layer = canvas.gameObject.AddComponent<UIMenuLayer>();
            layer.Id = id;
            layer.Canvas = canvas;
            Layers.Add(layer);
            Reorder();
            RaiseChanged();

            bool built;
            try { built = build != null && build(layer); }
            catch (Exception e) { Main.Log.Error($"UILayerStack: building '{id}' failed: " + e); built = false; }
            if (!built)
            {
                Main.Log.Warn($"UILayerStack: '{id}' couldn't be built; closed again.");
                Close(layer);
                return null;
            }
            if (Main.Log.DebugEnabled) Main.Log.Debug($"UILayerStack: opened '{id}' ({Layers.Count} open).");
            return layer;
        }

        /// <summary>The open layer with <paramref name="id"/>, or null.</summary>
        public static UIMenuLayer Find(string id)
        {
            for (int i = 0; i < Layers.Count; i++)
                if (Layers[i].Id == id) return Layers[i];
            return null;
        }

        /// <summary>Moves <paramref name="layer"/> to the top. No-op if it's already there or not open.</summary>
        public static void BringToFront(UIMenuLayer layer)
        {
            int index = Layers.IndexOf(layer);
            if (index < 0 || index == Layers.Count - 1) return;
            Layers.RemoveAt(index);
            Layers.Add(layer);
            Reorder();
            if (Main.Log.DebugEnabled) Main.Log.Debug($"UILayerStack: brought '{layer.Id}' to the front.");
        }

        /// <summary>Closes <paramref name="layer"/>: raises its Closed event, then destroys it. No-op if not open.</summary>
        public static void Close(UIMenuLayer layer)
        {
            if (layer == null || !Layers.Remove(layer)) return;
            layer.RaiseClosed();
            UnityEngine.Object.Destroy(layer.gameObject);
            Reorder();
            if (Main.Log.DebugEnabled) Main.Log.Debug($"UILayerStack: closed '{layer.Id}' ({Layers.Count} open).");
            RaiseChanged();
        }

        // A layer destroyed outside Close (e.g. with its scene): drop it without touching it further.
        internal static void Forget(UIMenuLayer layer)
        {
            if (!Layers.Remove(layer)) return;
            Reorder();
            RaiseChanged();
        }

        // [CHANGED] 2026-11-30: one throwing handler doesn't stop the others.
        private static void RaiseChanged()
        {
            var handlers = Changed;
            if (handlers == null) return;
            foreach (Action handler in handlers.GetInvocationList())
            {
                try { handler(); }
                catch (Exception e) { Main.Log.Error("UILayerStack: a Changed handler failed: " + e); }
            }
        }

        // Bottom layer at the band's first order, each next one a step higher (capped at the band's end). Switches the
        // watcher on while anything is open.
        private static void Reorder()
        {
            for (int i = 0; i < Layers.Count; i++)
            {
                int order = UILayerCanvas.LayersFirstOrder + i * UILayerCanvas.LayersStep;
                Layers[i].Canvas.sortingOrder = Mathf.Min(order, UILayerCanvas.LayersLastOrder);
            }
            EnsureWatcher();
            if (_watcher != null) _watcher.enabled = Layers.Count > 0;
        }

        private static void EnsureWatcher()
        {
            if (_watcher != null || Layers.Count == 0) return;
            var host = new GameObject(HostName);
            UnityEngine.Object.DontDestroyOnLoad(host);
            _watcher = host.AddComponent<Watcher>();
        }

        // The layer a press at the pointer lands on (top-most hit), or null.
        private static readonly List<RaycastResult> Hits = new List<RaycastResult>(); // reused
        private static PointerEventData _pointer;

        private static UIMenuLayer LayerUnderPointer()
        {
            var events = EventSystem.current;
            if (events == null) return null;
            if (_pointer == null || _pointer.currentInputModule == null) _pointer = new PointerEventData(events);
            _pointer.position = Input.mousePosition;
            events.RaycastAll(_pointer, Hits); // sorted top-most first
            var hit = Hits.Count > 0 ? Hits[0].gameObject : null;
            Hits.Clear();
            return hit != null ? hit.GetComponentInParent<UIMenuLayer>() : null;
        }

        /// <summary>Per frame while a layer is open: Esc closes the top layer, a press brings its layer to the front.</summary>
        // [CHANGED] 2026-11-29 (slice 4a): Menu Back closes the top layer too (Mistress's menu keys), and neither key
        // does while the player types (Esc leaving a text box shouldn't also close its window). The key is re-armed
        // whenever the watcher starts, ignoring one already held (the key that opened a menu mustn't close it).
        private sealed class Watcher : MonoBehaviour
        {
            private MenuKey _back;

            private void OnEnable() => _back = new MenuKey(MenuKeyLibrary.Back, ignoreHeld: true);

            private void Update()
            {
                try
                {
                    bool back = _back != null && _back.WasPressed(); // read every frame: it tracks the previous one
                    bool cancel = SRInput.PauseActions != null && SRInput.PauseActions.cancel.WasPressed;
                    if ((back || cancel) && !MenuKeyLibrary.TypingInTextField() && !UIKeySlot.IsListening) { Close(Top); return; }
                    if (Layers.Count < 2 || !Input.GetMouseButtonDown(0)) return;
                    var layer = LayerUnderPointer();
                    if (layer != null) BringToFront(layer);
                }
                catch (Exception e) { Main.Log.Error("UILayerStack: watcher failed: " + e); }
            }
        }
    }
}
