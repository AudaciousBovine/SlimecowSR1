using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SlimecowCore
{
    // Springy "button feel" for anything that gets pointer events (Mistress): grows a little on hover / keyboard
    // select, shrinks while pressed, with a damped spring (a slight overshoot, then it settles).
    // Scale goes on the object's own localScale (relative to its scale when added); layouts ignore scale, so
    // neighbours don't move. The object needs a raycast-target graphic under a canvas with a GraphicRaycaster.
    // [CHANGED] Restructure (2026-11-26): was KitBounce; namespace SlimecowCore. Hover / press / select only for now
    // (Mistress); the intro, visibility check and lift wait in Legacy/UI/Kit/UIBounceLeftovers.cs. Sizes live here
    // (were UiStyle.BounceHover / BouncePress).
    // [SOURCE] General UI practice (spring easing); Unity EventSystem pointer / select events.
    // [PERFORMANCE] A coroutine runs only while it moves and stops once settled: idle cost is zero. One small
    // allocation (the coroutine) per hover / press change.

    /// <summary>Hover / press bounce. Add with <see cref="AddTo"/>; tune per use with the public fields.</summary>
    public sealed class UIBounce : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler,
        IPointerUpHandler, ISelectHandler, IDeselectHandler
    {
        /// <summary>Default size while hovered or selected (Mistress).</summary>
        public const float DefaultHoverScale = 1.05f;
        /// <summary>Default size while pressed (Mistress).</summary>
        public const float DefaultPressScale = 0.95f;

        /// <summary>Size while hovered or selected (1 = rest size).</summary>
        public float HoverScale = DefaultHoverScale;
        /// <summary>Size while pressed.</summary>
        public float PressScale = DefaultPressScale;
        /// <summary>[CHANGED] Spring damping: lower = more wobbles before it settles (default: UIMotion.Damping).</summary>
        public float Damping = UIMotion.Damping;
        /// <summary>
        /// [CHANGED] Slime wobble (squash and stretch, Mistress): while moving, height and width swing opposite ways by
        /// the spring's speed × this (0 = off, uniform scale). At rest the shape is always normal.
        /// </summary>
        public float Wobble;

        private Vector3 _baseScale;
        private float _scale = 1f, _velocity;
        private bool _hover, _selected, _pressed;
        private Coroutine _running;
        private bool _runOnEnable;
        private float _jiggleDelay = -1f, _jigglePush; // delay >= 0: a jiggle is waiting

        /// <summary>Adds a bounce to <paramref name="go"/> once (returns the existing one if present). Null-safe.</summary>
        public static UIBounce AddTo(GameObject go)
        {
            if (go == null) return null;
            var bounce = go.GetComponent<UIBounce>();
            return bounce != null ? bounce : go.AddComponent<UIBounce>();
        }

        private void Awake() => _baseScale = transform.localScale;

        public void OnPointerEnter(PointerEventData e) { _hover = true; Retarget(); }
        public void OnPointerExit(PointerEventData e) { _hover = false; _pressed = false; Retarget(); }
        public void OnPointerDown(PointerEventData e) { _pressed = true; Retarget(); }
        public void OnPointerUp(PointerEventData e) { _pressed = false; Retarget(); }
        public void OnSelect(BaseEventData e) { _selected = true; Retarget(); }
        public void OnDeselect(BaseEventData e) { _selected = false; Retarget(); }

        /// <summary>
        /// [CHANGED] A one-off wobble (Mistress: the logo at startup): pushes the spring without changing its target,
        /// so it squashes first (smaller, and shorter / wider with <see cref="Wobble"/>), springs back up and settles
        /// where it was. <paramref name="strength"/> is the push in scale per second (~0.5 is a hover's speed);
        /// negative stretches first. <paramref name="delay"/> (seconds, unscaled) waits first, holding still: counted
        /// in capped frame steps, so slow frames (e.g. just after a load) don't eat it. If the object isn't switched on
        /// yet, it starts once it is. Ignored while motion is off.
        /// </summary>
        public void Jiggle(float strength, float delay = 0f)
        {
            if (!UIMotion.Enabled) return;
            _jigglePush = strength;
            _jiggleDelay = Mathf.Max(0f, delay);
            Run();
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
                if (_jiggleDelay >= 0f)
                {
                    _jiggleDelay -= dt;
                    if (_jiggleDelay > 0f) { yield return null; continue; } // hold still until the delay is over
                    _jiggleDelay = -1f;
                    _velocity -= _jigglePush;
                    // [TEMPORARY] frame number to check the startup timing (with TitleTransition's lines)
                    if (Main.Log.DebugEnabled) Main.Log.Debug($"UIBounce: '{name}' jiggles at frame {Time.frameCount}.");
                }
                float target = Target();
                UIMotion.Step(ref _scale, ref _velocity, target, dt, Damping);
                if (UIMotion.Settled(_scale, _velocity, target))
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

        // Growing → taller and thinner, shrinking → shorter and wider (by speed); uniform when Wobble is 0 or at rest.
        private void Apply()
        {
            float squash = _velocity * Wobble;
            transform.localScale = new Vector3(_baseScale.x * (_scale - squash), _baseScale.y * (_scale + squash),
                                               _baseScale.z * _scale);
        }

        // Never left mid-bounce (e.g. a menu closed while hovered). Unity stops the coroutine on disable.
        private void OnDisable()
        {
            _running = null;
            _hover = _pressed = _selected = false;
            _jiggleDelay = -1f;
            _scale = 1f;
            _velocity = 0f;
            Apply();
        }
    }
}
