using UnityEngine;
using UnityEngine.SceneManagement;
using Slimecow.Core.UI;

namespace Slimecow.Core.Foundation
{
    // The title screen's background (Mistress, 2026-11-27): a random picture per visit (UIBackgrounds.Random) behind the
    // game's logo and buttons, with the menu's 3D scene switched off behind it. Random only until the Options menu
    // brings a setting (vanilla 3D / random / time of day).
    // - Cameras: only their Camera components are disabled (FPSCamera also holds the AudioListener: music keeps playing).
    // - 3D roots deactivated (names from the scene dump), and [CHANGED] 2026-12-01 every top-level actor (the menu's
    //   slimes sit at the scene's top level; found with a temporary probe); directors and UI untouched. The game itself deactivates
    //   "Slimes" while loading (DisableDuringLoading), so that one is known safe. Beatrix (in "Art") goes too.
    // - The canvas lives in the MainMenu scene, so it, the switched-off objects and the picture all go with the scene.
    // [CHANGED] 2026-11-27: new; the static mode comes back from the old MenuScene (Legacy/UI/MenuScene.cs), without the
    // setting / switch-back for now.
    // [SOURCE] Our old MenuScene.GoStatic; scene dump (MainMenu roots).
    // [PERFORMANCE] Per menu visit: one pass over the scene's roots and one JPG decode (~20–40 ms, under the
    //               transition), freed when the menu goes. The 3D frame (SSAO, Bloom) and slime physics / AI stop while
    //               the menu is up, so the menu costs far less than vanilla. Nothing per frame.

    /// <summary>Puts a random picture behind the title screen and switches the menu's 3D scene off.</summary>
    internal static class TitleBackground
    {
        private const string RootName = "Slimecow Title Background";
        private const int SortingOrder = -2; // behind the game's TitleUI (-1) and MainMenuUI (0)
        private const string CameraRootName = "FPSCamera";
        // 3D roots switched off behind the picture (scene dump). Everything else (contexts, directors, UI) stays.
        private static readonly string[] OffRoots = { "Art", "Slimes", "Fallthrough Net", "Range Lights" };
        private const string StandInName = "Slimecow Stand-in Camera";
        private const string MainCameraTag = "MainCamera"; // Unity's built-in tag; Camera.main looks for it

        /// <summary>Applies the background to the loaded main menu. Fail soft: the 3D menu stays (logged).</summary>
        internal static void Apply()
        {
            try { Build(); }
            catch (System.Exception e) { Main.Log.Error("TitleBackground: building the background failed: " + e); }
        }

        private static void Build()
        {
            var scene = SceneManager.GetSceneByName(VanillaTitle.SceneName);
            if (!scene.isLoaded) { Main.Log.Warn("TitleBackground: the main menu isn't loaded; background left out."); return; }

            string name = UIBackgrounds.Random();
            var sprite = UISpriteLibrary.LoadUncached(name);
            if (sprite == null) return; // logged by the library; the 3D menu stays

            var root = new GameObject(RootName);
            SceneManager.MoveGameObjectToScene(root, scene); // goes with the menu
            UISpriteLibrary.FreeWith(root, sprite);
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = SortingOrder;
            UILoadingScreen.AddPicture(root.transform, sprite);

            int cameras = 0, roots = 0, actors = 0;
            Camera main = null;
            foreach (var go in scene.GetRootGameObjects())
            {
                if (go.name == CameraRootName)
                    foreach (var cam in go.GetComponentsInChildren<Camera>(true))
                    {
                        if (!cam.enabled) continue;
                        if (main == null || cam.CompareTag(MainCameraTag)) main = cam;
                        cam.enabled = false;
                        cameras++;
                    }
                if (!go.activeSelf) continue;
                // [CHANGED] 2026-12-01 (Mistress: a Boom slime exploded on the menu): each actor (slime, food, ...) is
                // switched off on its own object as well. The game moves the menu's slimes (37) out of their group to the
                // scene's top level one frame later (found with temporary probes), so the group's off-switch alone
                // didn't hold; their own does, wherever they're moved.
                actors += SwitchOffActors(go);
                if (System.Array.IndexOf(OffRoots, go.name) >= 0) { go.SetActive(false); roots++; }
            }
            if (main != null) AddStandInCamera(root.transform, main.transform);
            if (Main.Log.DebugEnabled)
                Main.Log.Debug($"TitleBackground: '{name}' ({cameras} cameras, {roots} 3D roots and {actors} actors off, stand-in camera {(main != null ? "added" : "not needed")}).");
        }


        // Switches off every active actor at or under a top-level object (on its own object). Returns how many.
        // [PERFORMANCE] One GetComponentsInChildren per top-level object, once per menu visit.
        private static int SwitchOffActors(GameObject root)
        {
            int count = 0;
            foreach (var actor in root.GetComponentsInChildren<Identifiable>(false))
            {
                actor.gameObject.SetActive(false);
                count++;
            }
            return count;
        }

        // [CHANGED] 2026-11-27 (Mistress, option A): an empty camera where the menu camera was, tagged as the main
        // camera. The menu's slimes are still set up after we switch the 3D off (SceneContext.Start → slime
        // appearances), and parts of them face Camera.main (CameraFacingBillboard): with no main camera that threw
        // 12 NullReferenceExceptions per menu load (test 2026-11-27). Goes with the scene, like the rest.
        // [SOURCE] Player.log stack (CameraFacingBillboard.FaceCamera ← Awake); Unity: Camera.main = the first enabled
        //          camera tagged "MainCamera".
        // [PERFORMANCE] Draws nothing (culling mask 0, no clear, no HDR / MSAA / occlusion): near zero per frame. The
        //               full-screen picture covers the screen, so not clearing it is never seen.
        private static void AddStandInCamera(Transform parent, Transform at)
        {
            var go = new GameObject(StandInName);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(at.position, at.rotation);
            go.tag = MainCameraTag;
            var cam = go.AddComponent<Camera>();
            cam.cullingMask = 0;
            cam.clearFlags = CameraClearFlags.Nothing;
            cam.allowHDR = false;
            cam.allowMSAA = false;
            cam.useOcclusionCulling = false;
        }
    }
}
