using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using Slimecow.Core.UI;

namespace Slimecow.Core.Foundation
{
    // [CHANGED] 2026-11-30: new (Mistress: the PauseScreen freezes the game and locks gameplay input; what's drawn on it
    // depends on the context, e.g. the PauseMenu on Esc; later the "Pause When Menu Open" modifier switches it; plan →
    // "Pause layer"). For now it wraps the game's own pause (the game stays the pause owner):
    // - Paused / PausedChanged: the game's pause screen turning on / off (a watcher on it).
    // - Ready: a game scene's pause menu exists (once per game scene), for pieces that change it (UIPauseMenu).
    // - While any of our layers is open, the game's PauseMenu component is off, so Esc only closes our top window
    //   (Mistress: Esc closes the top window first). It comes back one frame after the last one closes, so the Esc
    //   that closed it doesn't also unpause.
    // - Unpausing (Resume, Save & Quit, the scene unloading) closes all our layers (Mistress, 2026-11-30: 1a).
    // [SOURCE] PauseMenu decompile (Update: menu / cancel → UnPauseGame; PauseGame / UnPauseGame toggle pauseUI; game
    //          windows hide the PauseMenu object, not pauseUI). The watcher and its one-frame recheck come from
    //          UILanguageSelector; disabling the PauseMenu from the old MenuButtons.KeepBehind (Legacy).
    // [PERFORMANCE] Nothing per frame. A scene-load handler (whole session), a watcher reacting to the pause screen's
    //               on / off, and a reaction to layers opening / closing; each a few field reads / one coroutine.

    /// <summary>The game's pause, as seen by our menus.</summary>
    public static class PauseScreen
    {
        private const string HostName = "Slimecow Pause Screen";
        private static Host _host;
        private static bool _inited, _reenabling;

        /// <summary>True while the game's pause screen is on.</summary>
        public static bool Paused { get; private set; }

        /// <summary>Raised when <see cref="Paused"/> changes (a frame after the game's pause screen turns on / off).</summary>
        public static event Action<bool> PausedChanged;

        /// <summary>Raised once per game scene, when its pause menu exists (a frame after the scene loads).</summary>
        public static event Action Ready;

        /// <summary>Main.Load: starts watching scene loads and our layers (whole session). Safe to call twice.</summary>
        internal static void Init()
        {
            if (_inited) return;
            _inited = true;
            var go = new GameObject(HostName);
            UnityEngine.Object.DontDestroyOnLoad(go);
            _host = go.AddComponent<Host>();
            SceneManager.sceneLoaded += OnSceneLoaded;
            UILayerStack.Changed += UpdateGuard;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == VanillaTitle.SceneName || _host == null) return;
            _host.StartCoroutine(AttachNextFrame());
        }

        // The pause menu exists once the game scene's objects have woken up.
        private static IEnumerator AttachNextFrame()
        {
            yield return null;
            try
            {
                var ui = VanillaPauseMenu.PauseUi();
                if (ui == null || ui.GetComponent<Watcher>() != null) yield break; // not a game scene, or done already
                ui.AddComponent<Watcher>();
                Main.Log.Debug("PauseScreen: watching the game's pause screen.");
                RaiseReady();
            }
            catch (Exception e) { Main.Log.Error("PauseScreen: attaching to the pause menu failed: " + e); }
        }

        private static void RaiseReady()
        {
            var handlers = Ready;
            if (handlers == null) return;
            foreach (Action handler in handlers.GetInvocationList())
            {
                try { handler(); }
                catch (Exception e) { Main.Log.Error("PauseScreen: a Ready handler failed: " + e); }
            }
        }

        // Called by the watcher. Re-checked a frame later: the pause screen's own on / off state is what counts (it
        // stays on while a game window hides the pause menu).
        private static void PauseUiChanged(GameObject pauseUi)
        {
            if (_host != null) _host.StartCoroutine(Recheck(pauseUi));
        }

        private static IEnumerator Recheck(GameObject pauseUi)
        {
            yield return null;
            SetPaused(pauseUi != null && pauseUi.activeSelf);
        }

        private static void SetPaused(bool paused)
        {
            if (paused == Paused) return;
            Paused = paused;
            if (Main.Log.DebugEnabled) Main.Log.Debug($"PauseScreen: paused = {paused}.");
            if (!paused) UILayerStack.CloseAll(); // Mistress: unpausing closes everything
            UpdateGuard();
            var handlers = PausedChanged;
            if (handlers == null) return;
            foreach (Action<bool> handler in handlers.GetInvocationList())
            {
                try { handler(paused); }
                catch (Exception e) { Main.Log.Error("PauseScreen: a PausedChanged handler failed: " + e); }
            }
        }

        // ---- Esc guard ----------------------------------------------------------------------------------------------

        // Our layers open: the game's pause menu stops reading Esc. None open: it reads it again from the next frame.
        private static void UpdateGuard()
        {
            var menu = VanillaPauseMenu.Menu();
            if (menu == null) return;
            if (UILayerStack.Count > 0) menu.enabled = false;
            else if (!menu.enabled && !_reenabling && _host != null) _host.StartCoroutine(ReenableNextFrame());
        }

        private static IEnumerator ReenableNextFrame()
        {
            _reenabling = true;
            yield return null;
            _reenabling = false;
            var menu = VanillaPauseMenu.Menu();
            if (menu != null && UILayerStack.Count == 0) menu.enabled = true;
        }

        /// <summary>Runs coroutines (kept for the whole session).</summary>
        private sealed class Host : MonoBehaviour { }

        /// <summary>On the game's pause screen: reports it turning on / off.</summary>
        private sealed class Watcher : MonoBehaviour
        {
            private void OnEnable() => PauseUiChanged(gameObject);
            private void OnDisable() => PauseUiChanged(gameObject);
            private void OnDestroy() => SetPaused(false); // game scene unloaded (e.g. Save & Quit)
        }
    }
}
