using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SlimecowCore
{
    // Builds the Settings window's rows (Mistress, 2026-11-27): a section header, and one slot card per setting with
    // its label on the left and its control in a fixed column on the right (every control lines up). Each control and
    // its setting stay in sync both ways (live apply); every subscription is undone in Teardown when the window closes.
    // Controls come back one type at a time (slice 2): Bool, Int / Float, choices, text and colour (no picker yet) done; other types show their label only for now. A stored
    // setting's row ends with its reset (shown while changed).
    // [CHANGED] 2026-11-27: new; replaces Legacy/UI/SettingRows.cs (old Kit), rebuilt piece by piece.
    // [SOURCE] Our old SettingRows (label | control column | reset layout, the checkbox and its sync); the new kit's
    //          slot cards (Mistress's roles: a row is a slot inside the panel).
    // [PERFORMANCE] Built once per page, on its first visit in an open window (a few closures per row then). Nothing
    //               per frame: controls fire their own events, settings update controls through Changed.

    /// <summary>Creates headers and setting rows for one Settings window. Call <see cref="Teardown"/> on close.</summary>
    internal sealed class UISettingRows
    {
        private const float LineSpacing = 8f;     // label ↔ control column
        private const float CheckboxSize = 40f;   // the old size; Mistress decides after seeing it
        private const float ControlHeight = 40f;  // slider / value box height, like the checkbox
        private const float DropdownHeight = UICapsuleButton.Height; // [CHANGED] Mistress: button-sized (was 40)
        private const float SwatchSize = 40f;     // the colour row's swatch, square like the checkbox
        private const string CustomPresetLabel = "Custom"; // the colour dropdown's last option (matches no preset)
        private const int HexMaxLength = 9;       // "#RRGGBBAA"
        private const float ValueWidth = 90f;     // the slider's value box
        private const float ValueTextInset = 8f;  // text inside the value box (sides)
        private const float TrackHeight = 20f;    // the slider's track and fill (old)
        private const float KnobWidth = 22f;      // the slider's knob (old)
        private const float SlotArtCorner = 28f;  // the slot sprite's corner border, in art pixels
        private const float KnobArtCorner = 39f;  // the scroll handle sprite's corner border
        private const float DefaultWheelSteps = 100f; // wheel step = range / this, for floats without a step
        private const string BuiltinFontName = "Arial.ttf"; // Unity's built-in legacy font
        private const float CheckmarkInset = 4f;  // the tick's gap inside the box
        private const float RevertSize = CheckboxSize; // the reset icon, square

        private readonly Color _windowColor;
        private readonly List<Action> _teardown = new List<Action>();

        /// <param name="windowColor">The window's colour (rows use its row shade).</param>
        internal UISettingRows(Color windowColor) { _windowColor = windowColor; }

        /// <summary>A section header (bold, on the panel). Returns its object.</summary>
        internal GameObject Header(Transform page, string title)
        {
            var label = UILabel.Add(page, title, UIStyle.HeaderSize, UILabel.TextOnLight, TextAlignmentOptions.MidlineLeft);
            label.fontStyle = FontStyles.Bold;
            return label.gameObject;
        }

        /// <summary>
        /// A row for <paramref name="setting"/>: a slot card with its label and (for the types done so far) its control.
        /// Returns the card's object.
        /// </summary>
        internal GameObject Row(Transform page, Setting setting)
        {
            var card = UISlotCard.Add(page, _windowColor);
            var line = NewLine(card.transform);
            var label = UILabel.Add(line, setting.Label, UIStyle.BodySize, UILabel.TextOnLight, TextAlignmentOptions.MidlineLeft);
            label.enableWordWrapping = true; // long labels wrap instead of pushing the control out
            label.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            var column = NewRect(line, "Control");
            var size = column.gameObject.AddComponent<LayoutElement>();
            size.minWidth = size.preferredWidth = UIStyle.ControlWidth;
            size.flexibleWidth = 0f; // [CHANGED] fixed: a slider inside made it stretch with the label (columns didn't line up)

            switch (setting)
            {
                case BoolSetting b: size.minHeight = CheckboxSize; Checkbox(column, b); break;
                case IntSetting i:
                    size.minHeight = ControlHeight;
                    Slider(column, i, i.Min, i.Max, 1f, true, () => i.Value, v => i.Value = Mathf.RoundToInt(v));
                    break;
                case FloatSetting f:
                    size.minHeight = ControlHeight;
                    Slider(column, f, f.Min, f.Max, f.Step, false, () => f.Value, v => f.Value = v);
                    break;
                case StringSetting s when s.HasChoices: size.minHeight = DropdownHeight; Dropdown(column, s, s); break;
                case StringSetting t: size.minHeight = ControlHeight; TextBox(column, t); break;
                case ColorSetting c: size.minHeight = DropdownHeight + LineSpacing + ControlHeight; ColorControl(column, c); break;
                case IChoiceSetting c: size.minHeight = DropdownHeight; Dropdown(column, setting, c); break;
            }
            if (setting.Stored) RevertButton(line, setting);
            return card.gameObject;
        }

        /// <summary>Undoes every subscription the rows made. Call once, when the window closes.</summary>
        internal void Teardown()
        {
            foreach (var undo in _teardown)
            {
                try { undo(); }
                catch (Exception e) { Main.Log.Error("UISettingRows: an unsubscribe failed: " + e); }
            }
            _teardown.Clear();
        }

        // ---- Controls -----------------------------------------------------------------------------------------------

        // [CHANGED] 2026-11-27: a Pink Slime box (its hover / pressed shades, a lift bounce) with the green tick
        // (Mistress's copy of the game's) that pops in when ticked. Private here until a second piece needs a checkbox (then UIElements).
        private void Checkbox(RectTransform column, BoolSetting setting)
        {
            var box = UISpriteImage.Add(column, "Checkbox", UISpriteLibrary.Slot, Color.white, UIStyle.CornersSmall);
            var rect = box.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 0.5f);
            rect.sizeDelta = new Vector2(CheckboxSize, CheckboxSize);
            var toggle = box.gameObject.AddComponent<Toggle>();
            toggle.targetGraphic = box;
            UIColorShades.ApplyStates(toggle, ColorPresetLibrary.Get(ColorPresetLibrary.PinkSlime));
            UIBounce.AddTo(box.gameObject).Lift = true;

            var tick = UISpriteImage.Add(box.transform, "Tick", UISpriteLibrary.IconCheckmark, Color.white);
            tick.preserveAspect = true;
            tick.raycastTarget = false;
            UIStretch.Fill(tick.rectTransform, CheckmarkInset, CheckmarkInset, CheckmarkInset, CheckmarkInset);
            toggle.graphic = tick;
            var pop = UIBounce.AddIntroOnly(tick.gameObject);

            bool syncing = false;
            toggle.isOn = setting.Value;
            toggle.onValueChanged.AddListener(on =>
            {
                if (on) pop.PlayIntro(0f);
                if (!syncing) setting.Value = on;
            });
            Action<bool> changed = value => { syncing = true; toggle.isOn = value; syncing = false; };
            setting.Changed += changed;
            _teardown.Add(() => setting.Changed -= changed);
        }

        // [CHANGED] 2026-11-27 (Mistress's old design): a slider (track in the window's panel shade, Pink Slime fill,
        // Phosphor knob with a lift bounce) and the value in a box you can type in (Enter / click away applies; invalid
        // input reverts) or step with the mouse wheel while editing. Numbers use a "." decimal point; "," is accepted.
        // [SOURCE] Our old KitInputs.Slider / SettingRows.SliderControl; Unity Slider; the value box below.
        private void Slider(RectTransform column, Setting setting, float min, float max, float step, bool whole,
                            Func<float> get, Action<float> set)
        {
            if (!(max > min) || float.IsInfinity(max - min))
            {
                Main.Log.Warn($"UISettingRows: '{setting.Key}' has no usable range for a slider.");
                return;
            }
            var row = column.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.spacing = LineSpacing;
            row.childAlignment = TextAnchor.MiddleLeft;
            row.childControlWidth = row.childControlHeight = true;
            row.childForceExpandWidth = row.childForceExpandHeight = false;

            var slider = NewSlider(column);
            var field = NewTextBox(column, ValueWidth,
                                   whole ? InputField.ContentType.IntegerNumber : InputField.ContentType.DecimalNumber,
                                   centred: true);
            string format = whole || step >= 1f ? "0" : step >= 0.1f ? "0.0" : "0.00";
            float wheelStep = whole ? 1f : step > 0f ? step : (max - min) / DefaultWheelSteps;
            slider.minValue = min;
            slider.maxValue = max;
            slider.wholeNumbers = whole;
            slider.value = get();
            field.text = Format(get(), format);

            void Apply(float v)
            {
                v = Mathf.Clamp(v, min, max);
                if (!whole && step > 0f) v = Mathf.Round(v / step) * step;
                set(v);
            }

            bool syncing = false;
            slider.onValueChanged.AddListener(v => { if (!syncing) Apply(v); });
            field.onEndEdit.AddListener(text =>
            {
                if (TryParse(text, out float typed)) Apply(typed);
                field.text = Format(get(), format); // also reverts invalid input
            });
            WheelStep.Add(field, steps => Apply(get() + steps * wheelStep));

            Action changed = () =>
            {
                syncing = true;
                slider.value = get();
                syncing = false;
                if (!field.isFocused) field.text = Format(get(), format);
            };
            setting.AnyChanged += changed;
            _teardown.Add(() => setting.AnyChanged -= changed);
        }

        private Slider NewSlider(RectTransform column)
        {
            var root = NewRect(column, "Slider");
            var size = root.gameObject.AddComponent<LayoutElement>();
            size.flexibleWidth = 1f;
            size.minHeight = size.preferredHeight = ControlHeight;
            var slider = root.gameObject.AddComponent<Slider>();

            var track = UISpriteImage.Add(root, "Track", UISpriteLibrary.Slot, UIColorShades.Panel(_windowColor),
                                          SlotArtCorner / (TrackHeight / 2f));
            CentreBand(track.rectTransform, TrackHeight, 0f);

            // The fill area is inset like the knob's, so the fill ends under the knob's centre; the fill reaches back to
            // the track's start, so it always runs from there to the knob.
            float halfKnob = KnobWidth / 2f;
            var fillArea = NewRect(root, "Fill Area");
            CentreBand(fillArea, TrackHeight, halfKnob);
            var fill = UISpriteImage.Add(fillArea, "Fill", UISpriteLibrary.Slot,
                                         ColorPresetLibrary.Get(ColorPresetLibrary.PinkSlime), SlotArtCorner / (TrackHeight / 2f));
            fill.rectTransform.offsetMin = new Vector2(-halfKnob, 0f);
            fill.rectTransform.offsetMax = Vector2.zero;

            var knobArea = NewRect(root, "Knob Area");
            UIStretch.Fill(knobArea, halfKnob, 0f, halfKnob, 0f);
            var knob = UISpriteImage.Add(knobArea, "Knob", UISpriteLibrary.ScrollHandle, Color.white, KnobArtCorner / halfKnob);
            knob.rectTransform.sizeDelta = new Vector2(KnobWidth, 0f);

            slider.fillRect = fill.rectTransform;
            slider.handleRect = knob.rectTransform;
            slider.targetGraphic = knob;
            slider.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
            UIColorShades.ApplyStates(slider, ColorPresetLibrary.Get(ColorPresetLibrary.PhosphorSlime));
            UIBounce.AddTo(knob.gameObject).Lift = true;
            return slider;
        }

        // [CHANGED] 2026-11-29 (Mistress): free text as a text box filling the control column, 40 tall like the value
        // boxes. Applies on Enter / click away; any text is kept (no choices to check).
        private void TextBox(RectTransform column, StringSetting setting)
        {
            var field = NewTextBox(column, UIStyle.ControlWidth, InputField.ContentType.Standard, centred: false);
            var rect = (RectTransform)field.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 0.5f);
            rect.sizeDelta = new Vector2(UIStyle.ControlWidth, ControlHeight);
            field.text = setting.Value;
            field.onEndEdit.AddListener(text => setting.Value = text);
            Action changed = () => { if (!field.isFocused) field.text = setting.Value; };
            setting.AnyChanged += changed;
            _teardown.Add(() => setting.AnyChanged -= changed);
        }

        // [CHANGED] 2026-11-29 (Mistress's old design): two lines, [preset dropdown] / [swatch] [hex box]. The dropdown
        // lists the visible presets plus "Custom" (shown when the colour matches none); the hex shows alpha only when
        // it isn't opaque; invalid hex reverts. The swatch opens the colour picker in step 2b.
        // [SOURCE] Our old SettingRows.ColorControl.
        private void ColorControl(RectTransform column, ColorSetting setting)
        {
            var stack = column.gameObject.AddComponent<VerticalLayoutGroup>();
            stack.spacing = LineSpacing;
            stack.childControlWidth = stack.childControlHeight = true;
            stack.childForceExpandWidth = stack.childForceExpandHeight = false;

            var presets = new List<ColorPreset>();
            var names = new List<string>();
            foreach (var p in ColorPresetLibrary.All)
                if (!p.Hidden) { presets.Add(p); names.Add(p.Name); }
            names.Add(CustomPresetLabel); // last option
            int custom = names.Count - 1;

            var dropdown = UIDropdown.Add(column, names, _windowColor, new Vector2(UIStyle.ControlWidth, DropdownHeight));
            var line = NewRect(column, "Swatch Line");
            var row = line.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.spacing = LineSpacing;
            row.childAlignment = TextAnchor.MiddleLeft;
            row.childControlWidth = row.childControlHeight = true;
            row.childForceExpandWidth = row.childForceExpandHeight = false;
            var swatch = UISpriteImage.Add(line, "Swatch", UISpriteLibrary.Slot, setting.Value, UIStyle.CornersSmall);
            var swatchSize = swatch.gameObject.AddComponent<LayoutElement>();
            swatchSize.minWidth = swatchSize.preferredWidth = swatchSize.minHeight = swatchSize.preferredHeight = SwatchSize;
            var hex = NewTextBox(line, UIStyle.ControlWidth - SwatchSize - LineSpacing, InputField.ContentType.Standard, centred: false);
            hex.characterLimit = HexMaxLength;

            bool syncing = false;
            Action show = () =>
            {
                syncing = true;
                var color = setting.Value;
                swatch.color = color;
                if (!hex.isFocused) hex.text = ColorSetting.ToHex(color);
                int current = dropdown.value;
                int index = current < presets.Count && ColorPresetLibrary.SameColor(presets[current].Color, color)
                    ? current : FindPreset(presets, color); // keeps a chosen preset when two share a colour
                dropdown.SetValueWithoutNotify(index >= 0 ? index : custom);
                syncing = false;
            };
            show();
            dropdown.onValueChanged.AddListener(i =>
            {
                if (syncing) return;
                if (i < presets.Count) setting.Value = presets[i].Color;
                show(); // "Custom" picked by hand: snap back to what the colour really is
            });
            hex.onEndEdit.AddListener(text =>
            {
                if (ColorSetting.TryParseHex(text, out var c)) setting.Value = c;
                hex.text = ColorSetting.ToHex(setting.Value); // normalises, or reverts invalid input
            });
            setting.AnyChanged += show;
            _teardown.Add(() => setting.AnyChanged -= show);
        }

        private static int FindPreset(List<ColorPreset> presets, Color color)
        {
            for (int i = 0; i < presets.Count; i++)
                if (ColorPresetLibrary.SameColor(presets[i].Color, color)) return i;
            return -1;
        }

        // A white rounded text box, black text, lifting on hover; <paramref name="width"/> wide, ControlHeight tall.
        // [CHANGED] 2026-11-29: shared by the slider's value box (centred numbers) and the String row (left text).
        // The box is the game's SRInputField (legacy
        // Text) because the game's input module deselects any mouse-selected object without a legacy InputField, so a
        // TMP_InputField never gets focus (status/Core.md, 2026-11-22). Mistress's idea (2026-11-27): a TMP label in our
        // font shows the value on top while not editing; while selected it hides and the legacy text (caret, selection)
        // shows. Bonus: the Steam on-screen keyboard on gamepad.
        // [SOURCE] Our old KitInputs.TextField (SRInputField + legacy Text); InputField / ISelectHandler (Unity UI).
        // [PERFORMANCE] Switches on select / deselect events only; the label follows the box's onValueChanged.
        private static InputField NewTextBox(RectTransform column, float width, InputField.ContentType content, bool centred)
        {
            var box = UISpriteImage.Add(column, "Text Box", UISpriteLibrary.Slot, Color.white, UIStyle.CornersSmall);
            var size = box.gameObject.AddComponent<LayoutElement>();
            size.minWidth = size.preferredWidth = width;
            size.minHeight = size.preferredHeight = ControlHeight;

            var area = NewRect(box.transform, "Text Area");
            UIStretch.Fill(area, ValueTextInset, 0f, ValueTextInset, 0f);
            area.gameObject.AddComponent<RectMask2D>();
            var text = NewRect(area, "Text").gameObject.AddComponent<Text>();
            UIStretch.Fill(text.rectTransform);
            text.font = LegacyFont();
            text.fontSize = Mathf.RoundToInt(UIStyle.BodySize);
            text.alignment = centred ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
            text.supportRichText = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            var label = UILabel.Add(area, "", UIStyle.BodySize, UILabel.TextOnLight,
                                    centred ? TextAlignmentOptions.Center : TextAlignmentOptions.MidlineLeft);
            UIStretch.Fill(label.rectTransform);

            box.gameObject.SetActive(false); // wired while inactive, so the field starts with its parts in place
            var field = box.gameObject.AddComponent<SRInputField>();
            field.textComponent = text;
            field.lineType = InputField.LineType.SingleLine;
            field.contentType = content;
            field.caretColor = UILabel.TextOnLight;
            field.customCaretColor = true;
            field.descKey = "";
            field.targetGraphic = box;
            UIColorShades.ApplyStates(field, Color.white);
            EditView.Add(field, text, label);
            box.gameObject.SetActive(true);
            UIBounce.AddTo(box.gameObject).Lift = true;
            return field;
        }

        private static Font _legacyFont;

        // The legacy font for text boxes: our UI font's source font when the game ships it, else Unity's built-in Arial.
        // Found once.
        private static Font LegacyFont()
        {
            if (_legacyFont != null) return _legacyFont;
            var tmp = VanillaFonts.Ui;
            _legacyFont = tmp != null ? tmp.sourceFontFile : null;
            if (_legacyFont == null)
            {
                _legacyFont = Resources.GetBuiltinResource<Font>(BuiltinFontName);
                Main.Log.Debug("UISettingRows: text boxes use the built-in font (no source font in the UI font).");
            }
            return _legacyFont;
        }

        // Shows the TMP label while the box isn't being edited and the legacy text while it is. The label always holds
        // the box's text.
        private sealed class EditView : MonoBehaviour, ISelectHandler, IDeselectHandler
        {
            private Text _text;
            private TMP_Text _label;

            internal static void Add(InputField field, Text text, TMP_Text label)
            {
                var view = field.gameObject.AddComponent<EditView>();
                view._text = text;
                view._label = label;
                field.onValueChanged.AddListener(value => label.text = value);
                view.Show(editing: false);
            }

            public void OnSelect(BaseEventData e) => Show(editing: true);
            public void OnDeselect(BaseEventData e) => Show(editing: false);

            private void Show(bool editing)
            {
                _text.color = editing ? UILabel.TextOnLight : Color.clear; // keeps its layout for the caret
                _label.enabled = !editing;
            }
        }

        private static string Format(float v, string format) => v.ToString(format, CultureInfo.InvariantCulture);

        private static bool TryParse(string text, out float value) =>
            float.TryParse((text ?? "").Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out value);

        // [CHANGED] 2026-11-27: back from KitInputs.WheelStep. While the value box is being edited, the mouse wheel steps
        // the value; otherwise the wheel goes on to the scroll list behind.
        // [SOURCE] Unity IScrollHandler; forwarding like a ScrollRect inside a ScrollRect (general practice).
        // [PERFORMANCE] Only on wheel events over the box.
        private sealed class WheelStep : MonoBehaviour, IScrollHandler
        {
            private InputField _field;
            private Action<int> _onStep;

            internal static void Add(InputField field, Action<int> onStep)
            {
                var wheel = field.gameObject.AddComponent<WheelStep>();
                wheel._field = field;
                wheel._onStep = onStep;
            }

            public void OnScroll(PointerEventData data)
            {
                if (_field != null && _field.isFocused && data.scrollDelta.y != 0f)
                {
                    try { _onStep?.Invoke(data.scrollDelta.y > 0f ? 1 : -1); }
                    catch (Exception e) { Main.Log.Error("UISettingRows: wheel step failed: " + e); }
                    return;
                }
                if (transform.parent != null)
                    ExecuteEvents.ExecuteHierarchy(transform.parent.gameObject, data, ExecuteEvents.scrollHandler);
            }
        }

        // [CHANGED] 2026-11-27: choices (enums, strings with choices) as a UIDropdown filling the control column, synced
        // both ways.
        private void Dropdown(RectTransform column, Setting setting, IChoiceSetting choice)
        {
            var dropdown = UIDropdown.Add(column, choice.OptionNames, _windowColor, new Vector2(UIStyle.ControlWidth, DropdownHeight));
            var rect = (RectTransform)dropdown.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 0.5f);

            bool syncing = false;
            dropdown.SetValueWithoutNotify(Mathf.Max(0, choice.SelectedIndex));
            dropdown.onValueChanged.AddListener(i => { if (!syncing) choice.SelectedIndex = i; });
            Action changed = () =>
            {
                syncing = true;
                dropdown.SetValueWithoutNotify(Mathf.Max(0, choice.SelectedIndex));
                syncing = false;
            };
            setting.AnyChanged += changed;
            _teardown.Add(() => setting.AnyChanged -= changed);
        }

        // [CHANGED] 2026-11-27: the row's reset (Mistress's arrow-into-box icon, own colours, lift bounce). Only shown
        // while the value differs from its default; hidden with a CanvasGroup on a wrapper, so its space stays (nothing
        // shifts) and the bounce's own intro fade can't make a hidden icon visible (old lesson).
        private void RevertButton(RectTransform line, Setting setting)
        {
            var slot = NewRect(line, "Revert");
            var size = slot.gameObject.AddComponent<LayoutElement>();
            size.minWidth = size.preferredWidth = size.minHeight = size.preferredHeight = RevertSize;

            var icon = UISpriteImage.Add(slot, "Icon", UISpriteLibrary.IconRevert, Color.white);
            UIStretch.Fill(icon.rectTransform);
            icon.preserveAspect = true;
            var button = icon.gameObject.AddComponent<Button>();
            button.targetGraphic = icon;
            UIColorShades.ApplyStates(button, Color.white); // keeps the art's colours; darker while pressed
            button.onClick.AddListener(setting.Reset);
            UIBounce.AddTo(icon.gameObject).Lift = true;

            var group = slot.gameObject.AddComponent<CanvasGroup>();
            Action update = () =>
            {
                bool changed = !setting.IsDefault;
                group.alpha = changed ? 1f : 0f;
                group.interactable = group.blocksRaycasts = changed;
            };
            update();
            setting.AnyChanged += update;
            _teardown.Add(() => setting.AnyChanged -= update);
        }

        // ---- Helpers ------------------------------------------------------------------------------------------------

        // The row's line: label (fills) | control column (fixed), centred vertically.
        private static RectTransform NewLine(Transform card)
        {
            var line = NewRect(card, "Line");
            var row = line.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.spacing = LineSpacing;
            row.childAlignment = TextAnchor.MiddleLeft;
            row.childControlWidth = true;
            row.childControlHeight = true;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = false;
            return line;
        }

        // A horizontal band of fixed height, centred vertically, full width minus inset at each side.
        private static void CentreBand(RectTransform rect, float height, float inset)
        {
            rect.anchorMin = new Vector2(0f, 0.5f);
            rect.anchorMax = new Vector2(1f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = new Vector2(inset, -height / 2f);
            rect.offsetMax = new Vector2(-inset, height / 2f);
        }

        private static RectTransform NewRect(Transform parent, string name)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            return rect;
        }
    }
}
