using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Slimecow.Core.SettingsData;
using Slimecow.Core.UI;

namespace Slimecow.Core.Foundation
{
    // The title screen's background (Mistress, 2026-11-27): a picture behind the game's logo and buttons, with the
    // menu's 3D scene switched off behind it, or the game's own 3D scene.
    // - Cameras: only their Camera components are disabled (FPSCamera also holds the AudioListener: music keeps playing).
    // - 3D roots deactivated (names from the scene dump), and [CHANGED] 2026-12-01 every top-level actor (the menu's
    //   slimes sit at the scene's top level; found with a temporary probe); directors and UI untouched. The game itself deactivates
    //   "Slimes" while loading (DisableDuringLoading), so that one is known safe. Beatrix (in "Art") goes too.
    // - The canvas lives in the MainMenu scene, so it, the switched-off objects and the picture all go with the scene.
    // [CHANGED] 2026-11-27: new; the static mode comes back from the old MenuScene (Legacy/UI/MenuScene.cs).
    // [CHANGED] 2026-12-01 (Mistress): the Background setting (Vanilla 3D / Random / Time of Day / one picture; the old
    // "menuBackground" key, so older choices carry over), live on the menu. Everything switched off is remembered, so
    // Vanilla 3D switches exactly that back on; picture to picture only swaps the picture.
    // [CHANGED] 2026-12-02 (Mistress: one long list was disorganised): two settings, Background Mode (3D / Static /
    // Random / Day Synch) and Static Background (the picture; greyed unless Static). The old single setting
    // ("menuBackground") carries over once (CarryOverOldChoice), then leaves the file.
    // [SOURCE] Our old MenuScene.GoStatic / MenuBackgrounds; scene dump (MainMenu roots).
    // [PERFORMANCE] Per menu visit or setting change: one pass over the scene's roots and one JPG decode (~20–40 ms),
    //               the previous picture freed. With a picture the 3D frame (SSAO, Bloom) and slime physics / AI stop,
    //               so the menu costs far less than vanilla. Nothing per frame.

    /// <summary>Puts the chosen background behind the title screen (a picture with the 3D scene off, or the 3D scene).</summary>
    internal static class TitleBackground
    {
        private const string RootName = "Slimecow Title Background";
        private const int SortingOrder = -2; // behind the game's TitleUI (-1) and MainMenuUI (0)
        private const string CameraRootName = "FPSCamera";
        // 3D roots switched off behind the picture (scene dump). Everything else (contexts, directors, UI) stays.
        private static readonly string[] OffRoots = { "Art", "Slimes", "Fallthrough Net", "Range Lights" };
        private const string StandInName = "Slimecow Stand-in Camera";
        private const string MainCameraTag = "MainCamera"; // Unity's built-in tag; Camera.main looks for it

        // Mode values (the old setting's values where they existed: "Animated" was the 3D scene, "DaySync" the time of day).
        private const string Mode3D = "Animated";
        private const string ModeStatic = "Static";
        private const string ModeRandom = "Random";
        private const string ModeDaySync = "DaySync";
        private const string OldKey = "menuBackground"; // [CHANGED] 2026-12-02: retired, carried over once

        // Explicit static constructor: the settings below need Main.Log / the Core group (see CLAUDE.md lessons).
        static TitleBackground() { }

        /// <summary>[CHANGED] 2026-12-02 (Mistress): how the title screen's background is picked. Live on the menu.</summary>
        internal static readonly StringSetting Mode = CoreSettings.Group.String("titleBackgroundMode", ModeRandom,
                "Background Mode", "What's behind the title screen: the game's 3D scene, the picture chosen below, a " +
                "random picture each visit, or the ranch at your local time of day.", CoreSettings.GeneralTab)
            .WithChoices(new[] { Mode3D, ModeStatic, ModeRandom, ModeDaySync }, new[] { "3D", "Static", "Random", "Day Synch" })
            .InSection(CoreSettings.TitleScreenSection)
            .ShowIn(SettingsRegistry.MainTab, CoreSettings.GeneralTab, CoreSettings.TitleScreenSection);

        /// <summary>[CHANGED] 2026-12-02 (Mistress): the picture in Static mode (greyed in other modes). Live on the menu.</summary>
        internal static readonly StringSetting Picture = CoreSettings.Group.String("titleBackgroundPicture", FirstPicture(),
                "Static Background", "The picture behind the title screen in Static mode.", CoreSettings.GeneralTab)
            .WithChoices(UISpriteLibrary.Backgrounds, PictureLabels())
            .EnableWhen(() => Mode.Value == ModeStatic, Mode)
            .InSection(CoreSettings.TitleScreenSection)
            .ShowIn(SettingsRegistry.MainTab, CoreSettings.GeneralTab, CoreSettings.TitleScreenSection);

