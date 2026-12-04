using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Slimecow.Core.Audio;
using Slimecow.Core.Lang;
using Slimecow.Core.SettingsData;

namespace Slimecow.Core.UI
{
    // Builds the Settings window's rows (Mistress, 2026-11-27): a section header, and one slot card per setting with
    // its label on the left and its control in a fixed column on the right (every control lines up). Each control and
    // its setting stay in sync both ways (live apply); every subscription is undone in Teardown when the window closes.
    // Controls come back one type at a time (slice 2): Bool, Int / Float, choices, text, colour, actions
    // and key bindings done. A stored setting's row ends with its reset (shown while changed).
    // [CHANGED] 2026-11-27: new; replaces Legacy/UI/SettingRows.cs (old Kit), rebuilt piece by piece.
    // [CHANGED] 2026-11-29: the slider and text box moved to UIElements (UISlider, UITextBox; the colour picker uses
    // them too); the colour row's swatch opens UIColorPicker.
    // [SOURCE] Our old SettingRows (label | control column | reset layout, the controls and their sync); the new kit's
    //          slot cards (Mistress's roles: a row is a slot inside the panel).
    // [PERFORMANCE] Built once per page, on its first visit in an open window (a few closures per row then). Nothing
    //               per frame: controls fire their own events, settings update controls through their change events.

    /// <summary>Creates headers and setting rows for one Settings window. Call <see cref="Teardown"/> on close.</summary>
    internal sealed class UISettingRows
    {
        private const float LineSpacing = 8f;     // label ↔ control column, and between a control's lines
        private const float CheckboxSize = 40f;   // the old size; Mistress decides after seeing it
        private const float ControlHeight = UITextBox.Height; // slider / text boxes
        private const float DropdownHeight = UICapsuleButton.Height; // Mistress: button-sized
        private const float SwatchSize = 40f;     // the colour row's swatch, square like the checkbox
        private const int HexMaxLength = 9;       // "#RRGGBBAA"
        private const float CheckmarkInset = 4f;  // the tick's gap inside the box
        private const float RevertSize = CheckboxSize; // the reset icon, square

        private readonly Color _windowColor;
        private readonly List<Action> _teardown = new List<Action>();

        /// <param name="windowColor">The window's colour (rows use its row shade).</param>
        internal UISettingRows(Color windowColor) { _windowColor = windowColor; }

        /// <summary>A section header (bold, on the panel). Returns its object.</summary>
        internal GameObject Header(Transform page, string title)
        {
            var label = UILabel.Add(page, title, UIStyle.HeaderSize, UILabel.TextOnLight, TextAlignmentOptions.Left);
            label.fontStyle = FontStyles.Bold;
            return label.gameObject;
        }

        /// <summary>
        /// A row for <paramref name="setting"/>: a slot card with its label and (for the types done so far) its control.
        /// Returns the card's object.
        /// </summary>
        internal GameObject Row(Transform page, Setting setting)
        {
            if (setting is ActionSetting action) return ActionRow(page, action);
            var card = UISlotCard.Add(page, _windowColor);
            UITooltip.AddTo(card.gameObject, setting.Description); // [CHANGED] 2026-11-29: whole-row hover (Mistress)
            var line = NewLine(card.transform);
            var label = UILabel.Add(line, setting.Label, UIStyle.BodySize, UILabel.TextOnLight, TextAlignmentOptions.Left);
            label.enableWordWrapping = true; // long labels wrap instead of pushing the control out
            label.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            var column = NewRect(line, "Control");
            var size = column.gameObject.AddComponent<LayoutElement>();
            size.minWidth = size.preferredWidth = UIStyle.ControlWidth;
            size.flexibleWidth = 0f; // fixed: a slider inside made it stretch with the label (columns didn't line up)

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
                case KeyBindSetting k: size.minHeight = UIKeySlot.Height; KeySlots(column, k); break;
            }
            RevertButton(line, setting); // [CHANGED] 2026-11-29: every type with a value (keys too: the game's defaults)
            FollowEnabled(column, setting);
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

        // [CHANGED] 2026-12-02 (Mistress): a setting with an enable condition greys its control (a non-interactable
        // CanvasGroup: Unity shows every control in it in its disabled shade) and re-checks when its watched setting
        // changes. [PERFORMANCE] One condition check per change of the watched setting.
        private void FollowEnabled(RectTransform column, Setting setting)
        {
            if (setting.EnableCondition == null) return;
            var group = column.gameObject.AddComponent<CanvasGroup>();
            Action update = () => group.interactable = setting.EnabledInMenu;
            if (setting.EnableWatch != null) Follow(setting.EnableWatch, update);
            update();
        }

