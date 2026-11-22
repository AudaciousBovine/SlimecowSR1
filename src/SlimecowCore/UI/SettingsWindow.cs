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
    // [PERFORMANCE] Built on open, destroyed on close. BaseUI.Update reads one key per frame while open.

    /// <summary>Game-styled settings window. Create with <see cref="Create"/>; saves all settings when closed.</summary>
    public sealed class SettingsWindow : BaseUI
    {
        private const string WindowName = "Slimecow Settings";
        private const string TitleText = "Settings"; // [CHANGED] (Mistress) game + mod settings in one window
        private static readonly Vector2 WindowSize = new Vector2(1200f, 850f); // the game's Options MainPanel size
        private static readonly Vector2 ReferenceResolution = new Vector2(1920f, 1080f);

        // Unsubscribe actions for every setting event the rows subscribed to; run on close.
        private readonly System.Collections.Generic.List<System.Action> _cleanup = new System.Collections.Generic.List<System.Action>();

        /// <summary>Builds the window (active). The caller hooks it into the current menu (see MenuButtons).</summary>
        public static SettingsWindow Create()
        {
            var root = new GameObject(WindowName);
            root.SetActive(false); // add BaseUI etc. before anything Awakes
            SetupCanvas(root);
            var window = root.AddComponent<SettingsWindow>();

            var frame = Kit.Kit.Window(root.transform, TitleText, WindowSize);
            KeyCap.CloseKey(frame, window.Close); // [CHANGED] shared close key (same size / spot in every window)
            root.SetActive(true);

            // [CHANGED] One colour picker per window, shared by all colour rows (drawn above the window).
            window._picker = KitColorPicker.Create(root.transform);
            window.Dialog = KitDialog.Create(root.transform); // [CHANGED] confirm dialog (e.g. keep resolution)
            window.Rebinder = root.AddComponent<KeyRebinder>(); // [CHANGED] "press a key" for key rows
            window._back = new MenuKey(MenuKeys.Back);
            Current = window;

            // Content: module tabs + setting rows. Built while active so layout can compute sizes.
            try { SettingsLayout.Build(frame, window._cleanup, window._picker); }
            catch (System.Exception e) { Main.Log.Error("SettingsWindow: building the content failed: " + e); }
            return window;
        }

        private KitColorPicker _picker;

        /// <summary>[CHANGED] This window's confirm dialog (drawn above everything in it).</summary>
        internal KitDialog Dialog { get; private set; }

        /// <summary>[CHANGED] This window's key rebinder (one slot at a time).</summary>
        internal KeyRebinder Rebinder { get; private set; }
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
            else Create(); // pause menu: entry point comes in a later step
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
            else if (_picker != null && _picker.IsOpen) _picker.Close();
            else Close();
        }

        // Overlay canvas scaled like the game's windows; input lock like the Options window.
        private static void SetupCanvas(GameObject root)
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

        public override void OnDestroy()
        {
            if (Current == this) Current = null;
            foreach (var undo in _cleanup) undo(); // matching unregister for every row subscription
            _cleanup.Clear();
            // [CHANGED] Unanswered question = cancel (e.g. revert the resolution). After the rows unsubscribed.
            if (Dialog != null && Dialog.IsOpen) Dialog.Cancel();
            CoreSettings.SaveAll(); // agreed: save when the settings UI closes (and on quit)
            CoreSettings.SaveGameProfileIfChanged(); // [CHANGED] the game's own options, like vanilla's Options close
            base.OnDestroy();
        }
    }
}
