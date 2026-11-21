using SlimecowCore.Settings;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SlimecowCore.UI
{
    // [CHANGED] The Slimecow settings window (sub-step 2: empty shell). A BaseUI, so the game's menus can wait on it
    // (MainMenuUI / PauseMenu hide themselves and come back on close) and Escape closes it.
    // [SOURCE] BaseUI decompile (Close, onDestroy, Escape via SRInput.PauseActions.cancel); window panel cloned from
    //          the Options prefab (UiTemplates) while inactive, so none of the Options logic runs.
    // [PERFORMANCE] Built on open, destroyed on close. BaseUI.Update reads one key per frame while open.

    /// <summary>Game-styled settings window. Create with <see cref="Create"/>; saves all settings when closed.</summary>
    public sealed class SettingsWindow : BaseUI
    {
        private const string WindowName = "Slimecow Settings";
        private const string TitleText = "Slimecow";

        /// <summary>
        /// Builds the window (active). Returns null if the game's templates aren't available (logged).
        /// The caller hooks it into the current menu (see MenuButtons).
        /// </summary>
        public static SettingsWindow Create()
        {
            var prefab = UiTemplates.OptionsPrefab;
            var panelTemplate = UiTemplates.Options(UiTemplates.MainPanel);
            if (prefab == null || panelTemplate == null) return null;

            var root = new GameObject(WindowName);
            root.SetActive(false); // build while inactive: cloned game scripts don't Awake until we're done
            CopyCanvas(prefab, root);

            var panel = Instantiate(panelTemplate.gameObject, root.transform, false);
            panel.name = UiTemplates.MainPanel;
            StripPanel(panel.transform);

            var window = root.AddComponent<SettingsWindow>();
            window.SetupTitle(panel.transform);
            window.SetupCloseButton(panel.transform);

            root.SetActive(true);

            // [CHANGED] Content: module list + setting rows. Built while active so layout can compute sizes.
            try { SettingsLayout.Build(panel.transform, window._cleanup); }
            catch (System.Exception e) { Main.Log.Error("SettingsWindow: building the content failed: " + e); }
            return window;
        }

        // Unsubscribe actions for every setting event the rows subscribed to; run on close.
        private readonly System.Collections.Generic.List<System.Action> _cleanup = new System.Collections.Generic.List<System.Action>();

        // Canvas, scaler and input lock like the Options window, so it layers and scales the same way.
        private static void CopyCanvas(GameObject prefab, GameObject root)
        {
            var srcCanvas = prefab.GetComponent<Canvas>();
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            if (srcCanvas != null) canvas.sortingOrder = srcCanvas.sortingOrder;

            var srcScaler = prefab.GetComponent<CanvasScaler>();
            var scaler = root.AddComponent<CanvasScaler>();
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

        // Removes the Options-specific content; keeps the panel, title and close button.
        private static void StripPanel(Transform panel)
        {
            DestroyChild(panel, UiTemplates.TabsPanelName);
            DestroyChild(panel, UiTemplates.ContentPanelName);
        }

        private static void DestroyChild(Transform parent, string name)
        {
            var child = parent.Find(name);
            if (child != null) DestroyImmediate(child.gameObject);
        }

        private void SetupTitle(Transform panel)
        {
            var title = panel.Find(UiTemplates.Title);
            if (title == null) { Main.Log.Warn("SettingsWindow: no title in template."); return; }
            var xlate = title.GetComponent<XlateText>();
            if (xlate != null) DestroyImmediate(xlate); // would replace our text with the "Options" translation
            var text = title.GetComponent<TMP_Text>();
            if (text != null) text.text = TitleText;
        }

        // [CHANGED] The game's × is replaced by an "Esc" keycap in the same spot and the same pink (Mistress's design):
        // it shows the key that closes the window, and clicking it closes too.
        private const string CloseKeyLabel = "Esc";
        private const float CloseKeyHeight = 52f;
        private static readonly Color CloseKeyTint = new Color32(0xEA, 0x61, 0x91, 0xFF); // the × circle's pink
        private static readonly Color CloseKeyText = Color.white;

        private void SetupCloseButton(Transform panel)
        {
            var close = panel.Find(UiTemplates.CloseButton) as RectTransform;

            var key = KeyCap.Create(panel, CloseKeyLabel, CloseKeyHeight, CloseKeyTint, CloseKeyText);
            key.MakeClickable(Close); // vanilla hover / press colours (KeyCap constants)
            var keyRect = (RectTransform)key.transform;
            if (close != null)
            {
                keyRect.anchorMin = close.anchorMin;
                keyRect.anchorMax = close.anchorMax;
                keyRect.pivot = close.pivot;
                keyRect.anchoredPosition = close.anchoredPosition;
                DestroyImmediate(close.gameObject);
            }
            else
            {
                keyRect.anchorMin = keyRect.anchorMax = keyRect.pivot = Vector2.one;
                Main.Log.Warn("SettingsWindow: no close button in template; Esc key placed at the top-right corner.");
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
