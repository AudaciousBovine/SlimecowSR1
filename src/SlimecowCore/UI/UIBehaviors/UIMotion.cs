using UnityEngine;

namespace Slimecow.Core.UI
{
    // Shared on / off switch and spring maths for UI motion (UIBounce now; intros and cascades later).
    // [CHANGED] Restructure (2026-11-26): was KitMotion inside KitBounce.cs; namespace SlimecowCore. The step no
    // longer splits long steps: callers already cap a frame at MaxFrameStep, so the split never ran.
    // [SOURCE] General practice: a damped spring (semi-implicit Euler), below critical damping for a small overshoot.
    // [PERFORMANCE] Plain maths, no allocations. Stable for steps up to MaxFrameStep at this stiffness.

    /// <summary>Shared switch and spring maths for UI motion.</summary>
    public static class UIMotion
    {
        /// <summary>
        /// Master switch for UI motion. Off: bounces stay at rest size. Becomes the "Menu Animations" setting when
        /// that returns; on until then.
        /// </summary>
        public static bool Enabled = true;

        /// <summary>Spring strength.</summary>
        public const float Stiffness = 320f;
        /// <summary>Below critical (~36), so it overshoots a little before settling.</summary>
        public const float Damping = 18f;
        /// <summary>The most time one frame may advance an animation, so a long frame (e.g. after a scene load)
        /// doesn't skip the motion.</summary>
        public const float MaxFrameStep = 1f / 30f;
        private const float SettleDistance = 0.001f, SettleSpeed = 0.01f;

        /// <summary>This frame's animation step: unscaled time (works while paused), capped at <see cref="MaxFrameStep"/>.</summary>
        public static float FrameStep => Mathf.Min(Time.unscaledDeltaTime, MaxFrameStep);

        /// <summary>Advances a damped spring towards <paramref name="target"/> by <paramref name="dt"/> seconds.</summary>
        public static void Step(ref float value, ref float velocity, float target, float dt) =>
            Step(ref value, ref velocity, target, dt, Damping);

        /// <summary>
        /// [CHANGED] The same with its own <paramref name="damping"/>: lower = more wobbles before it settles
        /// (keep it above 0; critical is ~36).
        /// </summary>
        public static void Step(ref float value, ref float velocity, float target, float dt, float damping)
        {
            velocity += (Stiffness * (target - value) - damping * velocity) * dt;
            value += velocity * dt;
        }

        /// <summary>True once the spring is (almost) at rest on its target.</summary>
        public static bool Settled(float value, float velocity, float target) =>
            Mathf.Abs(target - value) < SettleDistance && Mathf.Abs(velocity) < SettleSpeed;
    }
}
