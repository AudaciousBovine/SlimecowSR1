using System;
using System.Collections;
using System.Collections.Generic;
using SlimecowCore.Settings;
using SlimecowCore.UI.Kit;
using UnityEngine;

namespace SlimecowCore.UI
{
    // [CHANGED] The settings window's content (frame, tabs, pages, colour picker, dialog, key rebinder), built once and
    // reused (Mistress: opening Settings hitched every time, ~90 ms on the main menu / ~260 ms in game, all of it our
    // build). Prebuilt hidden while the main menu loads, the first page at once and the other pages one per frame.
    // Each open moves it into a fresh SettingsWindow (the small BaseUI shell the game's menus wait on) and each close
    // moves it back, so the last tab stays selected. Rebuilt only when the language changed (every label would be
    // stale) or other mods' keys appeared.
    // [SOURCE] General practice (pooling a costly UI instead of rebuilding it); the timing log of 2026-11-22.
    // [PERFORMANCE] One full build per session (or language change), spread over frames. Open / close = re-parent
    //          plus a layout pass. Rows stay subscribed to their settings while hidden (a value update each, cheap).

    /// <summary>The cached settings content. Use <see cref="Prewarm"/> and <see cref="Acquire"/>.</summary>
    internal sealed class SettingsContent : MonoBehaviour
    {
        private const string HolderName = "Slimecow Settings Cache";
        private const string ParkedName = "Parked";
        private const string ContentName = "Content";
        private const string TitleText = "Settings"; // (Mistress) game + mod settings in one window
        private static readonly Vector2 WindowSize = new Vector2(1200f, 850f); // the game's Options MainPanel size

        private static Transform _parked; // inactive holder child: content waits here while closed
        private static Host _host;        // active holder: runs the page prebuild
        private static SettingsContent _cached;

        private readonly List<Action> _cleanup = new List<Action>(); // row unsubscribes, run when destroyed
        private SettingsLayout _layout;
        private string _culture;

        internal KitColorPicker Picker { get; private set; }
        internal KitDialog Dialog { get; private set; }
        internal KeyRebinder Rebinder { get; private set; }

        /// <summary>Builds the content ahead of time if it isn't ready (main menu load). Never throws.</summary>
        internal static void Prewarm()
        {
            try
            {
                bool added = PrepareGameOptions();
                if (added || !IsFresh()) Rebuild();
            }
            catch (Exception e) { Main.Log.Error("SettingsContent: prebuilding failed: " + e); }
        }

        /// <summary>The content for a window being opened (current game values; rebuilt first if stale). Null on failure.</summary>
        internal static SettingsContent Acquire()
        {
            bool added = PrepareGameOptions();
            if (added || !IsFresh()) Rebuild();
            return _cached;
        }

        /// <summary>Moves the content into an opening window.</summary>
        internal void AttachTo(Transform window) => transform.SetParent(window, false);

        /// <summary>Back to the hidden holder (window closing): popups and key listening end first.</summary>
        internal void Park()
        {
            EndPopups();
            if (_parked == null || _cached != this) { Discard(); return; } // replaced while open: drop it
            gameObject.SetActive(false); // while still in the window: tooltips hide on the window's canvas
            transform.SetParent(_parked, false);
            gameObject.SetActive(true);  // stays hidden: the holder is inactive
        }

        /// <summary>Cancels an open dialog (e.g. reverts the resolution), closes the picker, stops key listening.</summary>
        internal void EndPopups()
        {
            if (Dialog != null && Dialog.IsOpen) Dialog.Cancel();
            if (Picker != null && Picker.IsOpen) Picker.Close();
            if (Rebinder != null) Rebinder.Cancel();
        }

        // ---- Building ---------------------------------------------------------------------------------------------

        // Current values of the game's own options (they change outside our window). True if rows were added.
        private static bool PrepareGameOptions()
        {
            try
            {
                MainSettings.PrepareForWindow();
                GameplaySettings.PrepareForWindow();
                return ControlSettings.PrepareForWindow();
            }
            catch (Exception e) { Main.Log.Error("SettingsContent: reading the game's options failed: " + e); return false; }
        }

        private static bool IsFresh() => _cached != null && _cached._culture == CurrentCulture();

        private static string CurrentCulture() => SRSingleton<GameContext>.Instance.MessageDirector.GetCulture().Name;

        private static void Rebuild()
        {
            EnsureHolder();
            if (_cached != null)
            {
                var old = _cached;
                _cached = null;
                if (old.transform.parent == _parked) old.Discard(); // an open window keeps its copy until it closes
            }

            var root = Kit.Kit.NewRect(_parked, ContentName);
            Kit.Kit.Fill(root, 0f, 0f, 0f, 0f);
            var c = root.gameObject.AddComponent<SettingsContent>();
            c._culture = CurrentCulture();

            var frame = Kit.Kit.Window(root, TitleText, WindowSize);
            KeyCap.CloseKey(frame, () => { if (SettingsWindow.Current != null) SettingsWindow.Current.Close(); });
            c.Picker = KitColorPicker.Create(root);    // one per window, drawn above it, shared by all colour rows
            c.Dialog = KitDialog.Create(root);         // confirm dialog (e.g. keep resolution)
            c.Rebinder = root.gameObject.AddComponent<KeyRebinder>();
            try { c._layout = SettingsLayout.Build(frame, c._cleanup, c.Picker); }
            catch (Exception e) { Main.Log.Error("SettingsContent: building the layout failed: " + e); }
            _cached = c;
            if (c._layout != null) _host.StartCoroutine(c.BuildRemainingPages());
        }

        // Every other page, one per frame, so no single frame hitches. Stops if this content is replaced.
        private IEnumerator BuildRemainingPages()
        {
            foreach (var _ in _layout.BuildAllPages())
            {
                yield return null;
                if (this == null || _cached != this) yield break;
            }
            Main.Log.Debug("SettingsContent: all pages prebuilt.");
        }

        private static void EnsureHolder()
        {
            if (_parked != null) return;
            var holder = new GameObject(HolderName);
            DontDestroyOnLoad(holder);
            _host = holder.AddComponent<Host>();
            var parked = new GameObject(ParkedName);
            parked.transform.SetParent(holder.transform, false);
            parked.SetActive(false);
            _parked = parked.transform;
        }

        // [CHANGED] Unsubscribes the rows, then destroys. Explicit: Unity skips OnDestroy for objects that were never
        // active, and a prebuilt content that was never shown is exactly that (the leak gave NullReferenceExceptions in
        // the resolution / fullscreen handlers after a language change).
        private void Discard()
        {
            Unsubscribe();
            Destroy(gameObject);
        }

        private void Unsubscribe()
        {
            foreach (var undo in _cleanup) undo(); // matching unregister for every row subscription
            _cleanup.Clear();
            if (_cached == this) _cached = null;
        }

        private void OnDestroy() => Unsubscribe(); // e.g. destroyed with an open window on a scene change

        /// <summary>Runs the prebuild coroutine (lives on the always-active holder).</summary>
        private sealed class Host : MonoBehaviour { }
    }
}
