using System;
using SlimecowCore.Settings;
using SlimecowCore.UI.Kit;
using UnityEngine;
using UnityEngine.UI;

namespace SlimecowCore.UI
{
    // [CHANGED] The Slimecow settings window, built from the Slimecow UI kit (no cloned game controls). A BaseUI, so
    // the game's menus can wait on it (they hide themselves and come back on close) and Escape closes it.
    // [SOURCE] BaseUI decompile (Close, onDestroy, Escape via SRInput.PauseActions.cancel). Window size, canvas
    //          scaling and the Esc key position are read from the game's Options prefab when available (numbers only).
    // [PERFORMANCE] [CHANGED] A light shell per open (canvas + BaseUI); the content is cached (SettingsContent).
    //          BaseUI.Update reads one key per frame while open.

    /// <summary>Game-styled settings window. Create with <see cref="Create"/>; saves all settings when closed.</summary>
    public sealed class SettingsWindow : BaseUI
    {
        private const string WindowName = "Slimecow Settings";
        private static readonly Vector2 ReferenceResolution = new Vector2(1920f, 1080f);

        // [CHANGED] The content is cached (SettingsContent); this window is only its shell, created per open so the
        // game's menus can keep waiting for it to be destroyed.
        private SettingsContent _content;

        /// <summary>
        /// Opens the window (active) around the cached content (built now if not ready). The caller hooks it into the
        /// current menu (see MenuButtons).
        /// </summary>
        public static SettingsWindow Create()
        {
            var root = new GameObject(WindowName);
            root.SetActive(false); // add BaseUI etc. before anything Awakes
            SetupCanvas(root);
            var window = root.AddComponent<SettingsWindow>();
            window._back = new MenuKey(MenuKeys.Back);
            try
            {
                window._content = SettingsContent.Acquire();
                if (window._content != null) window._content.AttachTo(root.transform);
            }
            catch (Exception e) { Main.Log.Error("SettingsWindow: preparing the content failed: " + e); }
            root.SetActive(true);
            Current = window;
            return window;
        }

        private KitColorPicker Picker => _content != null ? _content.Picker : null;

        /// <summary>[CHANGED] This window's confirm dialog (drawn above everything in it).</summary>
        internal KitDialog Dialog => _content != null ? _content.Dialog : null;

        /// <summary>[CHANGED] This window's key rebinder (one slot at a time).</summary>
        internal KeyRebinder Rebinder => _content != null ? _content.Rebinder : null;
        private MenuKey _back;

        /// <summary>[CHANGED] The open settings window, or null.</summary>
        internal static SettingsWindow Current { get; private set; }

        /// <summary>[CHANGED] Opens the game's own Options window; Settings reopens when it closes.</summary>
        internal static void OpenVanillaOptions() =>
            OpenGameWindow(m => m.optionsUI, p => p.optionsUI, "Options");

        /// <summary>[CHANGED] Opens the game's Manage DLC window (main menu only); Settings reopens when it closes.</summary>
        internal static void OpenManageDlc() => OpenGameWindow(m => m.manageDLCUI, null, "Manage DLC");

        /// <summary>[CHANGED] Opens the game's About window (main menu only); Settings reopens when it closes.</summary>
        internal static void OpenAbout() => OpenGameWindow(m => m.creditsUI, null, "About");

        /// <summary>
        /// [CHANGED] Closes this window, opens a game window the way its menu button does, and reopens Settings when
        /// that window closes (Mistress). The game window opens after ours is destroyed (once the menu is shown again),
        /// so the menu hides correctly; ours reopens after the menu re-shows itself for the game window.
        /// [SOURCE] MainMenuUI.InstantiateAndWaitForDestroy / PauseMenu.InstantiateAndWait decompiles.
        /// </summary>
        private static void OpenGameWindow(Func<MainMenuUI, GameObject> fromMainMenu, Func<PauseMenu, GameObject> fromPause,
                                           string what)
        {
            void Open()
            {
                var mainMenu = FindObjectOfType<MainMenuUI>();
                var pause = SRSingleton<PauseMenu>.Instance;
                GameObject opened = null;
                if (mainMenu != null && fromMainMenu != null) opened = mainMenu.InstantiateAndWaitForDestroy(fromMainMenu(mainMenu));
                else if (pause != null && fromPause != null) opened = pause.InstantiateAndWait(fromPause(pause));
                else { Main.Log.Warn($"SettingsWindow: {what} can't be opened here."); return; }

                var ui = opened != null ? opened.GetComponent<BaseUI>() : null;
                if (ui != null) ui.onDestroy += () => Reopen(mainMenu);
            }

            var window = Current;
            if (window == null) { Open(); return; }
            window.onDestroy += Open;
            window.Close();
        }

