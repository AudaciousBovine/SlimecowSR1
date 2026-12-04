using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Slimecow.Core.Audio;
using Slimecow.Core.Lang;
using Slimecow.Core.Foundation;
using Slimecow.Core.SettingsData;

namespace Slimecow.Core.UI
{
    // The colour picker (Mistress's layout, step 2b): a layer window over the menu that opened it.
    //   [Original | Current] [preset dropdown] [hex]      (click Original to revert)
    //   R / G / B / A: [slider + value]                   (each fill in its channel's colour)
    // Every change applies live through the owner's callback. Esc / the Esc keycap closes it (the colour stays).
    //   [name] [Save] [hold to Delete]                    (the player's own presets; [CHANGED] 2026-11-29, step 2c)
    // Built-in presets can't be deleted (Mistress): Delete is dimmed while one (or Custom) is shown.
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
        // The old size; Mistress tunes it. [CHANGED] 2026-12-02: +80 for the footer (Back), the content keeps its size.
        private static readonly Vector2 WindowSize = new Vector2(640f, 540f + UIWindow.FooterHeight + UIWindow.Padding);
        private const float Gap = 8f;
        private const float SwatchSize = 52f;
        private const float ChannelLabelWidth = 30f;
        private const int HexMaxLength = 9; // "#RRGGBBAA"
        private const float SaveWidth = 130f;   // old sizes
        private const float DeleteWidth = 160f;
        private const int NameMaxLength = 24;
        // [CHANGED] 2026-12-01: texts in CoreUITexts (core.ui.colorpicker.…).
        private static readonly LanguageEntry[] ChannelNames =
            { CoreUITexts.ColorPickerRed, CoreUITexts.ColorPickerGreen, CoreUITexts.ColorPickerBlue, CoreUITexts.ColorPickerAlpha };
        private static readonly string[] ChannelIds = { "R", "G", "B", "A" }; // object names only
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
        private readonly List<string> _names = new List<string>();
        private int _custom;
        private InputField _name;
        private Image _nameBox;
        private UIHoldButton _delete;

        private UIColorPicker(Color start, Action<Color> onChange)
        {
            _original = _current = start;
            _onChange = onChange;
        }

        /// <summary>
        /// Opens the picker titled <paramref name="title"/> (asked again on a language change) at <paramref name="start"/>; <paramref name="onChange"/> gets
        /// every change, live. Replaces a picker that's already open. <paramref name="scaleFrom"/>: a canvas to scale like.
        /// </summary>
        // [CHANGED] 2026-12-01: the title is a provider (re-read when a language change rebuilds the picker); the same
        // picker object is rebuilt, so the colours being edited stay.
        public static void Open(Func<string> title, Color start, Action<Color> onChange, Canvas scaleFrom)
        {
            if (UILayerStack.CloseIfSameOpener(LayerId)) return; // [CHANGED] 2026-12-04: its swatch closes it again
            Close();
            var picker = new UIColorPicker(start, onChange);
            UILayerStack.OpenLayer(LayerId, layer => picker.Build(layer, title != null ? title() : ""), scaleFrom);
        }

        /// <summary>Closes the picker if it's open (e.g. its owner closed).</summary>
        public static void Close() => UILayerStack.Close(UILayerStack.Find(LayerId));

