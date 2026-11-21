using InControl;
using Slimecow.Shared;
using SRML.SR;
using TMPro;
using UnityEngine;

namespace SlimecowQoL.Features
{
    // [CHANGED] FPS counter overlay: game font, configurable anchor / padding / scale, optional toggle key.
    // [SOURCE] Overlay canvas + TextMeshProUGUI is standard Unity UI; keybind via SRML BindingRegistry
    //          (pattern from the VacBack decompile).
    // [PERFORMANCE] Built once on Enable. Per-frame cost is in FpsCounterView (tiny).

    /// <summary>
    /// Shows an FPS counter everywhere (menu and in-game). The toggle key starts unbound and
    /// can be set in the game's controls menu.
    /// </summary>
    internal sealed class FpsCounter : FeatureBase, IPreLoadFeature
    {
        private const string BindingId = "key.slimecow_fps";
        private const string BindingLabelKey = "key." + BindingId;
        private const string BindingLabel = "Toggle FPS Counter";
        private const float BaseFontSize = 24f;
        private const int SortingOrder = 32000; // above the game's UI

        private static PlayerAction _toggle;
        private GameObject _root;
        private Material _material; // own copy for the outline; null when no outline

        public override string Name => "FpsCounter";
        public override bool ConfigEnabled => Config.fpsCounterEnabled;

        public void PreLoad()
        {
            _toggle = BindingRegistry.RegisterBindedAction(BindingId); // no default binding
            TranslationPatcher.AddUITranslation(BindingLabelKey, BindingLabel);
        }

        protected override void OnEnable()
        {
            _root = new GameObject("Slimecow FPS Counter");
            Object.DontDestroyOnLoad(_root);

            var canvas = _root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = SortingOrder;

            var textObject = new GameObject("Text", typeof(RectTransform));
            textObject.transform.SetParent(_root.transform, false);

            var text = textObject.AddComponent<TextMeshProUGUI>();
            var font = GameFonts.Get(Config.fpsFontName);
            if (font != null) text.font = font;
            text.fontSize = BaseFontSize * Mathf.Max(0.1f, Config.fpsScale);
            text.enableWordWrapping = false;
            text.raycastTarget = false;
            text.alignment = UiAnchor.ToTextAlignment(Config.fpsAnchor);
            text.color = ParseColor(Config.fpsColor, nameof(Config.fpsColor)); // [CHANGED] configurable colour
            if (Config.fpsBold) text.fontStyle = FontStyles.Bold; // [CHANGED]
            ApplyOutline(text);

            var rect = (RectTransform)textObject.transform;
            rect.sizeDelta = new Vector2(text.fontSize * 12f, text.fontSize * 1.5f); // room for "999 FPS (99.9 ms)"
            UiAnchor.Apply(rect, Config.fpsAnchor, new Vector2(Config.fpsPaddingX, Config.fpsPaddingY));

            var view = _root.AddComponent<FpsCounterView>();
            view.Text = text;
            view.Interval = Mathf.Max(0.1f, Config.fpsUpdateInterval);
            view.ShowFrameTime = Config.fpsShowFrameTime;
            view.ToggleAction = _toggle;
        }

        // [CHANGED] [SOURCE] Unity ColorUtility.TryParseHtmlString. Move to Shared once a second UI needs it.
        /// <summary>Parses "#RRGGBB" / "#RRGGBBAA" (the "#" is optional). Returns white and logs a warning if invalid.</summary>
        private static Color ParseColor(string value, string settingName)
        {
            string hex = string.IsNullOrEmpty(value) || value[0] == '#' ? value : "#" + value;
            if (ColorUtility.TryParseHtmlString(hex, out var color)) return color;
            Log.Warn($"{settingName} '{value}' is not a valid colour, using white.");
            return Color.white;
        }

        // [CHANGED] Outline on our own material copy, so the game's text sharing the font material is untouched.
        // [SOURCE] TextMeshPro SDF shader properties (ShaderUtilities.ID_OutlineWidth / ID_OutlineColor, OUTLINE_ON).
        // [PERFORMANCE] One material copy, made once; destroyed in OnDisable.
        private void ApplyOutline(TMP_Text text)
        {
            float width = Mathf.Clamp01(Config.fpsOutlineWidth);
            if (width <= 0f) return;

            _material = new Material(text.fontSharedMaterial);
            _material.EnableKeyword(ShaderUtilities.Keyword_Outline);
            _material.SetFloat(ShaderUtilities.ID_OutlineWidth, width);
            _material.SetColor(ShaderUtilities.ID_OutlineColor, ParseColor(Config.fpsOutlineColor, nameof(Config.fpsOutlineColor)));
            text.fontSharedMaterial = _material;
        }

        protected override void OnDisable()
        {
            if (_root != null) Object.Destroy(_root);
            if (_material != null) Object.Destroy(_material); // [CHANGED] matching teardown for the outline material
            _root = null;
            _material = null;
        }
    }
}
