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
        private const string TitleText = "Slimecow";
        private static readonly Vector2 WindowSize = new Vector2(1200f, 850f); // the game's Options MainPanel size
        private static readonly Vector2 ReferenceResolution = new Vector2(1920f, 1080f);

        // Esc keycap instead of the game's × (Mistress's design): shows the key that closes the window; clickable.
        private const string CloseKeyLabel = "Esc";
        private const float CloseKeyHeight = 52f;
        private static readonly Vector2 CloseKeyFallbackPosition = new Vector2(-10f, -10f); // used if no prefab data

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
            window.SetupCloseKey(frame);
            root.SetActive(true);

            // [CHANGED] One colour picker per window, shared by all colour rows (drawn above the window).
            window._picker = KitColorPicker.Create(root.transform);
            window._back = new MenuKey(MenuKeys.Back);

            // Content: module tabs + setting rows. Built while active so layout can compute sizes.
            try { SettingsLayout.Build(frame, window._cleanup, window._picker); }
            catch (System.Exception e) { Main.Log.Error("SettingsWindow: building the content failed: " + e); }
            return window;
        }

        private KitColorPicker _picker;
        private MenuKey _back;

        // [CHANGED] Esc (the game's cancel) or Menu Back steps out one level: the picker first, then the window.
        // Ignored while typing, so a "q" in a text box (or Esc leaving it) doesn't close anything.
        // Replaces BaseUI.Update (which only knows cancel). [SOURCE] BaseUI decompile (Update / OnCancelPressed).
        // [PERFORMANCE] Per frame while open: two key reads and a cached text-focus check.
        public override void Update()
        {
            bool back = _back != null && _back.WasPressed(); // read every frame: MenuKey tracks the previous frame
            bool cancel = SRInput.PauseActions.cancel.WasPressed;
            if (!(back || cancel) || MenuKeys.TypingInTextField()) return;

            if (_picker != null && _picker.IsOpen) _picker.Close();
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

        private void SetupCloseKey(RectTransform frame)
        {
            var key = KeyCap.Create(frame, CloseKeyLabel, CloseKeyHeight, UiStyle.Pink, UiStyle.TextLight);
            key.MakeClickable(Close);
            var rect = (RectTransform)key.transform;

            // Same spot as the game's × (position read from the Options prefab), else a fixed corner offset.
            var vanilla = UiTemplates.Options(UiTemplates.MainPanel + "/" + UiTemplates.CloseButton) as RectTransform;
            if (vanilla != null)
            {
                rect.anchorMin = vanilla.anchorMin;
                rect.anchorMax = vanilla.anchorMax;
                rect.pivot = vanilla.pivot;
                rect.anchoredPosition = vanilla.anchoredPosition;
            }
            else
            {
                rect.anchorMin = rect.anchorMax = Vector2.one;
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = CloseKeyFallbackPosition;
            }
        }

        /// <summary>Always closeable (BaseUI's default check needs SceneContext, which the main menu doesn't have).</summary>
        public override bool Closeable() => true; // public: the publicizer makes the game's protected members public

        public override void OnDestroy()
        {
            foreach (var undo in _cleanup) undo(); // matching unregister for every row subscription
            _cleanup.Clear();
            CoreSettings.SaveAll(); // agreed: save when the settings UI closes (and on quit)
            base.OnDestroy();
        }
    }
}
