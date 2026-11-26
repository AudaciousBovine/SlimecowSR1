// [TEMPORARY] Restructure (2026-11-26): the full old KitBounce, kept for the parts that haven't come back yet.
// Back already (UI/UIBehaviors): KitMotion → UIMotion (switch + spring), hover / press / select → UIBounce.
// Still waiting here (Mistress: little by little):
// - Intro (PlayIntro / IntroStep / ShowAtOnce, IntroScale 0.9, IntroFadeSeconds 0.15): returns with Stagger / Cascade.
// - Visibility check (FullyVisible): returns with scroll lists.
// - Lift (SetLifted, override-sorting canvas while enlarged): returns with scroll lists.
// Not compiled (Legacy/). Delete this file once those are back.

using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SlimecowCore.UI.Kit
{
    // [CHANGED] Springy UI motion for the kit (Mistress: "button feel"), reusable on anything (menu buttons, the
    // language selector; later e.g. save icons):
    // - KitBounce: grows a little on hover / keyboard select, shrinks while pressed, with a damped spring (a slight
    //   overshoot, then it settles). Can also play an intro: fade in while growing from IntroScale.
    // - KitStagger (KitStagger.cs): plays the intros of all KitBounce below it, one after another.
    // - KitMotion: the shared switch (Core setting "Menu Animations") and the spring step.
    // Scale is applied to the object's own localScale (relative to its scale when added); layouts ignore scale, so
    // neighbours don't move. Fade uses a CanvasGroup's alpha only (never "interactable").
    // [SOURCE] General UI practice (spring easing, staggered entrances); Unity EventSystem pointer / select events.
    // [PERFORMANCE] A coroutine runs only while something moves and stops once settled: idle cost is zero.
    //               Unscaled time, so it works while the game is paused.

    /// <summary>Shared settings and maths for kit motion.</summary>
    public static class KitMotion
    {
        /// <summary>Master switch (the "Menu Animations" setting). Off: no bounce, intros show at once.</summary>
        public static bool Enabled = true;

        public const float Stiffness = 320f;  // spring strength
        public const float Damping = 18f;     // below critical (~36): a small overshoot
        public const float MaxStep = 1f / 30f; // larger frame steps are split (stable on hitches)
        public const float MaxFrameStep = 1f / 30f; // [CHANGED] time a single frame may advance an animation
        public const float SettleDistance = 0.001f, SettleSpeed = 0.01f;

        /// <summary>Advances a damped spring towards <paramref name="target"/> by <paramref name="dt"/> seconds.</summary>
        public static void Step(ref float value, ref float velocity, float target, float dt)
        {
            while (dt > 0f)
            {
                float h = Mathf.Min(dt, MaxStep);
                velocity += (Stiffness * (target - value) - Damping * velocity) * h;
                value += velocity * h;
                dt -= h;
            }
        }

        /// <summary>True once the spring is (almost) at rest on its target.</summary>
        public static bool Settled(float value, float velocity, float target) =>
            Mathf.Abs(target - value) < SettleDistance && Mathf.Abs(velocity) < SettleSpeed;
    }

    /// <summary>Hover / press bounce and an optional fade-in intro. Add with <see cref="AddTo"/>.</summary>
    public sealed class KitBounce : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler,
        IPointerUpHandler, ISelectHandler, IDeselectHandler
    {
        public float HoverScale = UiStyle.BounceHover;
        public float PressScale = UiStyle.BouncePress;
        public float IntroScale = UiStyle.BounceIntroScale;
        public float IntroFadeSeconds = UiStyle.BounceIntroFade;
        /// <summary>[CHANGED] Draw above clipping (scroll lists) while enlarged, e.g. cards in a list. See SetLifted.</summary>
        public bool Lift;

        private Vector3 _baseScale;
        private float _scale = 1f, _velocity;
        private bool _hover, _selected, _pressed;
        private float _introDelay = -1f; // > -1: an intro is waiting / fading
        private float _introTime;
        private CanvasGroup _fade;
        private Coroutine _running;

        /// <summary>Adds a bounce to <paramref name="go"/> once (returns the existing one if present).</summary>
        public static KitBounce AddTo(GameObject go)
        {
            var bounce = go.GetComponent<KitBounce>();
            return bounce != null ? bounce : go.AddComponent<KitBounce>();
        }

        private void Awake() => _baseScale = transform.localScale;

        // [CHANGED] Hover / press / select only animate a fully visible element (Mistress: one half scrolled under a list's
        // edge bounced and lifted out over the frame). Leaving always resets.
        public void OnPointerEnter(PointerEventData e) { if (!FullyVisible()) return; _hover = true; Retarget(); }
        public void OnPointerExit(PointerEventData e) { _hover = false; _pressed = false; Retarget(); }
        public void OnPointerDown(PointerEventData e) { if (!FullyVisible()) return; _pressed = true; Retarget(); }
        public void OnPointerUp(PointerEventData e) { _pressed = false; Retarget(); }
        public void OnSelect(BaseEventData e) { if (!FullyVisible()) return; _selected = true; Retarget(); }

        // ---- Visibility ([CHANGED]) -------------------------------------------------------------------------------
        // True unless the element sits in a clipping list (RectMask2D above it) and isn't wholly inside it. The clip is
        // found once; the corners are compared in world space at the element's resting size.
        // [PERFORMANCE] Only on pointer enter / down / select: two GetWorldCorners into reused buffers.
        private const float VisibleSlack = 1f; // world units of tolerance (rounding)
        private static readonly Vector3[] Corners = new Vector3[4], ClipCorners = new Vector3[4];
        private UnityEngine.UI.RectMask2D _clip;
        private bool _clipSearched;

        private bool FullyVisible()
        {
            if (!_clipSearched)
            {
                _clipSearched = true;
                var parent = transform.parent;
                _clip = parent != null ? parent.GetComponentInParent<UnityEngine.UI.RectMask2D>() : null;
            }
            if (_clip == null) return true;
            var rect = (RectTransform)transform;
            float scale = _scale; // measure at the resting size
            if (scale > 0f && Mathf.Abs(scale - 1f) > 0.001f) transform.localScale = _baseScale;
            rect.GetWorldCorners(Corners);
            if (scale > 0f && Mathf.Abs(scale - 1f) > 0.001f) transform.localScale = _baseScale * scale;
            _clip.rectTransform.GetWorldCorners(ClipCorners);
            float slack = VisibleSlack * rect.lossyScale.x;
            return Corners[0].x >= ClipCorners[0].x - slack && Corners[0].y >= ClipCorners[0].y - slack
                && Corners[2].x <= ClipCorners[2].x + slack && Corners[2].y <= ClipCorners[2].y + slack;
        }
        public void OnDeselect(BaseEventData e) { _selected = false; Retarget(); }

        /// <summary>
        /// Fades in while growing from <see cref="IntroScale"/>, after <paramref name="delay"/> seconds (hidden until
        /// then). Shows at once when motion is off or the object isn't active.
        /// </summary>
        public void PlayIntro(float delay)
        {
            // [CHANGED] Only "motion off" shows at once. An element that isn't switched on yet (its parent is being
            // switched on and called us first, e.g. a settings page replaying its rows) gets its start state now and
            // starts animating in its own OnEnable (Mistress: the replay "wasn't doing it").
            if (!KitMotion.Enabled) { ShowAtOnce(); return; }
            if (_fade == null) _fade = GetComponent<CanvasGroup>();
            if (_fade == null) _fade = gameObject.AddComponent<CanvasGroup>(); // alpha only
            _fade.alpha = 0f;
            _scale = IntroScale;
            _velocity = 0f;
            Apply();
            _introDelay = delay;
            _introTime = 0f;
            Run();
        }

        private float Target()
        {
            if (!KitMotion.Enabled) return 1f;
            if (_pressed) return PressScale;
            return _hover || _selected ? HoverScale : 1f;
        }

        private void Retarget()
        {
            if (!KitMotion.Enabled) { if (_scale != 1f) { _scale = 1f; _velocity = 0f; Apply(); } return; }
            Run();
        }

        private void Run()
        {
            if (_running != null) return;
            if (isActiveAndEnabled) _running = StartCoroutine(Animate());
            else _runOnEnable = true; // started by OnEnable
        }

        private bool _runOnEnable;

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
                // [CHANGED] At most one normal step per frame: a long frame (e.g. just after a scene load) no longer skips
                // the fade / spring, so intros stay visible (Mistress: main menu buttons "popped" instead of animating).
                float dt = Mathf.Min(Time.unscaledDeltaTime, KitMotion.MaxFrameStep);
                if (!IntroStep(dt))
                {
                    float target = Target();
                    KitMotion.Step(ref _scale, ref _velocity, target, dt);
                    if (KitMotion.Settled(_scale, _velocity, target) && _introDelay < 0f)
                    {
                        _scale = target;
                        _velocity = 0f;
                        Apply();
                        break;
                    }
                }
                Apply();
                yield return null;
            }
            _running = null;
        }

        // Intro: waits (returns true = hold still), then fades in while the spring grows it. False when no intro.
        private bool IntroStep(float dt)
        {
            if (_introDelay < 0f) return false;
            if (_introDelay > 0f) { _introDelay = Mathf.Max(0f, _introDelay - dt); return true; }
            _introTime += dt;
            float t = IntroFadeSeconds > 0f ? Mathf.Clamp01(_introTime / IntroFadeSeconds) : 1f;
            if (_fade != null) _fade.alpha = t;
            if (t >= 1f) _introDelay = -1f; // fade done; the spring finishes the scale
            return false;
        }

        private void ShowAtOnce()
        {
            _introDelay = -1f;
            if (_fade != null) _fade.alpha = 1f;
            _scale = Target();
            _velocity = 0f;
            Apply();
        }

        private void Apply()
        {
            transform.localScale = _baseScale * _scale;
            // [CHANGED] Only hover / press lift (then it stays lifted while shrinking back). An intro's spring overshoot
            // never does: lifted, items scrolled out of view showed over the frame while popping in (Mistress).
            if (Lift) SetLifted(_scale > LiftThreshold && (Target() > 1f || _lifted));
        }

        // ---- Lift ([CHANGED] Mistress: a hovered save card grew and got clipped by its scroll list) --------------------
        // While enlarged, the element draws on its own canvas (override sorting, just above its window): a RectMask2D
        // doesn't clip graphics below a nested override-sorting canvas, so it can bounce out over the frame. Back at
        // normal size it drops into the list again (clipped as usual). The nested canvas needs its own raycaster.
        // [SOURCE] Unity UI MaskUtilities.GetRectMaskForClippable (override-sorting canvases stop RectMask2D clipping).
        // [PERFORMANCE] A canvas toggle when an element starts / stops being enlarged.
        private const float LiftThreshold = 1.001f;
        private const int LiftSorting = 1; // above its window canvas; tooltips (30001) still go over it
        private Canvas _liftCanvas;
        private bool _lifted;

        private void SetLifted(bool lifted)
        {
            if (lifted == _lifted) return;
            _lifted = lifted;
            if (_liftCanvas == null)
            {
                if (!lifted) return;
                _liftCanvas = gameObject.AddComponent<Canvas>();
                gameObject.AddComponent<UnityEngine.UI.GraphicRaycaster>();
            }
            _liftCanvas.overrideSorting = lifted;
            if (lifted)
            {
                var root = _liftCanvas.rootCanvas;
                _liftCanvas.sortingOrder = (root != null ? root.sortingOrder : 0) + LiftSorting;
            }
        }

        // Never left half-hidden or mid-bounce (e.g. a menu closed during an intro).
        private void OnDisable()
        {
            _running = null; // Unity stops coroutines on disable
            _hover = _pressed = _selected = false;
            _introDelay = -1f;
            if (_fade != null) _fade.alpha = 1f;
            _scale = 1f;
            _velocity = 0f;
            Apply();
        }
    }
}
