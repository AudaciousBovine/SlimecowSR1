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

    // [CHANGED] Menu Background setting (Mistress): a static image turns the 3D off and shows the picture instead.
    // - Cameras: only their Camera components are disabled (FPSCamera also holds the AudioListener: music keeps playing).
    // - 3D roots deactivated (names from the scene dump); directors and UI untouched. The game itself deactivates
    //   "Slimes" while loading (DisableDuringLoading), so that one is known safe.
    // - Background: a canvas behind TitleUI (-1) and MainMenuUI (0), in the MainMenu scene, so it goes with the scene.
    // - Back to Animated re-enables only what we switched off. Live; outside the main menu it waits for the next load.
    // - The image is picked once per menu load (Random / Day Sync resolved then) and also shown by the loading cover.
    // [PERFORMANCE] Static saves the whole 3D frame (SSAO, Bloom) and slime physics / AI. Applying: one pass over the
    //               scene roots per menu load or change. Not a real unload (decided with Mistress). Bundled images are
    //               decoded per menu load (~20–40 ms, under the cover) and freed when the menu goes: never piled up.

    /// <summary>[CHANGED] Menu Background choices (stored values) and how a choice becomes an image.</summary>
    internal static class MenuBackgrounds
    {
        internal const string Animated = "Animated";
        internal const string SlimeRancher = "Static"; // the first static image; keeps older settings files valid
        internal const string HomeDawn = "HomeDawn";
        internal const string HomeDay = "HomeDay";
        internal const string HomeDusk = "HomeDusk";
        internal const string HomeNight = "HomeNight";
        internal const string Random = "Random";
        internal const string DaySync = "DaySync";

        internal static readonly string[] Values =
            { Animated, SlimeRancher, HomeDawn, HomeDay, HomeDusk, HomeNight, Random, DaySync };
        internal static readonly string[] Labels =
            { "Animated", "Slime Rancher", "Home Dawn", "Home Day", "Home Dusk", "Home Night", "Random", "Day Sync" };

        private static readonly string[] Statics = { SlimeRancher, HomeDawn, HomeDay, HomeDusk, HomeNight };

        // Day Sync hours (local time, Mistress): dawn 06–10, day 10–17, dusk 17–21, night 21–06.
        private const int DawnStart = 6, DayStart = 10, DuskStart = 17, NightStart = 21;

        private static string _lastRandom; // Random never repeats the previous pick

        /// <summary>The concrete image for a choice (Random / Day Sync resolved now), or <see cref="Animated"/>.</summary>
        internal static string Resolve(string choice)
        {
            if (choice == Random) return PickRandom();
            if (choice == DaySync) return ForHour(System.DateTime.Now.Hour);
            return System.Array.IndexOf(Statics, choice) >= 0 ? choice : Animated;
        }

        private static string PickRandom()
        {
            string pick;
            do pick = Statics[UnityEngine.Random.Range(0, Statics.Length)];
            while (pick == _lastRandom);
            _lastRandom = pick;
            return pick;
        }

        private static string ForHour(int hour)
        {
            if (hour >= DawnStart && hour < DayStart) return HomeDawn;
            if (hour >= DayStart && hour < DuskStart) return HomeDay;
            if (hour >= DuskStart && hour < NightStart) return HomeDusk;
            return HomeNight;
        }

        /// <summary>
        /// The sprite for a concrete image. <paramref name="owned"/>: true when it was loaded for this use and must be
        /// freed with <see cref="UiSprites.Free"/>; false for the game's own loading image. Null if nothing loads.
        /// </summary>
        internal static Sprite Load(string image, out bool owned)
        {
            owned = false;
            // The game's loading_bg (1920×1080), Mistress's choice; the bundled copy was removed (null → animated).
            if (image == SlimeRancher) return MenuCover.LoadingSprite();
            // [SOURCE] Bundled: the game's houseDawn / Day / Dusk / Night are only loaded in game, not on the menu
            //          (scene dump 2026-11-22).
            var file = FileFor(image);
            if (file == null) return null;
            var sprite = UiSprites.LoadUncached(file);
            owned = sprite != null;
            return sprite;
        }

        private static string FileFor(string image)
        {
            switch (image)
            {
                case HomeDawn: return UiSprites.BgHomeDawn;
                case HomeDay: return UiSprites.BgHomeDay;
                case HomeDusk: return UiSprites.BgHomeDusk;
                case HomeNight: return UiSprites.BgHomeNight;
                default: return null;
            }
        }
    }

    /// <summary>Adjusts the main menu's 3D scene. Call <see cref="Init"/> once, <see cref="Apply"/> on each MainMenu load.</summary>
    internal static class MenuScene
    {
        private const string MainMenuScene = "MainMenu";
        private const string ArtRootName = "Art";
        private const string CharacterName = "BeatrixMainMenu";
        private const string CameraRootName = "FPSCamera";
        private const float GroundRayHeight = 5f;  // ray starts this far above her new spot (world units)
        private const float GroundRayLength = 20f;
        private const string BackgroundName = "Slimecow Static Background";
        private const int BackgroundSorting = -2; // behind TitleUI (-1) and MainMenuUI (0)
        // 3D roots switched off by a static image (scene dump). Everything else (contexts, directors, UI) stays.
        private static readonly string[] StaticOffRoots = { ArtRootName, "Slimes", "Fallthrough Net", "Range Lights" };

        private static readonly RaycastHit[] Hits = new RaycastHit[16]; // reused

        private static Scene _scene; // the current main menu scene (invalid / unloaded outside it)
        private static GameObject _background;
        private static readonly List<GameObject> Deactivated = new List<GameObject>();
        private static readonly List<Camera> DisabledCameras = new List<Camera>();
        private static Sprite _image;    // the static image for this menu load (null = Animated)
        private static bool _imageOwned; // loaded by us: freed when replaced or when the menu unloads

        /// <summary>
        /// The static image chosen for this menu load, for the loading cover; null when the background is Animated
        /// (the cover then uses the game's loading image). Set by <see cref="Apply"/>.
        /// </summary>
        internal static Sprite CurrentImage => _image;

        /// <summary>Subscribes to the setting and scene unloads (whole session, so no unregister). Call once.</summary>
        internal static void Init()
        {
            ModSettings.MenuBackground.Changed += _ => { PickImage(); ApplyBackground(); };
            SceneManager.sceneUnloaded += s => { if (s.name == MainMenuScene) FreeImage(); };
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
            PickImage();
            ApplyBackground();
        }

        // Resolves the setting to an image and loads it (freeing the previous one).
        private static void PickImage()
        {
            if (!_scene.IsValid() || !_scene.isLoaded) return; // applied on the next menu load
            try
            {
                FreeImage();
                string image = MenuBackgrounds.Resolve(ModSettings.MenuBackground.Value);
                if (image == MenuBackgrounds.Animated) return;
                _image = MenuBackgrounds.Load(image, out _imageOwned);
                if (_image == null) Main.Log.Warn($"MenuScene: background image '{image}' not found; animated instead.");
                else Main.Log.Debug($"MenuScene: background image '{image}'.");
            }
            catch (System.Exception e) { Main.Log.Error("MenuScene: loading the background image failed: " + e); }
        }

        private static void FreeImage()
        {
            if (_imageOwned) UiSprites.Free(_image);
            _image = null;
            _imageOwned = false;
        }

        private static void ApplyBackground()
        {
            if (!_scene.IsValid() || !_scene.isLoaded) return; // not on the main menu: applied on the next load
            try
            {
                if (_image != null) GoStatic();
                else GoAnimated();
            }
            catch (System.Exception e) { Main.Log.Error("MenuScene: switching the menu background failed: " + e); }
        }

        private static void GoStatic()
        {
            if (_background != null) Object.Destroy(_background); // another image: rebuilt below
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
            MenuCover.AddLoadingImage(_background.transform, _image);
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
