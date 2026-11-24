using System;
using System.Collections.Generic;
using SlimecowCore.Settings;
using SlimecowCore.UI.Kit;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SlimecowCore.UI
{
    // [CHANGED] Builds one settings row per setting type from the Slimecow UI kit (no cloned game controls) and keeps
    // control and setting in sync both ways (live apply). Every row: [label | fixed control column | Reset], so all
    // controls line up.
    // [SOURCE] Kit controls (KitBasics / KitInputs); layout from Mistress's feedback (bold headers, indented rows).
    // [PERFORMANCE] Built once per module page (first time it's shown). No per-frame work: controls fire their own
    //          events, settings update controls through AnyChanged; subscriptions are undone when the window closes.

    /// <summary>Creates headers and setting rows. Every subscription it makes is registered for cleanup.</summary>
    internal sealed class SettingRows
    {
        private const float HeaderHeight = 64f;
        private const int RowIndent = 32;
        private const float ValueWidth = 90f;
        private const float DefaultWheelSteps = 100f; // [CHANGED] wheel step = range / this, for floats without a step
        private const float SwatchSize = 40f;
        private const float HexFieldWidth = UiStyle.ControlWidth - SwatchSize - UiStyle.Spacing; // swatch + hex = control width
        private const float LineGap = 8f; // between the lines of a multi-line control
        private const string CustomPresetLabel = "Custom";
        private const string KeyboardTitlePrefix = "m.slimecow.setting.";

        private readonly List<Action> _cleanup;
        private readonly KitColorPicker _picker;

        /// <param name="cleanup">Receives an unsubscribe action for every event subscription made.</param>
        /// <param name="picker">Opened by colour swatches; may be null.</param>
        public SettingRows(List<Action> cleanup, KitColorPicker picker)
        {
            _cleanup = cleanup;
            _picker = picker;
        }

        // ---- Public builders --------------------------------------------------------------------------------------

        public void Header(Transform parent, string text)
        {
            var label = Kit.Kit.Label(parent, text, UiStyle.HeaderSize, UiStyle.TextDark, TextAlignmentOptions.BottomLeft);
            label.fontStyle = FontStyles.Bold;
            Kit.Kit.Layout(label, preferredHeight: HeaderHeight, minHeight: HeaderHeight); // tall = space above the group
        }

        /// <summary>Adds the row for one setting. Unknown types get a label only (logged).</summary>
        public void Row(Transform parent, Setting setting)
        {
            if (setting is ActionSetting action) { ActionRow(parent, action); return; } // [CHANGED] whole row = button

            // [CHANGED] Colour rows take two lines: [preset dropdown] / [swatch] [hex] (Mistress's layout).
            int lines = setting is ColorSetting ? 2 : 1;
            var row = NewRow(parent, setting, lines);
            // [CHANGED] Label wraps within the space left of the control (preferred width 0 = never pushes the control);
            // the row grows to fit a wrapped label (Mistress: option a).
            var label = Kit.Kit.Label(row, setting.Label);
            label.enableWordWrapping = true;
            Kit.Kit.Layout(label, preferredWidth: 0f, flexibleWidth: 1f);

            var control = ControlColumn(row, lines);
            switch (setting)
            {
                case BoolSetting b: BoolControl(control, b); break;
                case IntSetting i: SliderControl(control, i, i.Min, i.Max, 1f, true, () => i.Value, v => i.Value = Mathf.RoundToInt(v)); break;
                case FloatSetting f: SliderControl(control, f, f.Min, f.Max, f.Step, false, () => f.Value, v => f.Value = v); break;
                case StringSetting s when s.HasChoices: DropdownControl(control, setting, s); break; // [CHANGED]
                case StringSetting s: StringControl(control, s); break; // before IEnumSetting: StringSetting implements it
                case IEnumSetting e: DropdownControl(control, setting, e); break;
                case ColorSetting c: ColorControl(control, c); break;
                case KeyBindSetting k: KeyBindControl(control, k); break; // [CHANGED]
                default: Main.Log.Warn($"SettingRows: no control for setting type {setting.GetType().Name} ('{setting.Key}')."); break;
            }
            ResetButton(row, setting);
        }

        // ---- Controls --------------------------------------------------------------------------------------------

        // [CHANGED] Button rows (Mistress): the whole row (after the indent) is one capsule button showing the label.
        private void ActionRow(Transform parent, ActionSetting setting)
        {
            var row = NewRow(parent, setting, 1);
            var button = Kit.Kit.CapsuleButton(row, setting.Label, Kit.SlimeColors.Pink, setting.Invoke); // [CHANGED] pink (Mistress)
            Kit.Kit.Layout(button, preferredHeight: UiStyle.RowHeight, flexibleWidth: 1f);
            AddDescription(button.gameObject, setting);
        }

        private void BoolControl(Transform column, BoolSetting setting)
        {
            var toggle = KitInputs.Checkbox(column);
            AddDescription(toggle.gameObject, setting);

            bool syncing = false;
            toggle.isOn = setting.Value;
            toggle.onValueChanged.AddListener(on => { if (!syncing) setting.Value = on; });
            Subscribe(setting, () => { syncing = true; toggle.isOn = setting.Value; syncing = false; });
        }

        private void SliderControl(Transform column, Setting setting, float min, float max, float step, bool whole,
                                   Func<float> get, Action<float> set)
        {
            if (!(max > min) || float.IsInfinity(max - min))
            {
                Main.Log.Warn($"SettingRows: '{setting.Key}' has no usable range for a slider.");
                return;
            }

            var slider = KitInputs.Slider(column);
            AddDescription(slider.gameObject, setting);

            // [CHANGED] The value is an editable text box (Mistress): type a number and confirm (Enter / click away);
            // while it's being edited the mouse wheel steps the value up / down. Invalid input reverts.
            var field = KitInputs.TextField(column, KeyboardTitleKey(setting), ValueWidth);
            field.contentType = whole ? InputField.ContentType.IntegerNumber : InputField.ContentType.DecimalNumber;
            AddDescription(field.gameObject, setting);

            string format = whole || step >= 1f ? "0" : step >= 0.1f ? "0.0" : "0.00";
            float wheelStep = whole ? 1f : step > 0f ? step : (max - min) / DefaultWheelSteps;
            bool syncing = false;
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

            slider.onValueChanged.AddListener(v => { if (!syncing) Apply(v); });
            field.onEndEdit.AddListener(text =>
            {
                if (TryParse(text, out float typed)) Apply(typed);
                field.text = Format(get(), format); // also reverts invalid input
            });
            KitInputs.WheelStep.Add(field, steps => Apply(get() + steps * wheelStep));

            Subscribe(setting, () =>
            {
                syncing = true;
                slider.value = get();
                syncing = false;
                field.text = Format(get(), format);
            });
        }

        // [CHANGED] Numbers in the value boxes: invariant culture (a "." decimal point), and "," accepted when typing.
        private static string Format(float v, string format) => v.ToString(format, System.Globalization.CultureInfo.InvariantCulture);

        private static bool TryParse(string text, out float value) =>
            float.TryParse((text ?? "").Replace(',', '.'), System.Globalization.NumberStyles.Float,
                           System.Globalization.CultureInfo.InvariantCulture, out value);

        private void DropdownControl(Transform column, Setting setting, IEnumSetting enumSetting)
        {
            var dropdown = KitInputs.Dropdown(column, enumSetting.OptionNames);
            AddDescription(dropdown.gameObject, setting);

            bool syncing = false;
            dropdown.value = enumSetting.SelectedIndex;
            dropdown.RefreshShownValue();
            dropdown.onValueChanged.AddListener(i => { if (!syncing) enumSetting.SelectedIndex = i; });
            Subscribe(setting, () =>
            {
                syncing = true;
                dropdown.value = enumSetting.SelectedIndex;
                dropdown.RefreshShownValue();
                syncing = false;
            });
        }

        private void StringControl(Transform column, StringSetting setting)
        {
            var field = KitInputs.TextField(column, KeyboardTitleKey(setting));
            AddDescription(field.gameObject, setting);

            field.text = setting.Value;
            field.onEndEdit.AddListener(text => setting.Value = text);
            Subscribe(setting, () => field.text = setting.Value);
        }

        // [CHANGED] [Preset dropdown] [Swatch] [Hex] (Mistress's design). The dropdown shows "Custom" when the colour
        // matches no preset; the hex shows alpha only when it isn't opaque. The swatch opens the picker (next step).
        // [CHANGED] Key binding: [primary slot] [secondary slot] filling the control column (Mistress). Redraws when the
        // game reports changed keys (any row's change can move another's, e.g. Reset Options).
        // [PERFORMANCE] One onKeysChanged subscription per key row, undone on close; redraws only on key changes.
        private void KeyBindControl(Transform column, KeyBindSetting setting)
        {
            float width = (UiStyle.ControlWidth + ValueWidth) / 2f; // two slots + one gap = the column width
            var slots = new KeyBindSlot[KeyBindSetting.Slots.Length];
            for (int i = 0; i < slots.Length; i++)
            {
                slots[i] = KeyBindSlot.Create(column, width, setting, KeyBindSetting.Slots[i]);
                AddDescription(slots[i].gameObject, setting);
            }
            Subscribe(setting, () => { foreach (var s in slots) if (s != null) s.Refresh(); });

            var input = SRSingleton<GameContext>.Instance.InputDirector;
            InputDirector.OnKeysChanged onKeys = setting.Refresh;
            input.onKeysChanged += onKeys;
            _cleanup.Add(() => { if (input != null) input.onKeysChanged -= onKeys; });
        }

        private void ColorControl(Transform column, ColorSetting setting)
        {
            var presets = ColorPresets.All; // live list: includes the player's presets
            var names = new List<string>(presets.Count + 1);
            int customIndex = 0;
            void FillNames()
            {
                names.Clear();
                for (int i = 0; i < presets.Count; i++) names.Add(presets[i].Name);
                names.Add(CustomPresetLabel); // last option
                customIndex = names.Count - 1;
            }
            FillNames();

            var dropdown = KitInputs.Dropdown(column, names);          // line 1, same width as other controls
            var line = ControlLine(column);                             // line 2
            var swatch = Kit.Kit.Picture(line, "Swatch", UiSprites.Slot, setting.Value, UiStyle.CornersSmall * 2f);
            Kit.Kit.Layout(swatch, SwatchSize, SwatchSize);
            if (_picker != null)
            {
                // [CHANGED] The swatch opens the colour picker; its changes apply live to the setting.
                var open = swatch.gameObject.AddComponent<Button>();
                open.targetGraphic = swatch;
                UiStyle.ApplyVanillaTransition(open);
                open.onClick.AddListener(() => _picker.Open(setting.Label, setting.Value, c => setting.Value = c));
            }
            var field = KitInputs.TextField(line, KeyboardTitleKey(setting), HexFieldWidth);
            AddDescription(dropdown.gameObject, setting);
            AddDescription(field.gameObject, setting);

            bool syncing = false;
            void Show()
            {
                syncing = true;
                field.text = ColorSetting.ToHex(setting.Value);
                swatch.color = setting.Value;
                int index = ColorPresets.IndexFor(setting.Value, dropdown.value);
                dropdown.value = index >= 0 ? index : customIndex;
                dropdown.RefreshShownValue();
                syncing = false;
            }

            Show();
            dropdown.onValueChanged.AddListener(i =>
            {
                if (syncing) return;
                if (i >= 0 && i < presets.Count) setting.Value = presets[i].Color;
                Show(); // "Custom" picked by hand: snap back to what the colour really is
            });
            field.onEndEdit.AddListener(text =>
            {
                if (ColorSetting.TryParseHex(text, out var c)) setting.Value = c;
                Show(); // normalise the text, or revert an invalid entry
            });
            Subscribe(setting, Show);

            // [CHANGED] Presets saved / deleted in the picker: rebuild this dropdown's list (matching unsubscribe).
            Action presetsChanged = () =>
            {
                FillNames();
                syncing = true;
                dropdown.ClearOptions();
                dropdown.AddOptions(names);
                syncing = false;
                Show();
            };
            ColorPresets.Changed += presetsChanged;
            _cleanup.Add(() => ColorPresets.Changed -= presetsChanged);
        }

        private void ResetButton(Transform row, Setting setting)
        {
            // [CHANGED] Undo-arrow icon instead of a "Reset" text button (Mistress's design).
            // [CHANGED] The Boom slime (Mistress, slime roles) instead of the undo arrow; square, not stretched.
            // [CHANGED] The show / hide CanvasGroup lives on a wrapper (Mistress: icons turned up dim after page replays):
            // the bounce's intro fades its own object's CanvasGroup, so sharing one made hidden icons visible but disabled.
            var slot = Kit.Kit.NewRect(row, "Revert");
            Kit.Kit.Layout(slot, UiStyle.RevertIconSize.x, UiStyle.RevertIconSize.y);
            var button = Kit.Kit.IconButton(slot, UiSprites.RevertSlime, setting.Reset, UiStyle.RevertIconSize);
            Kit.Kit.Fill((RectTransform)button.transform, 0f, 0f, 0f, 0f);
            ((Image)button.targetGraphic).preserveAspect = true;
            var icon = (Image)button.targetGraphic;
            Kit.KitBounce.AddTo(button.gameObject).Lift = true; // [CHANGED] hover / press bounce (Mistress); Lift: bounces out over list / frame clipping
            var cracks = Kit.KitCracks.AddTo(icon, onHover: true); // [CHANGED] Boom: cracks on hover (Mistress)
            Kit.KitIconStyle.AddTo(icon, UiSprites.RevertSlime, UiSprites.RevertArrow, cracks); // [CHANGED] Slimes / Icons
            AddDescription(button.gameObject, setting);

            // [CHANGED] Only shown while the value differs from its default. Hidden via CanvasGroup (keeps its layout
            // slot, so nothing shifts when it appears).
            var group = slot.gameObject.AddComponent<CanvasGroup>();
            void UpdateVisibility()
            {
                bool changed = !setting.IsDefault;
                group.alpha = changed ? 1f : 0f;
                group.interactable = changed;
                group.blocksRaycasts = changed;
            }
            UpdateVisibility();
            Subscribe(setting, UpdateVisibility);
        }

        // ---- Helpers ---------------------------------------------------------------------------------------------

        private static float RowHeightFor(int lines) => lines * UiStyle.RowHeight + (lines - 1) * LineGap;

        private Transform NewRow(Transform parent, Setting setting, int lines)
        {
            var row = Kit.Kit.NewRect(parent, "Row " + setting.Key);
            Kit.Kit.Row(row, UiStyle.Spacing, new RectOffset(RowIndent, 0, 0, 0)); // indented under the header
            // [CHANGED] Min height only: the row's layout group supplies the preferred height, so a wrapped label
            // makes the row taller. [PERFORMANCE] Measured once when the page is built.
            Kit.Kit.Layout(row, minHeight: RowHeightFor(lines));
            // [CHANGED] Tooltip on the whole row (invisible hit area covers the gaps), so moving between label,
            // control and undo arrow doesn't make it blink.
            Kit.Kit.HitArea(row);
            Kit.Kit.AddTooltip(row.gameObject, setting.Description, onHover: true, onSelect: false);
            return row;
        }

        // Fixed-width column so every control starts at the same x, whatever its type.
        // Multi-line controls get a vertical stack (children keep their own widths) instead of a row.
        private static Transform ControlColumn(Transform row, int lines)
        {
            var column = Kit.Kit.NewRect(row, "Control");
            if (lines > 1)
            {
                var stack = Kit.Kit.Column(column, LineGap);
                stack.childForceExpandWidth = false;
            }
            else Kit.Kit.Row(column, UiStyle.Spacing);
            Kit.Kit.Layout(column, UiStyle.ControlWidth + UiStyle.Spacing + ValueWidth, RowHeightFor(lines));
            return column;
        }

        // One horizontal line inside a multi-line control.
        private static Transform ControlLine(Transform column)
        {
            var line = Kit.Kit.NewRect(column, "Line");
            Kit.Kit.Row(line, UiStyle.Spacing);
            Kit.Kit.Layout(line, UiStyle.ControlWidth, UiStyle.RowHeight);
            return line;
        }

        // [CHANGED] "ui" bundle key holding the setting's label, used as the Steam on-screen keyboard title (gamepad).
        // Registered once per setting. [SOURCE] SRML TranslationPatcher, as for keybind labels.
        private static readonly HashSet<string> RegisteredKeys = new HashSet<string>();

        private static string KeyboardTitleKey(Setting setting)
        {
            string key = KeyboardTitlePrefix + setting.ModId + "." + setting.Key;
            if (RegisteredKeys.Add(key))
            {
                try { SRML.SR.TranslationPatcher.AddUITranslation(key, setting.Label); }
                catch (Exception e) { Main.Log.Warn($"SettingRows: keyboard title for '{setting.Key}' not registered: {e.Message}"); }
            }
            return key;
        }

        private void Subscribe(Setting setting, Action refresh)
        {
            Action handler = () => refresh();
            setting.AnyChanged += handler;
            _cleanup.Add(() => setting.AnyChanged -= handler);
        }

        // [CHANGED] Keyboard / gamepad: the selected control shows the tooltip (mouse hover is handled by the row).
        private static void AddDescription(GameObject go, Setting setting) =>
            Kit.Kit.AddTooltip(go, setting.Description, onHover: false, onSelect: true);
    }
}