        // Runs changed now on every change of setting, until Teardown.
        private void Follow(Setting setting, Action changed)
        {
            setting.AnyChanged += changed;
            _teardown.Add(() => setting.AnyChanged -= changed);
        }

        // ---- Controls -----------------------------------------------------------------------------------------------

        // [CHANGED] 2026-11-27: a Pink Slime box (its hover / pressed shades, a lift bounce) with the green tick
        // (Mistress's copy of the game's) that pops in when ticked. Private here until a second piece needs a checkbox.
        private void Checkbox(RectTransform column, BoolSetting setting)
        {
            var box = UISpriteImage.Add(column, "Checkbox", UISpriteLibrary.Slot, Color.white, UIStyle.CornersSmall);
            var rect = box.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 0.5f);
            rect.sizeDelta = new Vector2(CheckboxSize, CheckboxSize);
            var toggle = box.gameObject.AddComponent<Toggle>();
            toggle.targetGraphic = box;
            SoundEffectTrigger.ClickSoundOnPointer(box.gameObject); // [CHANGED] 2026-12-03: click sound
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
            Follow(setting, () => { syncing = true; toggle.isOn = setting.Value; syncing = false; });
        }

        // [CHANGED] 2026-11-27 (Mistress's old design): UISlider (Pink Slime fill) filling the control column.
        private void Slider(RectTransform column, Setting setting, float min, float max, float step, bool whole,
                            Func<float> get, Action<float> set)
        {
            if (!(max > min) || float.IsInfinity(max - min))
            {
                Main.Log.Warn($"UISettingRows: '{setting.Key}' has no usable range for a slider.");
                return;
            }
            var slider = UISlider.Add(column, min, max, step, whole, UIColorShades.Panel(_windowColor),
                                      ColorPresetLibrary.Get(ColorPresetLibrary.PinkSlime), set);
            UIStretch.Fill(slider.Root);
            slider.SetValueWithoutNotify(get());
            slider.WheelOver(column.parent.parent.gameObject); // [CHANGED] 2026-12-03 (Mistress): the row's card (card → line → column)
            Follow(setting, () => slider.SetValueWithoutNotify(get()));
        }

