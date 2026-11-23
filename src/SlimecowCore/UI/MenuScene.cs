using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SlimecowCore.UI
{
    // [CHANGED] The main menu's 3D scene (Mistress). For now: Beatrix stands on the left instead of the right, mirrored
    // across the middle of the view and turned to face the centre, feet put back on the ground. Always on.
    // Also the Menu Background setting (below).
    // [SOURCE] UI dump (scene section): MainMenu root "Art" → "BeatrixMainMenu" (Animator, CapsuleCollider), root
    //          "FPSCamera" (the menu camera). Mirroring = reflecting across the camera's vertical centre plane, which
    //          is the same as flipping the screen x at the same depth (symmetric frustum, no roll). Unity Physics.Raycast.
    // [PERFORMANCE] Once per main-menu load: two lookups, a few vector ops and one raycast. Nothing per frame.

    // [CHANGED] Menu Background setting (Mistress): Static turns the 3D off and shows the loading image instead.
    // - Cameras: only their Camera components are disabled (FPSCamera also holds the AudioListener: music keeps playing).
    // - 3D roots deactivated (names from the scene dump); directors and UI untouched. The game itself deactivates
    //   "Slimes" while loading (DisableDuringLoading), so that one is known safe.
    // - Background: a canvas behind TitleUI (-1) and MainMenuUI (0), in the MainMenu scene, so it goes with the scene.
    // - Back to Animated re-enables only what we switched off. Live; outside the main menu it waits for the next load.
    // [PERFORMANCE] Static saves the whole 3D frame (SSAO, Bloom) and slime physics / AI. Applying: one pass over the
    //               scene roots per menu load or toggle. Not a real unload (memory kept): little gain, a hitch, and no
    //               live switch back (decided with Mistress).
    internal enum MenuBackground { Animated, Static }

    /// <summary>Adjusts the main menu's 3D scene. Call <see cref="Init"/> once, <see cref="Apply"/> on each MainMenu load.</summary>
    internal static class MenuScene
    {
        private const string ArtRootName = "Art";
        private const string CharacterName = "BeatrixMainMenu";
        private const string CameraRootName = "FPSCamera";
        private const float GroundRayHeight = 5f;  // ray starts this far above her new spot (world units)
        private const float GroundRayLength = 20f;
        private const string BackgroundName = "Slimecow Static Background";
        private const int BackgroundSorting = -2; // behind TitleUI (-1) and MainMenuUI (0)
        // 3D roots switched off by Static (scene dump). Everything else (contexts, directors, UI) stays.
        private static readonly string[] StaticOffRoots = { ArtRootName, "Slimes", "Fallthrough Net", "Range Lights" };

        private static readonly RaycastHit[] Hits = new RaycastHit[16]; // reused

        private static Scene _scene; // the current main menu scene (invalid / unloaded outside it)
        private static GameObject _background;
        private static readonly List<GameObject> Deactivated = new List<GameObject>();
        private static readonly List<Camera> DisabledCameras = new List<Camera>();

        /// <summary>Subscribes to the setting (whole session, so no unregister). Call once.</summary>
        internal static void Init()
        {
            ModSettings.MenuBackground.Changed += _ => ApplyBackground();
        }

        /// <summary>Applies the scene changes. Fail soft: logs and leaves the scene as it is.</summary>
        internal static void Apply(Scene scene)
        {
            _scene = scene;
            _background = null; // the old scene's objects are gone with it
            Deactivated.Clear();
            DisabledCameras.Clear();
            try { MirrorCharacter(scene); }
            catch (System.Exception e) { Main.Log.Error("MenuScene: moving the character failed: " + e); }
            ApplyBackground();
        }

        private static void ApplyBackground()
        {
            if (!_scene.IsValid() || !_scene.isLoaded) return; // not on the main menu: applied on the next load
            try
            {
                if (ModSettings.MenuBackground.Value == MenuBackground.Static) GoStatic();
                else GoAnimated();
            }
            catch (System.Exception e) { Main.Log.Error("MenuScene: switching the menu background failed: " + e); }
        }

        private static void GoStatic()
        {
            if (_background != null) return; // already static
            foreach (var root in _scene.GetRootGameObjects())
            {
                if (root.name == CameraRootName)
                    foreach (var cam in root.GetComponentsInChildren<Camera>(true))
                        if (cam.enabled) { cam.enabled = false; DisabledCameras.Add(cam); }
                if (root.activeSelf && System.Array.IndexOf(StaticOffRoots, root.name) >= 0)
                {
                    root.SetActive(false);
                    Deactivated.Add(root);
                }
            }

            _background = new GameObject(BackgroundName);
            SceneManager.MoveGameObjectToScene(_background, _scene); // unloads with the menu
            var canvas = _background.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = BackgroundSorting;
            MenuCover.AddLoadingImage(_background.transform);
            Main.Log.Debug($"MenuScene: static background ({DisabledCameras.Count} cameras, {Deactivated.Count} roots off).");
        }

        private static void GoAnimated()
        {
            foreach (var go in Deactivated) if (go != null) go.SetActive(true);
            foreach (var cam in DisabledCameras) if (cam != null) cam.enabled = true;
            Deactivated.Clear();
            DisabledCameras.Clear();
            if (_background != null) Object.Destroy(_background);
            _background = null;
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