        private static string FirstPicture()
        {
            var pictures = UISpriteLibrary.Backgrounds;
            return pictures.Length > 0 ? pictures[0] : "";
        }

        private static string[] PictureLabels()
        {
            var pictures = UISpriteLibrary.Backgrounds;
            var labels = new string[pictures.Length];
            for (int i = 0; i < pictures.Length; i++) labels[i] = UIBackgrounds.EnglishName(pictures[i]);
            return labels;
        }

        /// <summary>
        /// [CHANGED] 2026-12-02: carries the retired single setting over (Main.PreLoad, after the Core group loads):
        /// "Animated" / "Random" / "DaySync" keep their mode, a picture becomes Static with that picture. Once: the old
        /// key leaves the file. Fail soft: unknown values are dropped (the defaults stay).
        /// </summary>
        internal static void CarryOverOldChoice()
        {
            string old = CoreSettings.Group.TakeRetired(OldKey);
            if (old == null) return;
            if (old == Mode3D || old == ModeRandom || old == ModeDaySync) Mode.Value = old;
            else if (System.Array.IndexOf(UISpriteLibrary.Backgrounds, old) >= 0)
            {
                Mode.Value = ModeStatic;
                Picture.Value = old;
            }
            CoreSettings.Group.Save();
            Main.Log.Info($"TitleBackground: the old background choice '{old}' carried over to {Mode.Value}" +
                          (Mode.Value == ModeStatic ? $" / {Picture.Value}." : "."));
        }

        /// <summary>Declares the setting (Main.PreLoad, before the Core group loads) and follows it.</summary>
        internal static void DeclareSettings()
        {
            Mode.Changed += _ => OnSettingChanged(); // whole session, like the settings
            Picture.Changed += _ => { if (Mode.Value == ModeStatic) OnSettingChanged(); };
        }

        // This visit's state (all in the MainMenu scene, so gone with it; Unity-null checks guard what's left).
        private static bool _visiting;
        private static GameObject _root;
        private static Camera _mainCamera;
        private static GameObject _standIn; // one per visit, never destroyed while the menu is up
        private static readonly List<Camera> OffCameras = new List<Camera>();
        private static readonly List<GameObject> OffObjects = new List<GameObject>();

        /// <summary>Applies the background to the loaded main menu (each visit). Fail soft: the 3D menu stays (logged).</summary>
        internal static void Apply()
        {
            _visiting = true;
            _root = null;
            _mainCamera = null;
            _standIn = null;
            OffCameras.Clear();
            OffObjects.Clear();
            ApplyChoice();
        }

        // Live only while the main menu is up (otherwise the next visit applies it).
        private static void OnSettingChanged()
        {
            if (_visiting && SceneManager.GetSceneByName(VanillaTitle.SceneName).isLoaded) ApplyChoice();
        }

        private static void ApplyChoice()
        {
            try
            {
                var scene = SceneManager.GetSceneByName(VanillaTitle.SceneName);
                if (!scene.isLoaded) { Main.Log.Warn("TitleBackground: the main menu isn't loaded; background left out."); return; }
                if (Mode.Value == Mode3D) Restore3D();
                else ShowPicture(scene, Resolve(Mode.Value));
            }
            catch (System.Exception e) { Main.Log.Error("TitleBackground: applying the background failed: " + e); }
        }

        // The picture for a mode (Random / Day Synch picked now).
        private static string Resolve(string mode)
        {
            if (mode == ModeRandom) return UIBackgrounds.Random();
            if (mode == ModeDaySync) return UIBackgrounds.ForTimeOfDay();
            return Picture.Value;
        }

        private static void ShowPicture(Scene scene, string name)
        {
            var sprite = UISpriteLibrary.LoadUncached(name);
            if (sprite == null) return; // logged by the library; what's there stays

            if (_root != null) Object.Destroy(_root); // frees the previous picture (FreeWith)
            _root = new GameObject(RootName);
            SceneManager.MoveGameObjectToScene(_root, scene); // goes with the menu
            UISpriteLibrary.FreeWith(_root, sprite);
            var canvas = _root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = SortingOrder;
            UILoadingScreen.AddPicture(_root.transform, sprite);

            int cameras = SwitchCamerasOff(scene);
            if (_mainCamera != null && _standIn == null) _standIn = AddStandInCamera(_mainCamera.transform);
            if (Main.Log.DebugEnabled)
                Main.Log.Debug($"TitleBackground: '{name}' ({cameras} cameras off, stand-in camera {(_standIn != null ? "in place" : "not needed")}).");
            SwitchSceneOffLater(scene);
        }

