using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SlimecowCore
{
    // The colour picker (Mistress's layout, step 2b): a layer window over the menu that opened it.
    //   [Original | Current] [preset dropdown] [hex]      (click Original to revert)
    //   R / G / B / A: [slider + value]                   (each fill in its channel's colour)
    // Every change applies live through the owner's callback. Esc / the Esc keycap closes it (the colour stays).
    // Your own presets (name, Save, hold-to-Delete, the presets file) come in step 2c.
    // [CHANGED] 2026-11-29: new; replaces Legacy KitColorPicker (a hidden overlay inside the Settings window) with a
    // layer of its own: one at a time, opening it for another colour replaces it.
    // [SOURCE] Our old KitColorPicker layout; UIWindow / UISlider / UITextBox / UIDropdown.
    // [PERFORMANCE] Built per open (one window, 4 sliders); nothing per frame. Dragging a slider calls the owner on
    //               each step (as the Settings rows do).

    /// <summary>The colour picker. Open with <see cref="Open"/>.</summary>
    internal sealed class UIColorPicker
    {
        /// <summary>The picker's layer id (one at a time).</summary>
        public const string LayerId = "Color Picker";
        private static readonly Vector2 WindowSize = new Vector2(640f, 540f); // the old size; Mistress tunes it
        private const float Gap = 8f;
        private const float SwatchSize = 52f;
        private const float ChannelLabelWidth = 30f;
        private const int HexMaxLength = 9; // "#RRGGBBAA"
        private const string CustomPresetLabel = "Custom";
        private static readonly string[] ChannelNames = { "R", "G", "B", "A" };
        private static readonly Color[] ChannelFills = { new Color(0.9f, 0.2f, 0.2f), new Color(0.2f, 0.75f, 0.3f),
                                                          new Color(0.25f, 0.45f, 0.95f), Color.white }; // alpha white (Mistress)

        private readonly Color _original;
        private readonly Action<Color> _onChange;
        private Color _current, _windowColor;
        private Image _currentSwatch;
        private TMP_Dropdown _presetBox;
        private InputField _hex;
        private readonly UISlider[] _channels = new UISlider[4];
        private List<ColorPreset> _presets;
        private int _custom;

        private UIColorPicker(Color start, Action<Color> onChange)
        {
            _original = _current = start;
            _onChange = onChange;
        }

        /// <summary>
        /// Opens the picker titled <paramref name="title"/> at <paramref name="start"/>; <paramref name="onChange"/> gets
        /// every change, live. Replaces a picker that's already open. <paramref name="scaleFrom"/>: a canvas to scale like.
        /// </summary>
        public static void Open(string title, Color start, Action<Color> onChange, Canvas scaleFrom)
        {
            Close();
            UILayerStack.OpenLayer(LayerId, layer => new UIColorPicker(start, onChange).Build(layer, title), scaleFrom);
        }

        /// <summary>Closes the picker if it's open (e.g. its owner closed).</summary>
        public static void Close() => UILayerStack.Close(UILayerStack.Find(LayerId));

        private bool Build(UIMenuLayer layer, string title)
        {
            var window = UIWindow.Add(layer.Content, title, WindowSize, layer.Close, footer: false);
            _windowColor = window.Color;
            var panel = UISpriteImage.Add(window.Content, "Panel", UISpriteLibrary.Panel, UIColorShades.Panel(_windowColor));
            UIStretch.Fill(panel.rectTransform);
            var column = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            column.padding = new RectOffset((int)Gap, (int)Gap, (int)Gap, (int)Gap);
            column.spacing = UIScrollList.RowSpacing;
            column.childControlWidth = column.childControlHeight = true;
            column.childForceExpandWidth = true;
            column.childForceExpandHeight = false;

            BuildTopLine(panel.transform);
            for (int i = 0; i < _channels.Length; i++) BuildChannel(panel.transform, i);
            Show();
            UIBounce.AddIntroOnly(window.Root.gameObject);
            UIStagger.AddTo(window.Root.gameObject).Play();
            return true;
        }

        // [Original | Current] [preset dropdown] [hex], on one card.
        private void BuildTopLine(Transform parent)
        {
            var card = UISlotCard.Add(parent, _windowColor);
            var line = NewRow(card.transform, "Top Line");

            var original = Swatch(line, "Original", _original);
            var revert = original.gameObject.AddComponent<Button>();
            revert.targetGraphic = original;
            revert.transition = Selectable.Transition.None; // a state tint would whiten it: it keeps the original colour
            revert.onClick.AddListener(() => Set(_original));
            UIBounce.AddTo(original.gameObject).Lift = true;
            _currentSwatch = Swatch(line, "Current", _current);

            _presets = ColorPresetLibrary.Visible();
            var names = new List<string>(_presets.Count + 1);
            foreach (var p in _presets) names.Add(p.Name);
            names.Add(CustomPresetLabel);
            _custom = names.Count - 1;
            _presetBox = UIDropdown.Add(line, names, _windowColor, new Vector2(UIStyle.ControlWidth - SwatchSize, UICapsuleButton.Height));
            _presetBox.onValueChanged.AddListener(i =>
            {
                if (i < _presets.Count) Set(_presets[i].Color);
                else Show(); // "Custom" picked by hand: snap back to what the colour really is
            });

            _hex = UITextBox.Add(line, 0f, InputField.ContentType.Standard, centred: true);
            _hex.characterLimit = HexMaxLength;
            _hex.GetComponent<LayoutElement>().flexibleWidth = 1f; // the rest of the line
            _hex.onEndEdit.AddListener(text =>
            {
                if (ColorSetting.TryParseHex(text, out var c)) Set(c);
                _hex.text = ColorSetting.ToHex(_current); // normalises, or reverts invalid input
            });
        }

        // "R" [slider 0–255 + value], on its own card; the fill in the channel's colour.
        private void BuildChannel(Transform parent, int channel)
        {
            var card = UISlotCard.Add(parent, _windowColor);
            var line = NewRow(card.transform, "Channel " + ChannelNames[channel]);
            var label = UILabel.Add(line, ChannelNames[channel], UIStyle.BodySize, UILabel.TextOnLight, TextAlignmentOptions.Center);
            label.fontStyle = FontStyles.Bold;
            var labelSize = label.gameObject.AddComponent<LayoutElement>();
            labelSize.minWidth = labelSize.preferredWidth = ChannelLabelWidth;

            _channels[channel] = UISlider.Add(line, 0f, 255f, 1f, true, UIColorShades.Panel(_windowColor),
                                              ChannelFills[channel], v => SetChannel(channel, v / 255f));
        }

        private void SetChannel(int channel, float value)
        {
            var c = _current;
            c[channel] = value;
            Set(c);
        }

        // A new colour: shown, then passed to the owner.
        private void Set(Color color)
        {
            _current = color;
            Show();
            try { _onChange?.Invoke(color); }
            catch (Exception e) { Main.Log.Error("UIColorPicker: change handler failed: " + e); }
        }

        // Every part shows the current colour (no events back).
        private void Show()
        {
            _currentSwatch.color = _current;
            if (!_hex.isFocused) _hex.text = ColorSetting.ToHex(_current);
            int index = ColorPresetLibrary.IndexFor(_presets, _current, _presetBox.value);
            _presetBox.SetValueWithoutNotify(index >= 0 ? index : _custom);
            Color32 c = _current;
            _channels[0].SetValueWithoutNotify(c.r);
            _channels[1].SetValueWithoutNotify(c.g);
            _channels[2].SetValueWithoutNotify(c.b);
            _channels[3].SetValueWithoutNotify(c.a);
        }

        private static Image Swatch(Transform line, string name, Color color)
        {
            var swatch = UISpriteImage.Add(line, name, UISpriteLibrary.Slot, color, UIStyle.CornersSmall);
            var size = swatch.gameObject.AddComponent<LayoutElement>();
            size.minWidth = size.preferredWidth = size.minHeight = size.preferredHeight = SwatchSize;
            return swatch;
        }

        private static RectTransform NewRow(Transform parent, string name)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            var row = rect.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.spacing = Gap;
            row.childAlignment = TextAnchor.MiddleLeft;
            row.childControlWidth = row.childControlHeight = true;
            row.childForceExpandWidth = row.childForceExpandHeight = false;
            return rect;
        }
    }
}