        // [CHANGED] 2026-11-29 (Mistress): free text as a UITextBox filling the control column. Applies on Enter / click
        // away; any text is kept (no choices to check).
        private void TextBox(RectTransform column, StringSetting setting)
        {
            var field = UITextBox.Add(column, UIStyle.ControlWidth, InputField.ContentType.Standard, centred: false);
            var rect = (RectTransform)field.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 0.5f);
            field.text = setting.Value;
            field.onEndEdit.AddListener(text => setting.Value = text);
            Follow(setting, () => { if (!field.isFocused) field.text = setting.Value; });
        }

        // [CHANGED] 2026-11-29 (Mistress's old design): two lines, [preset dropdown] / [swatch] [hex box]. The dropdown
        // lists the visible presets plus "Custom" (shown when the colour matches none); the hex shows alpha only when
        // it isn't opaque; invalid hex reverts. The swatch opens the colour picker (live).
        // [SOURCE] Our old SettingRows.ColorControl.
        private void ColorControl(RectTransform column, ColorSetting setting)
        {
            var stack = column.gameObject.AddComponent<VerticalLayoutGroup>();
            stack.spacing = LineSpacing;
            stack.childControlWidth = stack.childControlHeight = true;
            stack.childForceExpandWidth = stack.childForceExpandHeight = false;

            var presets = ColorPresetLibrary.Visible();
            var names = new List<string>(presets.Count + 1);
            int custom = 0;
            void FillNames()
            {
                names.Clear();
                foreach (var p in presets) names.Add(p.DisplayName); // [CHANGED] 2026-12-01: translated built-in names
                names.Add(CoreUITexts.CommonCustom.Value); // last option (matches no preset)
                custom = names.Count - 1;
            }
            FillNames();

            var dropdown = UIDropdown.Add(column, names, _windowColor, new Vector2(UIStyle.ControlWidth, DropdownHeight));
            var line = NewRect(column, "Swatch Line");
            var row = line.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.spacing = LineSpacing;
            row.childAlignment = TextAnchor.MiddleLeft;
            row.childControlWidth = row.childControlHeight = true;
            row.childForceExpandWidth = row.childForceExpandHeight = false;
            var swatch = Swatch(line, setting);
            var hex = UITextBox.Add(line, UIStyle.ControlWidth - SwatchSize - LineSpacing, InputField.ContentType.Standard, centred: false);
            hex.characterLimit = HexMaxLength;

            bool syncing = false;
            Action show = () =>
            {
                syncing = true;
                var color = setting.Value;
                swatch.color = color;
                if (!hex.isFocused) hex.text = ColorSetting.ToHex(color);
                int index = ColorPresetLibrary.IndexFor(presets, color, dropdown.value);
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
            Follow(setting, show);

            // [CHANGED] 2026-11-29: the player saved / deleted a preset (in the picker): new list, same colour.
            Action presetsChanged = () =>
            {
                presets.Clear();
                presets.AddRange(ColorPresetLibrary.Visible());
                FillNames();
                syncing = true;
                dropdown.ClearOptions();
                dropdown.AddOptions(names);
                syncing = false;
                show();
            };
            ColorPresetLibrary.Changed += presetsChanged;
            _teardown.Add(() => ColorPresetLibrary.Changed -= presetsChanged);
        }

        // The colour row's swatch: shows the colour; clicking opens the picker on this setting (changes apply live).
        private static Image Swatch(Transform line, ColorSetting setting)
        {
            var swatch = UISpriteImage.Add(line, "Swatch", UISpriteLibrary.Slot, setting.Value, UIStyle.CornersSmall);
            var size = swatch.gameObject.AddComponent<LayoutElement>();
            size.minWidth = size.preferredWidth = size.minHeight = size.preferredHeight = SwatchSize;
            var open = swatch.gameObject.AddComponent<Button>();
            open.transition = Selectable.Transition.None; // its colour is the setting's, not a state tint
            open.onClick.AddListener(() =>
                UIColorPicker.Open(() => setting.Label, setting.Value, c => setting.Value = c, swatch.canvas));
            SoundEffectTrigger.ClickSound(open); // [CHANGED] 2026-12-03: click sound (mouse or key)
            UIBounce.AddTo(swatch.gameObject).Lift = true;
            return swatch;
        }

        // [CHANGED] 2026-11-29 (slice 3d-1, Mistress's old design): an action is the whole row: one Pink capsule button
        // (Pink = actions) named after the setting, the page's full width, in place of a card (a capsule inside a card
        // looked nested). Nothing to reset, so no reset arrow.
        private static GameObject ActionRow(Transform page, ActionSetting setting)
        {
            var button = UICapsuleButton.Add(page, setting.Label, ColorPresetLibrary.Get(ColorPresetLibrary.PinkSlime),
                                             Vector2.zero, setting.Invoke); // width from the page, button height
            UITooltip.AddTo(button.gameObject, setting.Description);
            return button.gameObject;
        }

        // [CHANGED] 2026-11-29 (slice 4b): a key binding as two UIKeySlots (primary | secondary) filling the control
        // column. Redrawn when the setting changes and when the game reports changed keys (one rebind can move another
        // action's key, e.g. Reset Options).
        // [SOURCE] InputDirector.onKeysChanged (decompile).
        private void KeySlots(RectTransform column, KeyBindSetting setting)
        {
            var row = column.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.spacing = LineSpacing;
            row.childAlignment = TextAnchor.MiddleLeft;
            row.childControlWidth = row.childControlHeight = true;
            row.childForceExpandWidth = row.childForceExpandHeight = false;
            float width = (UIStyle.ControlWidth - LineSpacing) / 2f;
            var slots = new UIKeySlot[KeyBindSetting.Slots.Length];
            for (int i = 0; i < slots.Length; i++)
                slots[i] = UIKeySlot.Add(column, width, setting, KeyBindSetting.Slots[i], _windowColor);
            Follow(setting, () => { foreach (var s in slots) if (s != null) s.Refresh(); });

            var input = SRSingleton<GameContext>.Instance != null ? SRSingleton<GameContext>.Instance.InputDirector : null;
            if (input == null) return;
            InputDirector.OnKeysChanged keysChanged = setting.Refresh;
            input.onKeysChanged += keysChanged;
            _teardown.Add(() => { if (input != null) input.onKeysChanged -= keysChanged; });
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
            Follow(setting, () =>
            {
                syncing = true;
                dropdown.SetValueWithoutNotify(Mathf.Max(0, choice.SelectedIndex));
                syncing = false;
            });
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
            SoundEffectTrigger.ClickSound(button); // [CHANGED] 2026-12-03: click sound (mouse or key)
            UIBounce.AddTo(icon.gameObject).Lift = true;

            var group = slot.gameObject.AddComponent<CanvasGroup>();
            Action update = () =>
            {
                bool changed = !setting.IsDefault;
                group.alpha = changed ? 1f : 0f;
                group.interactable = group.blocksRaycasts = changed;
            };
            update();
            Follow(setting, update);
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

        private static RectTransform NewRect(Transform parent, string name)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            return rect;
        }
    }
}
