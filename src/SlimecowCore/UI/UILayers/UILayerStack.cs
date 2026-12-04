using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using Slimecow.Core.Audio;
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
        /// <summary>
        /// [CHANGED] 2026-12-04 (Mistress: windows stayed open through Continue's loading): closes every open layer at
        /// once, top first: no exit bounce, no sound (a loading screen covers the screen). Their Closed events run as usual.
        /// </summary>
        public static void CloseAllNow()
        {
            if (Layers.Count == 0) return;
            int count = Layers.Count;
            while (Layers.Count > 0)
            {
                var layer = Layers[Layers.Count - 1];
                Layers.RemoveAt(Layers.Count - 1);
                try { layer.RaiseClosed(); }
                catch (Exception e) { Main.Log.Error($"UILayerStack: closing '{layer.Id}' failed: " + e); }
                if (layer != null) UnityEngine.Object.Destroy(layer.gameObject);
            }
            Reorder();
            RaiseChanged();
            Main.Log.Debug($"UILayerStack: closed all {count} layers at once (loading).");
        }

        // [CHANGED] 2026-12-03: one close sound for the lot (not one per layer at once).
        public static void CloseAll()
        {
            bool sound = true;
            while (Layers.Count > 0) { CloseLayer(Top, sound); sound = false; }
        }

        /// <summary>
        /// Opens the menu <paramref name="id"/> on top. If it's already open, brings it to the front and returns it
        /// (<paramref name="build"/> isn't called). Otherwise makes a layer canvas scaled like
        /// <paramref name="scaleFrom"/> (a game canvas; may be null) and calls <paramref name="build"/> to fill it;
        /// if that returns false or throws, the layer is removed again (logged) and null returned.
        /// </summary>
        public static UIMenuLayer OpenLayer(string id, Func<UIMenuLayer, bool> build, Canvas scaleFrom)
        {
            if (CloseIfSameOpener(id)) return null; // [CHANGED] 2026-12-04: its own button closes it again
            var existing = Find(id);
            if (existing != null) { BringToFront(existing); return existing; }

            var layer = NewLayer(id, build, scaleFrom);
            // [CHANGED] 2026-12-04 (Mistress, placement + closing): the button that opened it (UIWindow opens it beside that)
            // and its parent: the layer that button is in (none for the main / pause menu's buttons); with no button,
            // the layer on top. Closing a parent closes its children.
            layer.Opener = _opener != null ? _opener : PressedButton();
            layer.Parent = layer.Opener != null ? layer.Opener.GetComponentInParent<UIMenuLayer>() : Top;
            Layers.Add(layer);
            Reorder();
            RaiseChanged();
            if (!TryBuild(layer)) return null;
            if (Main.Log.DebugEnabled) Main.Log.Debug($"UILayerStack: opened '{id}' ({Layers.Count} open).");
            return layer;
        }

        private static UIMenuLayer NewLayer(string id, Func<UIMenuLayer, bool> build, Canvas scaleFrom)
        {
            var canvas = UILayerCanvas.Create("Slimecow Layer " + id, UIBand.Layers, scaleFrom);
            var layer = canvas.gameObject.AddComponent<UIMenuLayer>();
            layer.Id = id;
            layer.Canvas = canvas;
            layer.Build = build;
            layer.ScaleFrom = scaleFrom;
            return layer;
        }

        // Builds the layer's menu; if that fails or throws it's closed again (logged). Returns whether it's built.
        private static bool TryBuild(UIMenuLayer layer)
        {
            bool built;
            try { built = layer.Build != null && layer.Build(layer); }
            catch (Exception e) { Main.Log.Error($"UILayerStack: building '{layer.Id}' failed: " + e); built = false; }
            if (built) return true;
            Main.Log.Warn($"UILayerStack: '{layer.Id}' couldn't be built; closed again.");
            Close(layer);
            return false;
        }

        // ---- Rebuilding ([CHANGED] 2026-12-01, Mistress: every open menu updates live on a language change) -----------
        // Each open layer is replaced, bottom to top, by a fresh one built by the same menu object (so it keeps its own
        // state), at the same place in the stack. The old one's Closed runs with IsRebuilding set (owners skip what a real
        // close does). Windows moved by dragging keep their place.
        // [PERFORMANCE] Like opening the open menus again, once per language switch / reload. Nothing otherwise.

        static UILayerStack() => LanguageLibrary.LanguageChanged += RebuildAll; // whole session

        /// <summary>Rebuilds every open layer in place (e.g. after a language change).</summary>
        public static void RebuildAll()
        {
            if (Layers.Count == 0) return;
            var open = new List<UIMenuLayer>(Layers);
            foreach (var layer in open) Rebuild(layer);
            Main.Log.Debug($"UILayerStack: rebuilt {open.Count} open layers.");
        }

        /// <summary>
        /// [CHANGED] 2026-12-01: rebuilds one open layer in place (its menu builds again, keeping its own state; dragged
        /// windows stay). No-op if it isn't open.
        /// </summary>
        public static void Rebuild(UIMenuLayer old)
        {
            int index = Layers.IndexOf(old);
            if (index < 0 || old.Build == null) return;
            var places = Places(old.Content);
            old.IsRebuilding = true;
            old.RaiseClosed();
            Layers.RemoveAt(index);
            UnityEngine.Object.Destroy(old.gameObject);

            var layer = NewLayer(old.Id, old.Build, old.ScaleFrom);
            layer.Opener = old.Opener;
            layer.Parent = old.Parent;
            foreach (var other in Layers) if (other.Parent == old) other.Parent = layer; // children keep their parent
            Layers.Insert(index, layer);
            Reorder();
            if (TryBuild(layer)) Restore(layer.Content, places);
        }

        // The positions of a layer's top parts (its window, moved by dragging), in order. By order, not name: a window is
        // named after its title, which a language change changes.
        private static List<Vector2> Places(RectTransform content)
        {
            var places = new List<Vector2>();
            foreach (Transform child in content)
                places.Add(child is RectTransform rect ? rect.anchoredPosition : Vector2.zero);
            return places;
        }

        private static void Restore(RectTransform content, List<Vector2> places)
        {
            int count = Mathf.Min(places.Count, content.childCount);
            for (int i = 0; i < count; i++)
                if (content.GetChild(i) is RectTransform rect) rect.anchoredPosition = places[i];
        }

        /// <summary>
        /// [CHANGED] 2026-12-01 (Mistress: a menu button closes its window when it's already open): closes the layer
        /// <paramref name="id"/> if it's open, otherwise calls <paramref name="open"/>.
        /// </summary>
        public static void Toggle(string id, Action open) => Toggle(id, open, null);

        /// <summary>
        /// [CHANGED] 2026-12-04 (Mistress: a main menu window opens beside its button): like
        /// <see cref="Toggle(string, Action)"/>; a layer it opens remembers <paramref name="opener"/> (the button), and its
        /// window is placed beside it (UIWindow).
        /// </summary>
        public static void Toggle(string id, Action open, RectTransform opener)
        {
            var layer = Find(id);
            if (layer != null) { Close(layer); return; }
            _opener = opener;
            try { open?.Invoke(); }
            finally { _opener = null; }
        }

        private static RectTransform _opener; // only while Toggle's open runs

        /// <summary>
        /// [CHANGED] 2026-12-04 (Mistress: a button that opened a window closes it again, everywhere): when the layer
        /// <paramref name="id"/> is open and the button being pressed now is the one that opened it, closes it and returns
        /// true. OpenLayer does this itself; call it first where a menu closes its old copy before opening (pickers).
        /// </summary>
        public static bool CloseIfSameOpener(string id)
        {
            var existing = Find(id);
            if (existing == null || existing.Opener == null) return false;
            var pressed = _opener != null ? _opener : PressedButton();
            if (pressed != existing.Opener) return false;
            Close(existing);
            return true;
        }

        private static readonly List<UIMenuLayer> Moving = new List<UIMenuLayer>(); // reused by BringToFront

        // True when ancestor opened layer (or one of its children did, and so on).
        private static bool IsDescendant(UIMenuLayer layer, UIMenuLayer ancestor)
        {
            for (var p = layer.Parent; p != null; p = p.Parent) if (p == ancestor) return true;
            return false;
        }

        // [CHANGED] 2026-12-04 (Mistress: a window opens beside the button that opened it): the button just used. A menu
        // key's press selects it until after its click; a mouse click isn't kept selected (the game's input module
        // deselects it), so for the mouse it's the button under the pointer while it's released (the click's frame).
        // [PERFORMANCE] Only when a layer opens: at most one EventSystem raycast into the reused buffer.
        private static RectTransform PressedButton()
        {
            var events = EventSystem.current;
            if (events == null) return null;
            var go = events.currentSelectedGameObject;
            if (go != null && go.activeInHierarchy && go.GetComponent<UnityEngine.UI.Selectable>() != null)
                return go.transform as RectTransform;
            if (!Input.GetMouseButtonUp(0) && !Input.GetMouseButtonDown(0)) return null;
            if (_pointer == null || _pointer.currentInputModule == null) _pointer = new PointerEventData(events);
            _pointer.position = Input.mousePosition;
            events.RaycastAll(_pointer, Hits); // top-most first
            var hit = Hits.Count > 0 ? Hits[0].gameObject : null;
            Hits.Clear();
            var button = hit != null ? hit.GetComponentInParent<UnityEngine.UI.Selectable>() : null;
            return button != null ? button.transform as RectTransform : null;
        }

        /// <summary>
        /// [CHANGED] 2026-12-03 (Mistress): <paramref name="button"/> toggles the layer <paramref name="id"/> (see
        /// <see cref="Toggle"/>), so its press sound stays quiet while that layer is open: the close sound plays instead.
        /// Call once per button. Null-safe.
        /// </summary>
        public static void QuietPressWhileOpen(Component button, string id)
        {
            if (button != null) SoundEffectTrigger.QuietPressWhen(button.gameObject, () => Find(id) != null);
        }

        /// <summary>The open layer with <paramref name="id"/>, or null.</summary>
        public static UIMenuLayer Find(string id)
        {
            for (int i = 0; i < Layers.Count; i++)
                if (Layers[i].Id == id) return Layers[i];
            return null;
        }

        /// <summary>Moves <paramref name="layer"/> to the top. No-op if it's already there or not open.</summary>
        // [CHANGED] 2026-12-04 (Mistress: a child window dropped behind its parent when the parent's button was clicked,
        // then closed back there): its child windows come along and stay above it, in their order.
        public static void BringToFront(UIMenuLayer layer)
        {
            int index = Layers.IndexOf(layer);
            if (index < 0 || index == Layers.Count - 1) return;
            Layers.RemoveAt(index);
            Moving.Clear();
            foreach (var other in Layers) if (IsDescendant(other, layer)) Moving.Add(other); // in their order
            foreach (var child in Moving) Layers.Remove(child);
            Layers.Add(layer);
            Layers.AddRange(Moving); // children (and theirs) above it
            Moving.Clear();
            Reorder();
            if (Main.Log.DebugEnabled) Main.Log.Debug($"UILayerStack: brought '{layer.Id}' to the front.");
        }

        /// <summary>
        /// Closes <paramref name="layer"/>: takes it off the stack at once, raises its Closed event, then destroys it.
        /// No-op if not open. [CHANGED] 2026-12-03 (Mistress): its window bounces away first (see <see cref="PlayExit"/>).
        /// </summary>
        public static void Close(UIMenuLayer layer) => CloseLayer(layer, sound: true);

        // [CHANGED] 2026-12-03 (Mistress): the window close sound plays with the exit bounce.
        private static void CloseLayer(UIMenuLayer layer, bool sound)
        {
            if (layer == null || !Layers.Contains(layer)) return;
            // [CHANGED] 2026-12-04 (Mistress): its child windows close with it (top first), with the one close sound.
            for (int i = Layers.Count - 1; i >= 0; i--)
                if (i < Layers.Count && Layers[i] != layer && Layers[i].Parent == layer) CloseLayer(Layers[i], sound: false);
            if (!Layers.Remove(layer)) return;
            layer.RaiseClosed();
            if (sound) SoundEffectLibrary.Play(SoundEffectLibrary.WindowClose);
            PlayExit(layer);
            Reorder();
            if (Main.Log.DebugEnabled) Main.Log.Debug($"UILayerStack: closed '{layer.Id}' ({Layers.Count} open).");
            RaiseChanged();
        }

        // [CHANGED] 2026-12-03 (Mistress: menus bounce away like Play): the window (a direct child of the layer with a
        // UIBounce; every menu's window has its intro one) grows a little, then shrinks and fades; the layer is
        // destroyed when that ends. It's already off the stack, so Esc, keys and Changed see it closed at once, and the
        // fading window lets clicks through. Without a window bounce (or with motion off) it goes at once.
        // [SOURCE] UIBounce.PlayOutro (the title's Play).
        // [PERFORMANCE] One short coroutine per close (~0.23 s); a child scan of the layer's direct children.
        private static void PlayExit(UIMenuLayer layer)
        {
            var go = layer.gameObject;
            UIBounce window = null;
            var root = layer.transform;
            for (int i = 0; i < root.childCount && window == null; i++) window = root.GetChild(i).GetComponent<UIBounce>();
            if (window == null) { UnityEngine.Object.Destroy(go); return; }
            window.PlayOutro(() => { if (go != null) UnityEngine.Object.Destroy(go); }, bounceFirst: true);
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

        // [CHANGED] 2026-12-02: the layer's own Menu Back handling (UIMenuLayer.BackOverride), fail soft.
        private static bool HandledBack(UIMenuLayer layer)
        {
            if (layer == null || layer.BackOverride == null) return false;
            try { return layer.BackOverride(); }
            catch (Exception e) { Main.Log.Error($"UILayerStack: '{layer.Id}' failed to handle Menu Back: " + e); return false; }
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
                    if ((back || cancel) && !MenuKeyLibrary.TypingInTextField() && !UIKeySlot.IsListening)
                    {
                        // [CHANGED] 2026-12-02: Menu Back asks the top layer first (e.g. a page back); Esc always closes
                        // [CHANGED] 2026-12-03 (Mistress: Q clicks like E): Menu Back is the Back button's key, so it
                        // clicks; when it closes the window the close sound takes over (SoundEffectLibrary's close rule).
                        if (back && !cancel) SoundEffectLibrary.Play(SoundEffectLibrary.ButtonClick);
                        if (back && !cancel && HandledBack(Top)) return;
                        Close(Top);
                        return;
                    }
                    if (Layers.Count < 2 || !Input.GetMouseButtonDown(0)) return;
                    var layer = LayerUnderPointer();
                    if (layer != null) BringToFront(layer);
                }
                catch (Exception e) { Main.Log.Error("UILayerStack: watcher failed: " + e); }
            }
        }
    }
}
