using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using Slimecow.Core.SaveData;

namespace Slimecow.Core.Foundation
{
    // Runs the title screen in order (Mistress, 2026-11-26): the transition, the logo, the add-ons, the buttons (styled
    // a frame later; they also hook the Mods button and the language selector), then the entrance. At startup from
    // Main.Load (SRML loads mods inside the MainMenu scene load, so its sceneLoaded never reaches us), and again on every
    // return to the main menu from a save: then the transition shows the picture of the loading screen that brought us
    // there (Mistress: we'll add more loading screens).
    // [CHANGED] 2026-11-26: new; the start calls moved here from Main.Load (the old MenuButtons.OnSceneLoaded role).
    // [SOURCE] AutoSaveDirector decompile: returning to the menu loads "MainMenu" with the game's loading screen up and
    //          destroys it in its own sceneLoaded handler, registered after ours, so ours still sees it.
    // [PERFORMANCE] One scene-loaded listener for the session; per main menu load the same one-time setup as at
    //               startup. Nothing per frame.

    /// <summary>Starts the title screen at startup and on every return to the main menu.</summary>
    internal static class TitleSequence
    {
        /// <summary>Runs the title now and listens for later main menu loads. Call once, from Main.Load.</summary>
        internal static void Start()
        {
            SceneManager.sceneLoaded += OnSceneLoaded; // whole session, so no unregister
            Run(null);
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single || scene.name != VanillaTitle.SceneName) return;
            var picture = VanillaSprites.ActiveLoadingImage();
            if (Main.Log.DebugEnabled)
                Main.Log.Debug($"TitleSequence: back on the main menu (loading picture: {(picture != null ? picture.name : "none, default used")}).");
            Run(picture);
        }

        // The title pieces in order; each fails soft on its own (the transition is hidden on every path).
        private static void Run(Sprite picture)
        {
            try
            {
                TitleVersion.Apply();          // [CHANGED] 2026-11-29: our one-line version text (before the transition fades it in)
                TitleTransition.Show(picture); // TitleButtons hides it once the menu is ready
                TitleBackground.Apply();       // [CHANGED] 2026-11-27: the Background setting (picture with the 3D off, or the 3D scene)
                TitleLogo.Apply();             // the game's logo bounces on hover / press
                TitleAddOns.Apply();           // Slimecow / Reslimed next to the logo, hidden until the entrance
                CareerSaveFolder.RefreshMainMenu(); // [CHANGED] 2026-12-01: Continue / Load Game for the current Career profile
                TitleButtons.Apply();          // bubbles + bounce, the Mods hook, the language selector (next frame)
                TitleEntrance.Start();         // plays the parts in order once the transition has faded
                VanillaAbout.Remember();       // [CHANGED] 2026-12-04: About opens from the pause menu's Options too
            }
            catch (Exception e)
            {
                Main.Log.Error("TitleSequence: starting the title failed: " + e);
                TitleTransition.Hide();
            }
        }
    }
}
