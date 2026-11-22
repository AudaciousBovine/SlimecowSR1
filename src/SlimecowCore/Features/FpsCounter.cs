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
        internal const string BindingId = "key.slimecow_fps"; // [CHANGED] internal: the settings key row finds the action by it
        internal const string BindingLabelKey = "key." + BindingId;
        internal const string BindingLabel = "Toggle FPS Counter";
        private const float BaseFontSize = 24f;
        private const int SortingOrder = 32000; // above the game's UI

        private static PlayerAction _toggle;
        private GameObject _root;
        private TextMeshProUGUI _text;
        private FpsCounterView _view;
        private string _fontName;          // font name last applied (avoids repeated font searches)
        private Material _material;        // own copy for the outline; null when no outline
        private TMP_FontAsset _materialFont; // font the outline copy was made from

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
            Apply();
            foreach (var s in LookSettings) s.AnyChanged += Apply; // [CHANGED] live changes, applied in place
        }

        protected override void OnDisable()
        {
            foreach (var s in LookSettings) s.AnyChanged -= Apply; // matching unregister
            Teardown();
        }

        // [CHANGED] Builds the objects once; Apply() sets their look. Previously every setting change destroyed and
        // rebuilt the counter, which left it blank until the next update interval (the "delay" Mistress saw).
        // [PERFORMANCE] Apply is a handful of property sets; no objects are created except the outline material
        //          when the outline is first turned on or the font changes.
        private void Build()
        {
            _root = new GameObject("Slimecow FPS Counter");
            Object.DontDestroyOnLoad(_root);

            var canvas = _root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = SortingOrder;

            var textObject = new GameObject("Text", typeof(RectTransform));
            textObject.transform.SetParent(_root.transform, false);

            _text = textObject.AddComponent<TextMeshProUGUI>();
            _text.enableWordWrapping = false;
            _text.raycastTarget = false;

            _view = _root.AddComponent<FpsCounterView>();
            _view.Text = _text;
            _view.Toggle = new MenuKey(_toggle); // [CHANGED] toggle works on the main menu too
        }

        private void Apply()
        {
            if (_text == null) return; // stale: torn down

            ApplyFont();
            _text.fontSize = BaseFontSize * ModSettings.FpsScale.Value;
            _text.alignment = UiAnchor.ToTextAlignment(ModSettings.FpsAnchor.Value);
            _text.color = ModSettings.FpsColor.Value;
            _text.fontStyle = ModSettings.FpsBold.Value ? FontStyles.Bold : FontStyles.Normal;
            ApplyOutline();

            var rect = _text.rectTransform;
            rect.sizeDelta = new Vector2(_text.fontSize * 12f, _text.fontSize * 1.5f); // room for "999 FPS (99.9 ms)"
            UiAnchor.Apply(rect, ModSettings.FpsAnchor.Value,
                new Vector2(ModSettings.FpsPaddingX.Value, ModSettings.FpsPaddingY.Value));

            _view.Interval = ModSettings.FpsUpdateInterval.Value;
            _view.ShowFrameTime = ModSettings.FpsShowFrameTime.Value;
            _view.RefreshSoon(); // [CHANGED] format / interval changes show at once, not at the next interval
        }

        // [CHANGED] Font lookup (searches all fonts) only when the font name actually changed.
        private void ApplyFont()
        {
            string name = ModSettings.FpsFontName.Value;
            if (_fontName == name && _text.font != null) return;
            _fontName = name;
            var font = GameFonts.Get(name);
            if (font != null) _text.font = font; // resets the text's material to the font's own
        }

        // Outline on our own material copy, so the game's text sharing the font material is untouched.
        // [SOURCE] TextMeshPro SDF shader properties (ShaderUtilities.ID_OutlineWidth / ID_OutlineColor, OUTLINE_ON).
        // [PERFORMANCE] The copy is made once and reused; remade only when the font changes.
        private void ApplyOutline()
        {
            float width = ModSettings.FpsOutlineWidth.Value;
            if (width <= 0f) { DropMaterial(); return; }

            if (_material == null || _materialFont != _text.font)
            {
                DropMaterial();
                _material = new Material(_text.font.material);
                _materialFont = _text.font;
            }
            _material.EnableKeyword(ShaderUtilities.Keyword_Outline);
            _material.SetFloat(ShaderUtilities.ID_OutlineWidth, width);
            _material.SetColor(ShaderUtilities.ID_OutlineColor, ModSettings.FpsOutlineColor.Value);
            _text.fontSharedMaterial = _material;
        }

        private void DropMaterial()
        {
            if (_material == null) return;
            if (_text != null && _text.font != null) _text.fontSharedMaterial = _text.font.material;
            Object.Destroy(_material);
            _material = null;
            _materialFont = null;
        }

        private void Teardown()
        {
            DropMaterial();
            if (_root != null) Object.Destroy(_root);
            _root = null;
            _text = null;
            _view = null;
            _fontName = null;
        }
    }
}