        private static void Reopen(MainMenuUI mainMenu)
        {
            if (mainMenu != null) MenuButtons.OpenFromMainMenu(mainMenu);
            else if (SRSingleton<PauseMenu>.Instance != null) MenuButtons.OpenFromPauseMenu(SRSingleton<PauseMenu>.Instance); // [CHANGED]
            else Create();
        }

        // [CHANGED] Esc (the game's cancel) or Menu Back steps out one level: the picker first, then the window.
        // Ignored while typing, so a "q" in a text box (or Esc leaving it) doesn't close anything.
        // Replaces BaseUI.Update (which only knows cancel). [SOURCE] BaseUI decompile (Update / OnCancelPressed).
        // [PERFORMANCE] Per frame while open: two key reads and a cached text-focus check.
        public override void Update()
        {
            bool back = _back != null && _back.WasPressed(); // read every frame: MenuKey tracks the previous frame
            bool cancel = SRInput.PauseActions.cancel.WasPressed;
            if (!(back || cancel) || MenuKeys.TypingInTextField()) return;
            if (Rebinder != null && Rebinder.IsListening) return; // [CHANGED] the key goes to the binding (Esc cancels it)

            if (Dialog != null && Dialog.IsOpen) Dialog.Cancel(); // [CHANGED] frontmost popup first
            else if (Picker != null && Picker.IsOpen) Picker.Close();
            else Close();
        }

        // Overlay canvas scaled like the game's windows; input lock like the Options window.
        internal static void SetupCanvas(GameObject root) // [CHANGED] internal: the Save Manager uses it too
        {
            var prefab = UiTemplates.OptionsPrefab; // only read for its numbers, nothing is cloned
            var srcCanvas = prefab != null ? prefab.GetComponent<Canvas>() : null;
            var srcScaler = prefab != null ? prefab.GetComponent<CanvasScaler>() : null;

            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            if (srcCanvas != null) canvas.sortingOrder = srcCanvas.sortingOrder;

            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ReferenceResolution;
            if (srcScaler != null)
            {
                scaler.uiScaleMode = srcScaler.uiScaleMode;
                scaler.referenceResolution = srcScaler.referenceResolution;
                scaler.screenMatchMode = srcScaler.screenMatchMode;
                scaler.matchWidthOrHeight = srcScaler.matchWidthOrHeight;
            }

            root.AddComponent<GraphicRaycaster>();
            root.AddComponent<UIInputLocker>();
        }

        /// <summary>Always closeable (BaseUI's default check needs SceneContext, which the main menu doesn't have).</summary>
        public override bool Closeable() => true; // public: the publicizer makes the game's protected members public

        /// <summary>[CHANGED] Hands the content back to the cache, then closes as usual.</summary>
        public override void Close()
        {
            ParkContent();
            base.Close();
        }

        private void ParkContent()
        {
            var content = _content;
            _content = null;
            if (content == null) return;
            try { content.Park(); }
            catch (Exception e) { Main.Log.Error("SettingsWindow: parking the content failed: " + e); }
        }

        public override void OnDestroy()
        {
            if (Current == this) Current = null;
            // Destroyed without Close (e.g. scene change): the content goes down with us (rebuilt on the next open);
            // re-parenting during destruction isn't safe. Unanswered questions still count as cancelled.
            if (_content != null)
            {
                try { _content.EndPopups(); }
                catch (Exception e) { Main.Log.Error("SettingsWindow: closing popups failed: " + e); }
                _content = null;
            }
            CoreSettings.SaveAll(); // agreed: save when the settings UI closes (and on quit)
            CoreSettings.SaveGameProfileIfChanged(); // [CHANGED] the game's own options, like vanilla's Options close
            base.OnDestroy();
        }
    }
}
