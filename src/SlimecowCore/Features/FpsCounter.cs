using InControl;
using SlimecowCore.Settings;
using SRML.SR;
using TMPro;
using UnityEngine;

namespace SlimecowCore.Features
{
    // [CHANGED] FPS counter overlay: game font, configurable anchor / padding / scale / colour / outline, optional
    // toggle key. Now reads Core's JSON settings and rebuilds live when any of them changes.
    // [SOURCE] Overlay canvas + TextMeshProUGUI is standard Unity UI; keybind via SRML BindingRegistry
    //          (pattern from the VacBack decompile).
    // [PERFORMANCE] Built once on Enable and on setting changes (rare). Per-frame cost is in FpsCounterView (tiny).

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
        public override bool ConfigEnabled => ModSettings.FpsEnabled.Value;

        // Settings whose change rebuilds the counter (the enabled toggle is handled by the registry).
        private static Setting[] LookSettings => new Setting[]
        {
            ModSettings.FpsAnchor, ModSettings.FpsPaddingX, ModSettings.FpsPaddingY, ModSettings.FpsScale,
            ModSettings.FpsUpdateInterval, ModSettings.FpsShowFrameTime, ModSettings.FpsColor, ModSettings.FpsBold,
            ModSettings.FpsOutlineWidth, ModSettings.FpsOutlineColor, ModSettings.FpsFontName
        };

        public void PreLoad()
        {
            _toggle = BindingRegistry.RegisterBindedAction(BindingId); // no default binding
            TranslationPatcher.AddUITranslation(BindingLabelKey, BindingLabel);
        }

        protected override void OnEnable()
        {
            Build();
            foreach (var s in LookSettings) s.AnyChanged += Rebuild; // [CHANGED] live changes
        }

        protected override void OnDisable()
        {
            foreach (var s in LookSettings) s.AnyChanged -= Rebuild; // matching unregister
            Teardown();
        }

        private void Rebuild()
        {
            Teardown();
            Build();
        }

        private void Build()
        {
            _root = new GameObject("Slimecow FPS Counter");
            Object.DontDestroyOnLoad(_root);

            var canvas = _root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = SortingOrder;

            var textObject = new GameObject("Text", typeof(RectTransform));
            textObject.transform.SetParent(_root.transform, false);

            var text = textObject.AddComponent<TextMeshProUGUI>();
            var font = GameFonts.Get(ModSettings.FpsFontName.Value);
            if (font != null) text.font = font;
            text.fontSize = BaseFontSize * ModSettings.FpsScale.Value;
            text.enableWordWrapping = false;
            text.raycastTarget = false;
            text.alignment = UiAnchor.ToTextAlignment(ModSettings.FpsAnchor.Value);
            text.color = ModSettings.FpsColor.Value;
            if (ModSettings.FpsBold.Value) text.fontStyle = FontStyles.Bold;
            ApplyOutline(text);

            var rect = (RectTransform)textObject.transform;
            rect.sizeDelta = new Vector2(text.fontSize * 12f, text.fontSize * 1.5f); // room for "999 FPS (99.9 ms)"
            UiAnchor.Apply(rect, ModSettings.FpsAnchor.Value,
                new Vector2(ModSettings.FpsPaddingX.Value, ModSettings.FpsPaddingY.Value));

            var view = _root.AddComponent<FpsCounterView>();
            view.Text = text;
            view.Interval = ModSettings.FpsUpdateInterval.Value;
            view.ShowFrameTime = ModSettings.FpsShowFrameTime.Value;
            view.Toggle = new MenuKey(_toggle); // [CHANGED] toggle works on the main menu too
        }

        // Outline on our own material copy, so the game's text sharing the font material is untouched.
        // [SOURCE] TextMeshPro SDF shader properties (ShaderUtilities.ID_OutlineWidth / ID_OutlineColor, OUTLINE_ON).
        // [PERFORMANCE] One material copy per build; destroyed in Teardown.
        private void ApplyOutline(TMP_Text text)
        {
            float width = ModSettings.FpsOutlineWidth.Value;
            if (width <= 0f) return;

            _material = new Material(text.fontSharedMaterial);
            _material.EnableKeyword(ShaderUtilities.Keyword_Outline);
            _material.SetFloat(ShaderUtilities.ID_OutlineWidth, width);
            _material.SetColor(ShaderUtilities.ID_OutlineColor, ModSettings.FpsOutlineColor.Value);
            text.fontSharedMaterial = _material;
        }

        private void Teardown()
        {
            if (_root != null) Object.Destroy(_root);
            if (_material != null) Object.Destroy(_material);
            _root = null;
            _material = null;
        }
    }
}
