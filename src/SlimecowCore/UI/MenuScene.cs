using UnityEngine;
using UnityEngine.SceneManagement;

namespace SlimecowCore.UI
{
    // [CHANGED] The main menu's 3D scene (Mistress). For now: Beatrix stands on the left instead of the right, mirrored
    // across the middle of the view and turned to face the centre, feet put back on the ground. Always on.
    // Later: the Static background toggle lives here too.
    // [SOURCE] UI dump (scene section): MainMenu root "Art" → "BeatrixMainMenu" (Animator, CapsuleCollider), root
    //          "FPSCamera" (the menu camera). Mirroring = reflecting across the camera's vertical centre plane, which
    //          is the same as flipping the screen x at the same depth (symmetric frustum, no roll). Unity Physics.Raycast.
    // [PERFORMANCE] Once per main-menu load: two lookups, a few vector ops and one raycast. Nothing per frame.

    /// <summary>Adjusts the main menu's 3D scene. Call <see cref="Apply"/> on each MainMenu scene load.</summary>
    internal static class MenuScene
    {
        private const string ArtRootName = "Art";
        private const string CharacterName = "BeatrixMainMenu";
        private const string CameraRootName = "FPSCamera";
        private const float GroundRayHeight = 5f;  // ray starts this far above her new spot (world units)
        private const float GroundRayLength = 20f;

        private static readonly RaycastHit[] Hits = new RaycastHit[16]; // reused

        /// <summary>Applies the scene changes. Fail soft: logs and leaves the scene as it is.</summary>
        internal static void Apply(Scene scene)
        {
            try { MirrorCharacter(scene); }
            catch (System.Exception e) { Main.Log.Error("MenuScene: moving the character failed: " + e); }
        }

        private static void MirrorCharacter(Scene scene)
        {
            Transform character = null, cameraT = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name == ArtRootName && character == null) character = root.transform.Find(CharacterName);
                else if (root.name == CameraRootName) cameraT = root.transform;
            }
            if (character == null || cameraT == null)
            {
                Main.Log.Warn($"MenuScene: '{(character == null ? CharacterName : CameraRootName)}' not found; character left in place.");
                return;
            }

            // Reflect across the plane through the camera with the camera's right as its normal.
            var right = cameraT.right;
            var pos = character.position;
            pos -= 2f * Vector3.Dot(pos - cameraT.position, right) * right;
            pos.y = GroundHeight(character, pos, pos.y);
            character.position = pos;

            // Facing mirrored the same way (she faced the centre from the right, so now from the left).
            var forward = Vector3.Reflect(character.forward, right);
            forward.y = 0f;
            if (forward.sqrMagnitude > 0.0001f) character.rotation = Quaternion.LookRotation(forward, Vector3.up);
            Main.Log.Debug($"MenuScene: character moved to {pos}.");
        }

        // The ground under a point (her own colliders and triggers ignored); fallback when nothing is hit.
        private static float GroundHeight(Transform character, Vector3 at, float fallback)
        {
            var origin = at + Vector3.up * GroundRayHeight;
            int count = Physics.RaycastNonAlloc(origin, Vector3.down, Hits, GroundRayLength, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue, height = fallback;
            for (int i = 0; i < count; i++)
            {
                var hit = Hits[i];
                if (hit.collider.transform.IsChildOf(character)) continue;
                if (hit.distance < best) { best = hit.distance; height = hit.point.y; }
            }
            if (best == float.MaxValue) Main.Log.Warn("MenuScene: no ground under the new spot; height kept.");
            return height;
        }
    }
}
