using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Slimecow.Core.UI
{
    // Springy "button feel" for anything that gets pointer events (Mistress): grows a little on hover / keyboard
    // select, shrinks while pressed, with a damped spring (a slight overshoot, then it settles). Can also play an
    // intro (fade in while growing from IntroScale; UIStagger plays a group's intros one after another).
    // Scale goes on the object's own localScale (relative to its scale when first used); layouts ignore scale, so
    // neighbours don't move. The fade uses a CanvasGroup's alpha only (only the outro turns clicks off, and switching off
    // turns them back on). Hover / press need a
    // raycast-target graphic under a canvas with a GraphicRaycaster.
    // [CHANGED] Restructure (2026-11-26): was KitBounce; namespace SlimecowCore. Sizes live here (were UiStyle.Bounce*).
    // The intro is back (Mistress, for the title buttons' stagger). [CHANGED] 2026-11-26: the visibility check and
    // Lift are back too (with scroll lists; Mistress: no clipping); the leftovers file is empty of them now. The rest size is read when first used, not in Awake (Awake hasn't run on
    // an object that isn't switched on yet, which would have made its rest size 0).
    // [SOURCE] General UI practice (spring easing, staggered entrances); Unity EventSystem pointer / select events.
    // [PERFORMANCE] A coroutine runs only while it moves and stops once settled: idle cost is zero. One small
    // allocation (the coroutine) per start. Waits and fades count capped frame steps (unscaled: works while paused).

    /// <summary>Hover / press bounce, intro and one-off jiggle. Add with <see cref="AddTo"/>; tune per use.</summary>
    public sealed class UIBounce : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler,
        IPointerUpHandler, ISelectHandler, IDeselectHandler
    {
        /// <summary>Default size while hovered or selected (Mistress).</summary>
        public const float DefaultHoverScale = 1.05f;
        /// <summary>Default size while pressed (Mistress).</summary>
        public const float DefaultPressScale = 0.95f;
        /// <summary>Default size an intro grows from (Mistress).</summary>
        public const float DefaultIntroScale = 0.9f;
        /// <summary>Default length of an intro's fade-in, in seconds (Mistress).</summary>
        public const float DefaultIntroFadeSeconds = 0.15f;

        /// <summary>Size while hovered or selected (1 = rest size).</summary>
        public float HoverScale = DefaultHoverScale;
        /// <summary>Size while pressed.</summary>
        public float PressScale = DefaultPressScale;
        /// <summary>Size an intro grows from.</summary>
        public float IntroScale = DefaultIntroScale;
        /// <summary>Length of an intro's fade-in (seconds).</summary>
        public float IntroFadeSeconds = DefaultIntroFadeSeconds;
        /// <summary>Spring damping: lower = more wobbles before it settles (default: UIMotion.Damping).</summary>
        public float Damping = UIMotion.Damping;
        /// <summary>
        /// Slime wobble (squash and stretch, Mistress): while moving, height and width swing opposite ways by the
        /// spring's speed × this (0 = off, uniform scale). At rest the shape is always normal.
        /// </summary>
        public float Wobble;

        /// <summary>
        /// [CHANGED] Draw above clipping (scroll lists) while enlarged, e.g. cards or buttons in a list, so the bounce
        /// isn't cut off at the list's edge. Off by default.
        /// </summary>
        public bool Lift;

        private Vector3 _baseScale;
        private bool _hasBase;
        private float _scale = 1f, _velocity;
        private bool _hover, _selected, _pressed;
        private Coroutine _running;
        private bool _runOnEnable;
        private float _jiggleDelay = -1f, _jigglePush; // delay >= 0: a jiggle is waiting
        private float _introWait = -1f;                // >= 0: an intro is waiting (hidden)
        private float _introTime = -1f;                // >= 0: an intro is fading in
        private CanvasGroup _fade;

        /// <summary>Adds a bounce to <paramref name="go"/> once (returns the existing one if present). Null-safe.</summary>
        public static UIBounce AddTo(GameObject go)
        {
            if (go == null) return null;
            var bounce = go.GetComponent<UIBounce>();
            return bounce != null ? bounce : go.AddComponent<UIBounce>();
        }

        /// <summary>
        /// [CHANGED] 2026-11-26: a bounce for the entrance only (pops in with a UIStagger) that doesn't react to hover
        /// or press, for parts that aren't buttons (windows, info cards). Null-safe.
        /// </summary>
        // [CHANGED] 2026-12-02 (Mistress: Manage DLC / About didn't react to hover): an element that already bounces (a
        // button) keeps its hover / press; it pops in with a UIStagger all the same. The Settings rows call this for
        // every row, and an action row is the button itself.
        public static UIBounce AddIntroOnly(GameObject go)
        {
            if (go == null) return null;
            var existing = go.GetComponent<UIBounce>();
            if (existing != null) return existing;
            var bounce = go.AddComponent<UIBounce>();
            bounce.HoverScale = bounce.PressScale = 1f;
            return bounce;
        }

        // ---- Hurry ([CHANGED] 2026-12-03, Mistress: a click or key during a cascade finishes it in 0.1 s) ---------------
        // Every intro or jiggle waiting to start (cascades, the title entrance, …) is listed; one shared watcher runs
        // while any waits and, on a click or key press, spreads the waits left over HurrySeconds, keeping their order.
        // The click that started them (same frame) doesn't count.
        // [PERFORMANCE] Only while something waits (well under a second at a time): one Input.anyKeyDown read per frame
        //               and a walk over the waiting list (tens). Nothing otherwise.

        /// <summary>How long the rest of a cascade takes once the player clicks or presses a key during it.</summary>
        public const float HurrySeconds = 0.1f;
        private static readonly List<UIBounce> HurryList = new List<UIBounce>();
        private static int _waitingSince = -1;
        private static HurryWatcher _hurry;

        private static void WaitingForHurry(UIBounce bounce)
        {
            if (!HurryList.Contains(bounce)) HurryList.Add(bounce);
            _waitingSince = Time.frameCount;
            if (_hurry == null)
            {
                var host = new GameObject("Slimecow UI Hurry");
                DontDestroyOnLoad(host);
                _hurry = host.AddComponent<HurryWatcher>();
            }
            _hurry.enabled = true;
        }

        private bool IsWaiting => _introWait > 0f || _jiggleDelay > 0f;

        private static void HurryAll()
        {
            float longest = 0f;
            foreach (var b in HurryList)
                if (b != null) longest = Mathf.Max(longest, Mathf.Max(b._introWait, b._jiggleDelay));
            if (longest <= HurrySeconds) return;
            float scale = HurrySeconds / longest;
            foreach (var b in HurryList)
            {
                if (b == null) continue;
                if (b._introWait > 0f) b._introWait *= scale;
                if (b._jiggleDelay > 0f) b._jiggleDelay *= scale;
            }
        }

        private sealed class HurryWatcher : MonoBehaviour
        {
            private void Update()
            {
                HurryList.RemoveAll(b => b == null || !b.IsWaiting);
                if (HurryList.Count == 0) { enabled = false; return; }
                if (!Input.anyKeyDown || Time.frameCount == _waitingSince) return;
                HurryAll();
                HurryList.Clear();
                enabled = false;
            }
        }

        /// <summary>
        /// [CHANGED] 2026-12-03 (hold to confirm): shows it pressed (shrunk to <see cref="PressScale"/>) or lets go, e.g.
        /// while a key is held. Pointer presses still work on their own.
        /// </summary>
        public void SetPressed(bool pressed)
        {
            if (_pressed == pressed) return;
            _pressed = pressed;
            Retarget();
        }

        // [CHANGED] Hover / press / select only animate a fully visible element (Mistress: one half scrolled under a
        // list's edge bounced and lifted out over the frame). Leaving always resets.
        public void OnPointerEnter(PointerEventData e) { if (!FullyVisible()) return; _hover = true; Retarget(); }
        public void OnPointerExit(PointerEventData e) { _hover = false; _pressed = false; Retarget(); }
        public void OnPointerDown(PointerEventData e) { if (!FullyVisible()) return; _pressed = true; Retarget(); }
        public void OnPointerUp(PointerEventData e) { _pressed = false; Retarget(); }
        public void OnSelect(BaseEventData e) { if (!FullyVisible()) return; _selected = true; Retarget(); }
        public void OnDeselect(BaseEventData e) { _selected = false; Retarget(); }

        /// <summary>
        /// A one-off wobble (Mistress: the logo at startup): pushes the spring without changing its target, so it
        /// squashes first (smaller, and shorter / wider with <see cref="Wobble"/>), springs back up and settles where
        /// it was. <paramref name="strength"/> is the push in scale per second (~0.5 is a hover's speed); negative
        /// stretches first. <paramref name="delay"/> (seconds) waits first, holding still. If the object isn't
        /// switched on yet, it starts once it is. Ignored while motion is off.
        /// </summary>
        public void Jiggle(float strength, float delay = 0f)
        {
            if (!UIMotion.Enabled) return;
            _jigglePush = strength;
            _jiggleDelay = Mathf.Max(0f, delay);
            if (_jiggleDelay > 0f) WaitingForHurry(this);
            Run();
        }

        /// <summary>
        /// [CHANGED] Hides it in the intro's start state (invisible, at <see cref="IntroScale"/>) until
        /// <see cref="PlayIntro"/>. E.g. elements already on screen that should wait for an entrance. Ignored while
        /// motion is off.
        /// </summary>
        public void HideForIntro()
        {
            if (!UIMotion.Enabled) return;
            EnsureFade().alpha = 0f;
            _scale = IntroScale;
            _velocity = 0f;
            _introWait = _introTime = -1f;
            Apply();
        }

        /// <summary>
        /// [CHANGED] Fades in while growing from <see cref="IntroScale"/>, after <paramref name="delay"/> seconds
        /// (hidden until then). Shows at once when motion is off. If the object isn't switched on yet, it starts once
        /// it is.
        /// </summary>
        public void PlayIntro(float delay)
        {
            if (!UIMotion.Enabled) { ShowAtOnce(); return; }
            HideForIntro();
            _introWait = Mathf.Max(0f, delay);
            if (_introWait > 0f) WaitingForHurry(this);
            Run();
        }

        /// <summary>
        /// [CHANGED] 2026-12-01 (Mistress: the title's Play pops away): the intro backwards: fades out while shrinking to
        /// <see cref="IntroScale"/> over <see cref="IntroFadeSeconds"/>, no longer clickable, then calls
        /// <paramref name="done"/> (e.g. to switch it off). At once when motion is off or it isn't switched on.
        /// Errors in <paramref name="done"/> are logged.
        /// [CHANGED] 2026-12-03 (Mistress: menus bounce away when they close): <paramref name="bounceFirst"/> grows a little
        /// (<see cref="OutroGrowScale"/> over <see cref="OutroGrowSeconds"/>) before it shrinks away, like a slime squishing off.
        /// </summary>
        public void PlayOutro(Action done, bool bounceFirst = false)
        {
            if (!UIMotion.Enabled || !isActiveAndEnabled) { RunDone(done); return; }
            if (_running != null) StopCoroutine(_running);
            _running = StartCoroutine(Outro(done, bounceFirst));
        }

        /// <summary>[CHANGED] 2026-12-03: how big an outro with a bounce first grows before shrinking away.</summary>
        public const float OutroGrowScale = 1.04f;
        /// <summary>[CHANGED] 2026-12-03: how long that grow takes (seconds).</summary>
        public const float OutroGrowSeconds = 0.08f;

        private IEnumerator Outro(Action done, bool bounceFirst)
        {
            var fade = EnsureFade();
            fade.interactable = false;
            fade.blocksRaycasts = false;
            _hover = _pressed = _selected = false;
            _introWait = _introTime = _jiggleDelay = -1f;
            float from = _scale, time = 0f;
            if (bounceFirst)
            {
                // Eased out: quick at first, settling at the top before the shrink.
                while (time < OutroGrowSeconds)
                {
                    time += UIMotion.FrameStep;
                    float t = Mathf.Clamp01(time / OutroGrowSeconds);
                    _scale = Mathf.Lerp(from, OutroGrowScale, 1f - (1f - t) * (1f - t));
                    _velocity = 0f;
                    Apply();
                    yield return null;
                }
                from = _scale;
                time = 0f;
            }
            while (time < IntroFadeSeconds)
            {
                time += UIMotion.FrameStep;
                float t = Mathf.Clamp01(time / IntroFadeSeconds);
                fade.alpha = 1f - t;
                _scale = Mathf.Lerp(from, IntroScale, t);
                _velocity = 0f;
                Apply();
                yield return null;
            }
            _running = null;
            RunDone(done);
        }

        private static void RunDone(Action done)
        {
            try { done?.Invoke(); }
            catch (Exception e) { Main.Log.Error("UIBounce: an outro's follow-up failed: " + e); }
        }

        private float Target()
        {
            if (!UIMotion.Enabled) return 1f;
            if (_pressed) return PressScale;
            return _hover || _selected ? HoverScale : 1f;
        }

        private void Retarget()
        {
            if (!UIMotion.Enabled)
            {
                if (_scale != 1f) { _scale = 1f; _velocity = 0f; Apply(); }
                return;
            }
            Run();
        }

        // Starts the animation now, or once the object is switched on.
        private void Run()
        {
            if (_running != null) return;
            if (isActiveAndEnabled) _running = StartCoroutine(Animate());
            else _runOnEnable = true;
        }

        private void OnEnable()
        {
            if (!_runOnEnable) return;
            _runOnEnable = false;
            _running = StartCoroutine(Animate());
        }

        private IEnumerator Animate()
        {
            while (true)
            {
                float dt = UIMotion.FrameStep;
                if (Waiting(dt)) { yield return null; continue; } // hold still while an intro / jiggle waits
                StepIntroFade(dt);
                float target = Target();
                UIMotion.Step(ref _scale, ref _velocity, target, dt, Damping);
                // Not while a fade or a jiggle is still to come (a waiting jiggle must not be dropped by settling).
                if (_introTime < 0f && _jiggleDelay < 0f && UIMotion.Settled(_scale, _velocity, target))
                {
                    _scale = target;
                    _velocity = 0f;
                    Apply();
                    break;
                }
                Apply();
                yield return null;
            }
            _running = null;
        }

        // Counts down a waiting intro and jiggle together. True = keep holding still this frame (an intro is waiting:
        // nothing may move before it starts). A waiting jiggle alone doesn't hold the rest still.
        // [CHANGED] Test 2026-11-26: both count down every frame. Before, a waiting intro returned early, so a jiggle
        // with the same delay only started counting after it (Reslimed jiggled at 2.4 s instead of 1.2 s, after the
        // buttons).
        private bool Waiting(float dt)
        {
            bool hold = false;
            if (_introWait >= 0f)
            {
                _introWait -= dt;
                if (_introWait > 0f) hold = true;
                else
                {
                    _introWait = -1f;
                    _introTime = 0f; // the fade starts; the spring grows it from IntroScale
                }
            }
            if (_jiggleDelay >= 0f)
            {
                _jiggleDelay -= dt;
                if (_jiggleDelay <= 0f)
                {
                    _jiggleDelay = -1f;
                    _velocity -= _jigglePush;
                }
            }
            return hold;
        }

        private void StepIntroFade(float dt)
        {
            if (_introTime < 0f) return;
            _introTime += dt;
            float t = IntroFadeSeconds > 0f ? Mathf.Clamp01(_introTime / IntroFadeSeconds) : 1f;
            if (_fade != null) _fade.alpha = t;
            if (t >= 1f) _introTime = -1f; // fade done; the spring finishes the size
        }

        private void ShowAtOnce()
        {
            _introWait = _introTime = -1f;
            if (_fade != null) _fade.alpha = 1f;
            _scale = Target();
            _velocity = 0f;
            Apply();
        }

        private CanvasGroup EnsureFade()
        {
            if (_fade == null) _fade = GetComponent<CanvasGroup>();
            if (_fade == null) _fade = gameObject.AddComponent<CanvasGroup>(); // alpha only
            return _fade;
        }

        // Growing → taller and thinner, shrinking → shorter and wider (by speed); uniform when Wobble is 0 or at rest.
        private void Apply()
        {
            if (!_hasBase)
            {
                _baseScale = transform.localScale;
                _hasBase = true;
            }
            float squash = _velocity * Wobble;
            transform.localScale = new Vector3(_baseScale.x * (_scale - squash), _baseScale.y * (_scale + squash),
                                               _baseScale.z * _scale);
            // Only hover / press lift (then it stays lifted while shrinking back). An intro's overshoot never does:
            // lifted, items scrolled out of view showed over the frame while popping in (Mistress).
            if (Lift) SetLifted(_scale > LiftThreshold && (Target() > 1f || _lifted));
        }

        // ---- Visibility ([CHANGED] back 2026-11-26) ------------------------------------------------------------------
        // True unless the element sits in a clipping list (RectMask2D above it) and isn't wholly inside it. The clip is
        // found once; corners are compared in world space at the element's resting size.
        // [PERFORMANCE] Only on pointer enter / down / select: two GetWorldCorners into reused buffers.
        private const float VisibleSlack = 1f; // world units of tolerance (rounding)
        private static readonly Vector3[] Corners = new Vector3[4], ClipCorners = new Vector3[4];
        private RectTransform _clip; // [CHANGED] 2026-12-01: a RectMask2D's or a Mask's rect
        private bool _clipSearched;

        private bool FullyVisible()
        {
            if (!_clipSearched)
            {
                _clipSearched = true;
                var parent = transform.parent;
                _clip = FindClip(parent);
            }
            if (_clip == null) return true;
            var rect = (RectTransform)transform;
            var current = transform.localScale;
            if (_hasBase) transform.localScale = _baseScale; // measure at the resting size
            rect.GetWorldCorners(Corners);
            transform.localScale = current;
            _clip.GetWorldCorners(ClipCorners);
            float slack = VisibleSlack * rect.lossyScale.x;
            return Corners[0].x >= ClipCorners[0].x - slack && Corners[0].y >= ClipCorners[0].y - slack
                && Corners[2].x <= ClipCorners[2].x + slack && Corners[2].y <= ClipCorners[2].y + slack;
        }

        // [CHANGED] 2026-12-01 (Mistress: a profile card half under the list's edge still popped out): the nearest clip
        // above, a RectMask2D or a (rounded, stencil) Mask: our scroll lists with a background clip with a Mask, which
        // the check didn't know.
        private static RectTransform FindClip(Transform from)
        {
            for (var t = from; t != null; t = t.parent)
                if (t.GetComponent<UnityEngine.UI.RectMask2D>() != null || t.GetComponent<UnityEngine.UI.Mask>() != null)
                    return t as RectTransform;
            return null;
        }

        // ---- Lift ([CHANGED] back 2026-11-26; Mistress: a hovered card grew and got clipped by its scroll list) ---------
        // While enlarged, the element draws on its own canvas (override sorting, just above its layer): a RectMask2D
        // doesn't clip graphics below a nested override-sorting canvas, so it can bounce out over the frame. Back at
        // normal size it drops into the list again. The nested canvas needs its own raycaster.
        // [SOURCE] Unity UI MaskUtilities.GetRectMaskForClippable (override-sorting canvases stop RectMask2D clipping).
        // [PERFORMANCE] A canvas toggle when an element starts / stops being enlarged.
        private const float LiftThreshold = 1.001f;
        private const int LiftSorting = 1; // above its layer (layers are UILayerCanvas.LayersStep apart)
        private Canvas _liftCanvas;
        private bool _lifted;

        // [CHANGED] 2026-12-02 (Mistress: a hovered slot scrolled out over the window): the lifted elements, so a scroll
        // can let go of those no longer fully visible (scrolling sends no pointer exit).
        private static readonly List<UIBounce> Lifted = new List<UIBounce>();

        /// <summary>
        /// [CHANGED] 2026-12-02: drops the hover / press of lifted elements that aren't fully visible any more (their
        /// list scrolled). UIScrollList calls it on every scroll.
        /// [CHANGED] 2026-12-03 (Mistress: in Options a hovered control still showed over the frame after scrolling): also
        /// drops the selected state (a clicked control stays selected), and the lift goes at once, so it is clipped by
        /// its list while it shrinks back (it stayed lifted until back at rest).
        /// </summary>
        // [PERFORMANCE] Per scroll step: a visibility check per lifted element (one or two at most).
        public static void ReleaseHidden()
        {
            for (int i = Lifted.Count - 1; i >= 0; i--)
            {
                var bounce = Lifted[i];
                if (bounce == null) { Lifted.RemoveAt(i); continue; }
                if (bounce.FullyVisible()) continue;
                bounce._hover = bounce._pressed = bounce._selected = false;
                bounce.SetLifted(false); // removes it from Lifted
                bounce.Retarget();
            }
        }

        private void SetLifted(bool lifted)
        {
            if (lifted == _lifted) return;
            _lifted = lifted;
            if (lifted) Lifted.Add(this);
            else Lifted.Remove(this);
            if (_liftCanvas == null)
            {
                if (!lifted) return;
                _liftCanvas = gameObject.AddComponent<Canvas>();
                gameObject.AddComponent<UnityEngine.UI.GraphicRaycaster>();
            }
            _liftCanvas.overrideSorting = lifted;
            if (!lifted) return;
            var root = _liftCanvas.rootCanvas;
            _liftCanvas.sortingOrder = (root != null ? root.sortingOrder : 0) + LiftSorting;
        }

        // Never left half-hidden or mid-bounce (e.g. a menu closed during an intro). Unity stops the coroutine on
        // disable.
        private void OnDisable()
        {
            _running = null;
            _hover = _pressed = _selected = false;
            _jiggleDelay = _introWait = _introTime = -1f;
            if (_fade != null) { _fade.alpha = 1f; _fade.interactable = _fade.blocksRaycasts = true; } // [CHANGED] after an outro
            _scale = 1f;
            _velocity = 0f;
            Apply();
        }
    }
}
