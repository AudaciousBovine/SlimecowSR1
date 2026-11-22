using System;
using System.Collections.Generic;
using SlimecowCore.Settings;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SlimecowCore.UI.Kit
{
    // [CHANGED] Colour picker overlay (Mistress's layout):
    //   [Original | Current] [Preset dropdown] [Hex]
    //   [Save Preset] [Delete Preset]            (disabled until user presets exist)
    //   R / G / B / A: [slider] [value]          (fills in the channel's colour)
    // Changes apply live through the callback. Clicking "Original" reverts. Closes on Esc / Menu Back (handled by the
    // owning window), the Esc keycap, or a click outside the window.
    // [SOURCE] Kit controls (KitInputs / KitBasics); preset list from ColorPresets; hex helpers from ColorSetting.
    // [PERFORMANCE] Built once per settings window, hidden / shown after that. No per-frame work; the preset list is
    //          rebuilt only on open.

    /// <summary>A reusable colour picker popup. Create once under a canvas, then <see cref="Open"/> per colour.</summary>
    public sealed class KitColorPicker
    {
        private static readonly Vector2 WindowSize = new Vector2(640f, 540f); // 6 lines of 50 + gaps + padding
        private const float TitleSpace = 80f;
        private const float Padding = 28f;
        private const float LineGap = 14f;
        private const float SplitSwatchWidth = 110f;
        private const float PresetWidth = 230f;
        private const float HexWidth = 170f;
        private const float ChannelLabelWidth = 30f;
        private const float ChannelValueWidth = 90f;
        private const float CloseKeyHeight = 44f;
        private const string CloseKeyLabel = "Esc";
        private const string CustomPresetLabel = "Custom";
        private static readonly string[] ChannelNames = { "R", "G", "B", "A" };

        private GameObject _root;
        private TMP_Text _title;
        private Image _originalSwatch;
        private Image _currentSwatch;
        private TMP_Dropdown _presets;
        private InputField _hex;
        private readonly Slider[] _sliders = new Slider[4];
        private readonly InputField[] _values = new InputField[4];
        private readonly List<string> _presetNames = new List<string>();

        private Color _original;
        private Color _current;
        private Action<Color> _onChange;
        private bool _syncing;

        /// <summary>True while the picker is shown.</summary>
        public bool IsOpen => _root != null && _root.activeSelf;

        /// <summary>Builds the (hidden) picker as the last child of <paramref name="canvasRoot"/>, so it draws on top.</summary>
        public static KitColorPicker Create(Transform canvasRoot)
        {
            var picker = new KitColorPicker();
            picker.Build(canvasRoot);
            picker._root.SetActive(false);
            return picker;
        }

        /// <summary>
        /// Shows the picker for one colour. <paramref name="onChange"/> receives every change (live apply).
        /// </summary>
        public void Open(string title, Color color, Action<Color> onChange)
        {
            if (_root == null) return; // stale: its window was destroyed
            _title.text = title;
            _original = color;
            _onChange = onChange;
            _originalSwatch.color = color;
            RefreshPresetOptions();
            _root.SetActive(true);
            _root.transform.SetAsLastSibling();
            Show(color);
        }

        /// <summary>Hides the picker. Safe to call when it's already closed.</summary>
        public void Close()
        {
            if (_root != null) _root.SetActive(false);
            _onChange = null;
        }

        // ---- Changes ---------------------------------------------------------------------------------------------

        // Sets the colour from any control: updates the others and reports it.
        private void Set(Color color)
        {
            if (_syncing) return;
            Show(color);
            try { _onChange?.Invoke(color); }
            catch (Exception e) { Main.Log.Error("KitColorPicker: change handler failed: " + e); }
        }

        // Shows a colour in every control without reporting it.
        private void Show(Color color)
        {
            _current = color;
            _syncing = true;
            _currentSwatch.color = color;
            _hex.text = ColorSetting.ToHex(color);
            Color32 c = color;
            for (int i = 0; i < 4; i++)
            {
                byte v = Channel(c, i);
                _sliders[i].value = v;
                _values[i].text = v.ToString();
            }
            int preset = ColorPresets.IndexOf(color);
            _presets.value = preset >= 0 ? preset : _presetNames.Count - 1;
            _presets.RefreshShownValue();
            _syncing = false;
        }

        private void SetChannel(int channel, float value)
        {
            Color32 c = _current;
            byte v = (byte)Mathf.Clamp(Mathf.RoundToInt(value), 0, 255);
            if (channel == 0) c.r = v; else if (channel == 1) c.g = v; else if (channel == 2) c.b = v; else c.a = v;
            Set(c);
        }

        private static byte Channel(Color32 c, int channel) =>
            channel == 0 ? c.r : channel == 1 ? c.g : channel == 2 ? c.b : c.a;

        private void RefreshPresetOptions()
        {
            _presetNames.Clear();
            var presets = ColorPresets.All;
            for (int i = 0; i < presets.Count; i++) _presetNames.Add(presets[i].Name);
            _presetNames.Add(CustomPresetLabel); // last option
            _syncing = true;
            _presets.ClearOptions();
            _presets.AddOptions(_presetNames);
            _syncing = false;
        }

        // ---- Build -----------------------------------------------------------------------------------------------

        private void Build(Transform canvasRoot)
        {
            var root = Kit.NewRect(canvasRoot, "Colour Picker");
            Kit.Fill(root, 0f, 0f, 0f, 0f);
            _root = root.gameObject;

            // Shade over everything: blocks clicks to the window behind; clicking it closes the picker. A sibling of
            // the picker window (not its parent), so clicks inside the window don't bubble up to it.
            var shade = Kit.NewRect(root, "Shade").gameObject.AddComponent<Image>();
            shade.color = UiStyle.ModalShade;
            Kit.Fill(shade.rectTransform, 0f, 0f, 0f, 0f);
            var shadeButton = shade.gameObject.AddComponent<Button>();
            shadeButton.transition = Selectable.Transition.None;
            shadeButton.onClick.AddListener(Close);

            var frame = Kit.Window(root, "", WindowSize);
            _title = frame.GetComponentInChildren<TMP_Text>();
            var closeKey = KeyCap.Create(frame, CloseKeyLabel, CloseKeyHeight, UiStyle.Pink, UiStyle.TextLight);
            closeKey.MakeClickable(Close);
            var keyRect = (RectTransform)closeKey.transform;
            keyRect.anchorMin = keyRect.anchorMax = Vector2.one;
            keyRect.pivot = new Vector2(0.5f, 0.5f);
            keyRect.anchoredPosition = new Vector2(-10f, -10f); // on the corner, like the settings window's

            var body = Kit.Panel(frame);
            Kit.Fill(body.rectTransform, Padding, Padding, Padding, TitleSpace);
            var column = Kit.Column(body, LineGap, new RectOffset(20, 20, 20, 20));
            column.childForceExpandWidth = false;

            BuildTopLine(body.transform);
            BuildPresetButtons(body.transform);
            for (int i = 0; i < 4; i++) BuildChannel(body.transform, i);
        }

        private static Transform Line(Transform parent)
        {
            var line = Kit.NewRect(parent, "Line");
            Kit.Row(line, UiStyle.Spacing);
            Kit.Layout(line, preferredHeight: UiStyle.RowHeight, minHeight: UiStyle.RowHeight);
            return line;
        }

        private void BuildTopLine(Transform parent)
        {
            var line = Line(parent);

            // Split swatch: left half = original (click to revert), right half = current.
            var split = Kit.NewRect(line, "Split Swatch");
            Kit.Layout(split, SplitSwatchWidth, UiStyle.RowHeight);
            _originalSwatch = Kit.Picture(split, "Original", UiSprites.Slot, Color.white, UiStyle.CornersSmall * 2f);
            var or = _originalSwatch.rectTransform;
            or.anchorMin = Vector2.zero;
            or.anchorMax = new Vector2(0.5f, 1f);
            or.offsetMin = or.offsetMax = Vector2.zero;
            var revert = _originalSwatch.gameObject.AddComponent<Button>();
            revert.targetGraphic = _originalSwatch;
            UiStyle.ApplyVanillaTransition(revert);
            revert.onClick.AddListener(() => Set(_original));
            Kit.AddTooltip(_originalSwatch.gameObject, "Original colour: click to revert.", onHover: true, onSelect: true);

            _currentSwatch = Kit.Picture(split, "Current", UiSprites.Slot, Color.white, UiStyle.CornersSmall * 2f);
            var cr = _currentSwatch.rectTransform;
            cr.anchorMin = new Vector2(0.5f, 0f);
            cr.anchorMax = Vector2.one;
            cr.offsetMin = cr.offsetMax = Vector2.zero;

            _presets = KitInputs.Dropdown(line, new List<string> { CustomPresetLabel }, PresetWidth);
            _presets.onValueChanged.AddListener(i =>
            {
                if (_syncing) return;
                var presets = ColorPresets.All;
                if (i >= 0 && i < presets.Count) Set(presets[i].Color);
                else Show(_current); // "Custom" picked by hand: snap back
            });

            _hex = KitInputs.TextField(line, null, HexWidth);
            _hex.characterLimit = 9; // "#RRGGBBAA"
            _hex.onEndEdit.AddListener(text =>
            {
                if (ColorSetting.TryParseHex(text, out var c)) Set(c);
                else Show(_current); // revert an invalid entry
            });
        }

        private static void BuildPresetButtons(Transform parent)
        {
            // Saving / deleting your own presets comes in the next step; shown now so the layout is final.
            var line = Line(parent);
            var save = Kit.CapsuleButton(line, "Save Preset", UiStyle.TabIdle, UiStyle.TextDark, null);
            Kit.Layout(save, 220f, UiStyle.RowHeight);
            save.interactable = false;
            var delete = Kit.CapsuleButton(line, "Delete Preset", UiStyle.Pink, UiStyle.TextLight, null);
            Kit.Layout(delete, 220f, UiStyle.RowHeight);
            delete.interactable = false;
        }

        private void BuildChannel(Transform parent, int channel)
        {
            var line = Line(parent);
            var label = Kit.Label(line, ChannelNames[channel]);
            label.fontStyle = FontStyles.Bold;
            Kit.Layout(label, ChannelLabelWidth, UiStyle.RowHeight);

            var slider = KitInputs.Slider(line);
            slider.minValue = 0f;
            slider.maxValue = 255f;
            slider.wholeNumbers = true;
            var fill = slider.fillRect != null ? slider.fillRect.GetComponent<Image>() : null;
            if (fill != null) fill.color = ChannelColor(channel);
            slider.onValueChanged.AddListener(v => { if (!_syncing) SetChannel(channel, v); });
            _sliders[channel] = slider;

            var value = KitInputs.TextField(line, null, ChannelValueWidth);
            value.contentType = InputField.ContentType.IntegerNumber;
            value.characterLimit = 3;
            value.onEndEdit.AddListener(text =>
            {
                if (int.TryParse(text, out int v)) SetChannel(channel, v);
                else Show(_current);
            });
            _values[channel] = value;
        }

        private static Color ChannelColor(int channel)
        {
            switch (channel)
            {
                case 0: return UiStyle.ChannelRed;
                case 1: return UiStyle.ChannelGreen;
                case 2: return UiStyle.ChannelBlue;
                default: return UiStyle.ChannelAlpha;
            }
        }
    }
}
