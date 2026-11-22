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
        private const float SwatchSize = 40f;
        private const string KeyboardTitlePrefix = "m.slimecow.setting.";

        private readonly List<Action> _cleanup;

        /// <param name="cleanup">Receives an unsubscribe action for every event subscription made.</param>
        public SettingRows(List<Action> cleanup)
        {
            _cleanup = cleanup;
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
            var row = NewRow(parent, setting);
            var label = Kit.Kit.Label(row, setting.Label);
            Kit.Kit.Layout(label, flexibleWidth: 1f);

            var control = ControlColumn(row);
            switch (setting)
            {
                case BoolSetting b: BoolControl(control, b); break;
                case IntSetting i: SliderControl(control, i, i.Min, i.Max, 1f, true, () => i.Value, v => i.Value = Mathf.RoundToInt(v)); break;
                case FloatSetting f: SliderControl(control, f, f.Min, f.Max, f.Step, false, () => f.Value, v => f.Value = v); break;
                case StringSetting s when s.HasChoices: DropdownControl(control, setting, s); break; // [CHANGED]
                case StringSetting s: StringControl(control, s); break; // before IEnumSetting: StringSetting implements it
                case IEnumSetting e: DropdownControl(control, setting, e); break;
                case ColorSetting c: ColorControl(control, c); break;
                default: Main.Log.Warn($"SettingRows: no control for setting type {setting.GetType().Name} ('{setting.Key}')."); break;
            }
            ResetButton(row, setting);
        }

        // ---- Controls --------------------------------------------------------------------------------------------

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
            var valueText = Kit.Kit.Label(column, "", UiStyle.BodySize, UiStyle.TextDark, TextAlignmentOptions.MidlineRight);
            Kit.Kit.Layout(valueText, ValueWidth);
            AddDescription(slider.gameObject, setting);

            string format = whole || step >= 1f ? "0" : step >= 0.1f ? "0.0" : "0.00";
            bool syncing = false;
            slider.minValue = min;
            slider.maxValue = max;
            slider.wholeNumbers = whole;
            slider.value = get();
            valueText.text = get().ToString(format);

            slider.onValueChanged.AddListener(v =>
            {
                if (syncing) return;
                if (!whole && step > 0f) v = Mathf.Round(v / step) * step;
                set(v);
            });
            Subscribe(setting, () =>
            {
                syncing = true;
                slider.value = get();
                syncing = false;
                valueText.text = get().ToString(format);
            });
        }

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

        private void ColorControl(Transform column, ColorSetting setting)
        {
            var swatch = Kit.Kit.Picture(column, "Swatch", UiSprites.Slot, setting.Value, UiStyle.CornersSmall * 2f);
            Kit.Kit.Layout(swatch, SwatchSize, SwatchSize);
            var field = KitInputs.TextField(column, KeyboardTitleKey(setting), UiStyle.ControlWidth - SwatchSize - UiStyle.Spacing);
            AddDescription(field.gameObject, setting);

            void Show()
            {
                field.text = "#" + ColorUtility.ToHtmlStringRGBA(setting.Value);
                swatch.color = setting.Value;
            }

            Show();
            field.onEndEdit.AddListener(text =>
            {
                if (ColorSetting.TryParseHex(text, out var c)) setting.Value = c;
                Show(); // normalise the text, or revert an invalid entry
            });
            Subscribe(setting, Show);
        }

        private void ResetButton(Transform row, Setting setting)
        {
            // [CHANGED] Undo-arrow icon instead of a "Reset" text button (Mistress's design).
            var button = Kit.Kit.IconButton(row, UiSprites.UndoArrow, setting.Reset, UiStyle.IconButtonSize);
            AddDescription(button.gameObject, setting);

            // [CHANGED] Only shown while the value differs from its default. Hidden via CanvasGroup (keeps its layout
            // slot, so nothing shifts when it appears).
            var group = button.gameObject.AddComponent<CanvasGroup>();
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

        private Transform NewRow(Transform parent, Setting setting)
        {
            var row = Kit.Kit.NewRect(parent, "Row " + setting.Key);
            Kit.Kit.Row(row, UiStyle.Spacing, new RectOffset(RowIndent, 0, 0, 0)); // indented under the header
            Kit.Kit.Layout(row, preferredHeight: UiStyle.RowHeight, minHeight: UiStyle.RowHeight);
            // [CHANGED] Tooltip on the whole row (invisible hit area covers the gaps), so moving between label,
            // control and undo arrow doesn't make it blink.
            Kit.Kit.HitArea(row);
            Kit.Kit.AddTooltip(row.gameObject, setting.Description, onHover: true, onSelect: false);
            return row;
        }

        // Fixed-width column so every control starts at the same x, whatever its type.
        private static Transform ControlColumn(Transform row)
        {
            var column = Kit.Kit.NewRect(row, "Control");
            Kit.Kit.Row(column, UiStyle.Spacing);
            Kit.Kit.Layout(column, UiStyle.ControlWidth + UiStyle.Spacing + ValueWidth, UiStyle.RowHeight);
            return column;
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