        // The cameras go at once (the picture covers the screen from now on).
        private static int SwitchCamerasOff(Scene scene)
        {
            int cameras = 0;
            foreach (var go in scene.GetRootGameObjects())
            {
                if (go.name != CameraRootName) continue;
                foreach (var cam in go.GetComponentsInChildren<Camera>(true))
                {
                    if (!cam.enabled || cam.gameObject == _standIn) continue; // [CHANGED] ours stays on (it's a child of the game's camera)
                    if (_mainCamera == null || cam.CompareTag(MainCameraTag)) _mainCamera = cam;
                    cam.enabled = false;
                    OffCameras.Add(cam);
                    cameras++;
                }
            }
            return cameras;
        }

        // [CHANGED] 2026-12-01 (Mistress, option A): the 3D groups and actors go a few frames later, once the menu's
        // slimes have run their Start. Switched off before it, they never finished setting up, and switching them back
        // on (Vanilla 3D) threw every frame (SlimeEmotions null, RegionRegistry KeyNotFound; test 2026-12-01). Off and
        // on again after setup is the game's own pattern (DisableDuringLoading on "Slimes"). Under the picture, unseen.
        // Runs on the game's MainMenuUI, so it stops with the menu.
        // [PERFORMANCE] One short coroutine per picture shown; the pass itself as before.
        private const int SettleFrames = 2;

        private static void SwitchSceneOffLater(Scene scene)
        {
            var menu = VanillaMainMenu.Menu();
            if (menu != null) menu.StartCoroutine(SwitchSceneOffAfterSettling(scene));
            else SwitchSceneOff(scene); // no runner: at once (logged as usual)
        }

        private static IEnumerator SwitchSceneOffAfterSettling(Scene scene)
        {
            for (int i = 0; i < SettleFrames; i++) yield return null;
            if (_root == null || !scene.isLoaded) yield break; // back to Vanilla 3D meanwhile, or the menu is gone
            try { SwitchSceneOff(scene); }
            catch (System.Exception e) { Main.Log.Error("TitleBackground: switching the 3D scene off failed: " + e); }
        }

        // Switches off what's still on and remembers it (after a picture swap there's nothing new to find).
        private static void SwitchSceneOff(Scene scene)
        {
            int roots = 0, actors = 0;
            foreach (var go in scene.GetRootGameObjects())
            {
                if (!go.activeSelf) continue;
                // [CHANGED] 2026-12-01 (Mistress: a Boom slime exploded on the menu): each actor (slime, food, ...) is
                // switched off on its own object as well. The game moves the menu's slimes (37) out of their group to the
                // scene's top level one frame after Load (found with temporary probes), so the group's off-switch alone
                // didn't hold; their own does, wherever they are.
                actors += SwitchOffActors(go);
                if (System.Array.IndexOf(OffRoots, go.name) >= 0) { go.SetActive(false); OffObjects.Add(go); roots++; }
            }
            if (Main.Log.DebugEnabled && (roots > 0 || actors > 0))
                Main.Log.Debug($"TitleBackground: {roots} 3D roots and {actors} actors off.");
        }

        // [CHANGED] 2026-12-01: Vanilla 3D: removes the picture and switches back on exactly what we switched off (the
        // stand-in camera stays, see AddStandInCamera).
        private static void Restore3D()
        {
            if (_root != null) Object.Destroy(_root);
            _root = null;
            int cameras = 0, objects = 0;
            foreach (var cam in OffCameras)
                if (cam != null) { cam.enabled = true; cameras++; }
            foreach (var go in OffObjects)
                if (go != null) { go.SetActive(true); objects++; }
            OffCameras.Clear();
            OffObjects.Clear();
            if (Main.Log.DebugEnabled) Main.Log.Debug($"TitleBackground: vanilla 3D ({cameras} cameras and {objects} objects back on).");
        }

        // Switches off every active actor at or under a top-level object (on its own object). Returns how many.
        // [PERFORMANCE] One GetComponentsInChildren per top-level object, once per menu visit.
        private static int SwitchOffActors(GameObject root)
        {
            int count = 0;
            foreach (var actor in root.GetComponentsInChildren<Identifiable>(false))
            {
                actor.gameObject.SetActive(false);
                OffObjects.Add(actor.gameObject);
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
        // [CHANGED] 2026-12-01: one per visit, a child of the game's camera (so it sits wherever that one is), kept when
        // switching to Vanilla 3D or another picture. The sea, reflections and billboards remember Camera.main when they
        // start; a destroyed stand-in made them throw every frame (test 2026-12-01: seaFollowCamera,
        // reflectionFollowCamera, CameraFacingBillboard). Goes with the scene.
        private static GameObject AddStandInCamera(Transform gameCamera)
        {
            var go = new GameObject(StandInName);
            go.transform.SetParent(gameCamera, false); // local zero: exactly the game camera's place
            go.tag = MainCameraTag;
            var cam = go.AddComponent<Camera>();
            cam.cullingMask = 0;
            cam.clearFlags = CameraClearFlags.Nothing;
            cam.allowHDR = false;
            cam.allowMSAA = false;
            cam.useOcclusionCulling = false;
            return go;
        }
    }
}
