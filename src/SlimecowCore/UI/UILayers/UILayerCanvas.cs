using UnityEngine;
using UnityEngine.UI;

namespace Slimecow.Core.UI
{
    // [CHANGED] 2026-11-26: new (Mistress's UI layers, docs/plan.md → "UI layers"). Every menu layer and pinned piece
    // gets its own canvas from here, so the draw order lives in one place: the bands below. The layer stack
    // (UILayerStack, later) moves layers inside the Layers band.
    // [SOURCE] Our old LanguageCorner / SettingsWindow canvases; general desktop window-manager practice (bands).
    // [PERFORMANCE] One canvas per call, built once per owner. Nothing per frame.

    /// <summary>Draw-order bands for Slimecow's own canvases, lowest first. All sit above the game's menus.</summary>
    public enum UIBand
    {
        /// <summary>Full-screen backgrounds.</summary>
        Background,
        /// <summary>Menu layers (windows); the layer stack orders them inside the band.</summary>
        Layers,
        /// <summary>Pieces that are always there, outside the stack (e.g. the language selector).</summary>
        Pinned,
        /// <summary>Popups and tooltips.</summary>
        Popups,
        /// <summary>Screen transitions.</summary>
        Transition,
    }

    /// <summary>Builds Slimecow's own canvases in their draw-order band.</summary>
    public static class UILayerCanvas
    {
        // Band orders (Mistress, 2026-11-26). Above the game's menus (around 0), below its loading screen (999).
        /// <summary>Draw order of <see cref="UIBand.Background"/>.</summary>
        public const int BackgroundOrder = 10;
        /// <summary>Lowest draw order of <see cref="UIBand.Layers"/>.</summary>
        public const int LayersFirstOrder = 100;
        /// <summary>Highest draw order of <see cref="UIBand.Layers"/>.</summary>
        public const int LayersLastOrder = 399;
        /// <summary>Draw-order step between two stacked layers (room for a layer's own lifted parts in between).</summary>
        public const int LayersStep = 10;
        /// <summary>Draw order of <see cref="UIBand.Pinned"/>.</summary>
        public const int PinnedOrder = 500;
        /// <summary>Draw order of <see cref="UIBand.Popups"/>.</summary>
        public const int PopupsOrder = 600;
        /// <summary>Draw order of <see cref="UIBand.Transition"/>.</summary>
        public const int TransitionOrder = 900;

        /// <summary>The draw order a new canvas in <paramref name="band"/> starts at.</summary>
        public static int OrderOf(UIBand band)
        {
            switch (band)
            {
                case UIBand.Background: return BackgroundOrder;
                case UIBand.Layers: return LayersFirstOrder;
                case UIBand.Pinned: return PinnedOrder;
                case UIBand.Popups: return PopupsOrder;
                default: return TransitionOrder;
            }
        }

        /// <summary>
        /// A new screen-space canvas named <paramref name="name"/> in <paramref name="band"/>, kept across scene loads,
        /// taking clicks. Scales like <paramref name="scaleFrom"/> (a game canvas, so copied parts keep their size); a
        /// constant-pixel scaler when it's null or has none. Destroy its game object when done.
        /// </summary>
        public static Canvas Create(string name, UIBand band, Canvas scaleFrom)
        {
            var root = new GameObject(name);
            Object.DontDestroyOnLoad(root);
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = OrderOf(band);
            CopyScaler(scaleFrom, root.AddComponent<CanvasScaler>());
            root.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        /// <summary>
        /// [CHANGED] Makes <paramref name="to"/> scale like <paramref name="from"/>'s root canvas (e.g. a game menu), so
        /// copied layouts keep their size. No-op if <paramref name="from"/> has no scaler.
        /// </summary>
        public static void CopyScaler(Canvas from, CanvasScaler to)
        {
            var src = from != null ? from.rootCanvas.GetComponent<CanvasScaler>() : null;
            if (src == null) return;
            to.uiScaleMode = src.uiScaleMode;
            to.referenceResolution = src.referenceResolution;
            to.screenMatchMode = src.screenMatchMode;
            to.matchWidthOrHeight = src.matchWidthOrHeight;
            to.scaleFactor = src.scaleFactor;
        }
    }
}