        private bool Build(UIMenuLayer layer, string title)
        {
            var window = UIWindow.Add(layer.Content, title, WindowSize, layer.Close, footer: true); // [CHANGED] 2026-12-02: for Back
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
            BuildPresetLine(panel.transform);
            for (int i = 0; i < _channels.Length; i++) BuildChannel(panel.transform, i);
            Show();
            ColorPresetLibrary.Changed += RefreshPresets;
            layer.Closed += OnClosed;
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
            SoundEffectTrigger.ClickSound(revert); // [CHANGED] 2026-12-03: click sound (mouse or key)
            UIBounce.AddTo(original.gameObject).Lift = true;
            _currentSwatch = Swatch(line, "Current", _current);

            FillNames();
            _presetBox = UIDropdown.Add(line, _names, _windowColor, new Vector2(UIStyle.ControlWidth - SwatchSize, UICapsuleButton.Height));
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

        // [name] [Save] [hold to Delete], on one card.
        private void BuildPresetLine(Transform parent)
        {
            var card = UISlotCard.Add(parent, _windowColor);
            var line = NewRow(card.transform, "Preset Line");
            _name = UITextBox.Add(line, 0f, InputField.ContentType.Standard, centred: false);
            _name.characterLimit = NameMaxLength;
            _name.GetComponent<LayoutElement>().flexibleWidth = 1f;
            _nameBox = _name.GetComponent<Image>();
            _name.onValueChanged.AddListener(_ => _nameBox.color = Color.white); // clears the "refused" flash

            var save = UICapsuleButton.Add(line, CoreUITexts.ColorPickerSave.Value, UIColorRoles.Action, // [CHANGED] 2026-12-04: role
                                           new Vector2(SaveWidth, 0f), SavePreset);
            save.GetComponent<LayoutElement>().minWidth = SaveWidth;
            _delete = UIHoldButton.Add(line, CoreUITexts.ColorPickerDelete.Value, DeleteWidth, DeleteSelected, MenuKeyLibrary.Delete);
        }

        // Saves the current colour under the typed name (empty = "Custom N") and selects it. A built-in's name is
        // refused: the name box flashes pink until it's edited.
        private void SavePreset()
        {
            if (!ColorPresetLibrary.Save(_name.text, _current, out string saved))
            {
                _nameBox.color = ColorPresetLibrary.Get(ColorPresetLibrary.PinkSlime);
                return;
            }
            Main.Log.Debug($"UIColorPicker: saved colour preset '{saved}'.");
            _name.text = "";
            for (int i = 0; i < _presets.Count; i++) // select it, even if a built-in has the same colour
                if (_presets[i].Name == saved) { _presetBox.SetValueWithoutNotify(i); break; }
            Show();
        }

        // Deletes the shown preset if it's the player's own (built-ins never: the button is dimmed for them).
        private void DeleteSelected()
        {
            int i = _presetBox.value;
            if (i < 0 || i >= _presets.Count || _presets[i].BuiltIn) return;
            string name = _presets[i].Name;
            if (ColorPresetLibrary.Delete(name)) Main.Log.Debug($"UIColorPicker: deleted colour preset '{name}'.");
        }

        // The library changed (here or elsewhere): new list, same colour.
        private void RefreshPresets()
        {
            string shown = _presetBox.value < _presets.Count ? _presets[_presetBox.value].Name : null;
            FillNames();
            _presetBox.ClearOptions();
            _presetBox.AddOptions(_names);
            int keep = shown != null ? _presets.FindIndex(p => p.Name == shown) : -1;
            _presetBox.SetValueWithoutNotify(keep >= 0 ? keep : _custom);
            Show();
        }

        private void FillNames()
        {
            _presets = ColorPresetLibrary.Visible();
            _names.Clear();
            foreach (var p in _presets) _names.Add(p.DisplayName); // [CHANGED] 2026-12-01: translated built-in names
            _names.Add(CoreUITexts.CommonCustom.Value); // last option
            _custom = _names.Count - 1;
        }

        // The one teardown.
        private void OnClosed(UIMenuLayer layer)
        {
            layer.Closed -= OnClosed;
            ColorPresetLibrary.Changed -= RefreshPresets;
        }

        // "R" [slider 0–255 + value], on its own card; the fill in the channel's colour.
        private void BuildChannel(Transform parent, int channel)
        {
            var card = UISlotCard.Add(parent, _windowColor);
            var line = NewRow(card.transform, "Channel " + ChannelIds[channel]);
            var label = UILabel.Add(line, ChannelNames[channel].Value, UIStyle.BodySize, UILabel.TextOnLight, TextAlignmentOptions.Center);
            label.fontStyle = FontStyles.Bold;
            var labelSize = label.gameObject.AddComponent<LayoutElement>();
            labelSize.minWidth = labelSize.preferredWidth = ChannelLabelWidth;

            _channels[channel] = UISlider.Add(line, 0f, 255f, 1f, true, UIColorShades.Panel(_windowColor),
                                              ChannelFills[channel], v => SetChannel(channel, v / 255f));
            _channels[channel].WheelOver(card.gameObject); // [CHANGED] 2026-12-03 (Mistress): the wheel over the row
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
            _delete.Interactable = index >= 0 && !_presets[index].BuiltIn; // built-ins can't be deleted (Mistress)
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
