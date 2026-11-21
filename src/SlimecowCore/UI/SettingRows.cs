using System;
using System.Collections.Generic;
using SlimecowCore.Settings;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SlimecowCore.UI
{
    // [CHANGED] Builds one settings row per setting type from the game's own controls (checkbox, slider, dropdown,
    // text field, pink button) and keeps control and setting in sync both ways (live apply).
    // [SOURCE] Templates via UiTemplates (Options / New Game prefabs). Persistent listeners on clones are replaced
    //          by new event objects; XlateText is removed so the game's translations don't overwrite our text.
    // [PERFORMANCE] Built once per module page (first time it's shown). No per-frame work: controls fire their own
    //          events, settings update controls through AnyChanged; subscriptions are undone when the window closes.

    /// <summary>Creates headers and setting rows. Every subscription it makes is registered for cleanup.</summary>
    internal sealed class SettingRows
    {
        private const float RowHeight = 50f;
        private const float ControlWidth = 300f;
        private const float ValueWidth = 90f;
        private const float ResetWidth = 110f;
        private const float SwatchSize = 40f;
        private const float HeaderFontSize = 34f;
        private const float HeaderHeight = 64f;
        private const int RowIndent = 32;
        private const float Spacing = 16f;
        private const string ResetText = "Reset";

        private readonly List<Action> _cleanup;
        private readonly Action<string> _describe;

        /// <param name="cleanup">Receives an unsubscribe action for every event subscription made.</param>
        /// <param name="describe">Called with a setting's description when its row is hovered or selected.</param>
        public SettingRows(List<Action> cleanup, Action<string> describe)
        {
            _cleanup = cleanup;
            _describe = describe;
        }

        // ---- Public builders --------------------------------------------------------------------------------------

        public void Header(Transform parent, string text)
        {
            var label = CloneLabel(parent, text);
            if (label == null) return;
            // [CHANGED] The game's text styler re-applies its standard size/style; remove it so ours sticks.
            foreach (var styler in label.GetComponents<MeshTextStyler>()) UnityEngine.Object.DestroyImmediate(styler);
            label.fontSize = HeaderFontSize;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.BottomLeft; // sits low in its taller slot = space above the group
            SetLayout(label.gameObject, minHeight: HeaderHeight);
        }

        /// <summary>Adds the row for one setting. Unknown types get a read-only label (logged).</summary>
        public void Row(Transform parent, Setting setting)
        {
            var row = NewRow(parent, setting);
            switch (setting)
            {
                case BoolSetting b: BoolControl(row, b); break;
                case IntSetting i: SliderControl(row, i, i.Min, i.Max, 1f, true, () => i.Value, v => i.Value = Mathf.RoundToInt(v)); break;
                case FloatSetting f: SliderControl(row, f, f.Min, f.Max, f.Step, false, () => f.Value, v => f.Value = v); break;
                case IEnumSetting e: DropdownControl(row, setting, e); break;
                case ColorSetting c: ColorControl(row, c); break;
                case StringSetting s: StringControl(row, s); break;
                default:
                    CloneLabel(row, setting.Label);
                    Main.Log.Warn($"SettingRows: no control for setting type {setting.GetType().Name} ('{setting.Key}').");
                    break;
            }
            ResetButton(row, setting);
        }

        // ---- Controls --------------------------------------------------------------------------------------------

        private void BoolControl(Transform row, BoolSetting setting)
        {
            // The game's checkbox includes its own label (label left, box right), so it fills the row.
            var go = Clone(UiTemplates.Options(UiTemplates.Toggle), row);
            var toggle = go != null ? go.GetComponent<Toggle>() : null;
            if (toggle == null) { CloneLabel(row, setting.Label); return; }

            var label = go.GetComponentInChildren<TMP_Text>(true);
            if (label != null) label.text = setting.Label;
            SetLayout(go, flexibleWidth: 1f, minHeight: RowHeight);
            AddDescription(go, setting);

            bool syncing = false;
            toggle.onValueChanged = new Toggle.ToggleEvent();
            toggle.isOn = setting.Value;
            toggle.onValueChanged.AddListener(on => { if (!syncing) setting.Value = on; });
            Subscribe(setting, () => { syncing = true; toggle.isOn = setting.Value; syncing = false; });
        }

        private void SliderControl(Transform row, Setting setting, float min, float max, float step, bool whole,
                                   Func<float> get, Action<float> set)
        {
            CloneLabel(row, setting.Label, flexible: true);
            var go = Clone(UiTemplates.Options(UiTemplates.Slider), row);
            var slider = go != null ? go.GetComponent<Slider>() : null;
            if (slider == null || !(max > min) || float.IsInfinity(max - min)) { Destroy(go); return; }

            SetLayout(go, flexibleWidth: 0f, preferredWidth: ControlWidth, minHeight: RowHeight); // [CHANGED] fixed width: sliders line up
            var valueText = CloneLabel(row, "");
            if (valueText != null)
            {
                valueText.alignment = TextAlignmentOptions.MidlineRight;
                SetLayout(valueText.gameObject, preferredWidth: ValueWidth);
            }
            AddDescription(go, setting);

            string format = whole || step >= 1f ? "0" : step >= 0.1f ? "0.0" : "0.00";
            bool syncing = false;
            slider.onValueChanged = new Slider.SliderEvent();
            slider.minValue = min;
            slider.maxValue = max;
            slider.wholeNumbers = whole;
            slider.value = get();
            if (valueText != null) valueText.text = get().ToString(format);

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
                if (valueText != null) valueText.text = get().ToString(format);
            });
        }

        private void DropdownControl(Transform row, Setting setting, IEnumSetting enumSetting)
        {
            CloneLabel(row, setting.Label, flexible: true);
            var go = Clone(UiTemplates.Options(UiTemplates.Dropdown), row);
            var dropdown = go != null ? go.GetComponent<TMP_Dropdown>() : null;
            if (dropdown == null) return;

            SetLayout(go, flexibleWidth: 0f, preferredWidth: ControlWidth, minHeight: RowHeight);
            AddDescription(go, setting);

            bool syncing = false;
            dropdown.onValueChanged = new TMP_Dropdown.DropdownEvent();
            dropdown.ClearOptions();
            dropdown.AddOptions(new List<string>(enumSetting.OptionNames));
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

        private void StringControl(Transform row, StringSetting setting)
        {
            CloneLabel(row, setting.Label, flexible: true);
            var field = CloneInputField(row, ControlWidth);
            if (field == null) return;
            AddDescription(field.gameObject, setting);

            field.text = setting.Value;
            field.onEndEdit.AddListener(text => setting.Value = text);
            Subscribe(setting, () => field.text = setting.Value);
        }

        private void ColorControl(Transform row, ColorSetting setting)
        {
            CloneLabel(row, setting.Label, flexible: true);
            var swatch = NewSwatch(row);
            var field = CloneInputField(row, ControlWidth - SwatchSize - Spacing);
            if (field == null) return;
            AddDescription(field.gameObject, setting);

            void Show()
            {
                field.text = "#" + ColorUtility.ToHtmlStringRGBA(setting.Value);
                if (swatch != null) swatch.color = setting.Value;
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
            var go = Clone(UiTemplates.Options(UiTemplates.PinkButton), row);
            var button = go != null ? go.GetComponent<Button>() : null;
            if (button == null) return;

            var text = go.GetComponentInChildren<TMP_Text>(true);
            if (text != null) text.text = ResetText;
            SetLayout(go, flexibleWidth: 0f, preferredWidth: ResetWidth, minHeight: 40f);
            button.onClick = new Button.ButtonClickedEvent();
            button.onClick.AddListener(setting.Reset);
            AddDescription(go, setting);
        }

        // ---- Helpers ---------------------------------------------------------------------------------------------

        private Transform NewRow(Transform parent, Setting setting)
        {
            var row = new GameObject("Row " + setting.Key, typeof(RectTransform));
            row.transform.SetParent(parent, false);
            var layout = row.AddComponent<HorizontalLayoutGroup>();
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.spacing = Spacing;
            layout.padding = new RectOffset(RowIndent, 0, 0, 0); // [CHANGED] settings indented under their header
            SetLayout(row, minHeight: RowHeight);
            AddDescription(row, setting);
            return row.transform;
        }

        private TMP_Text CloneLabel(Transform parent, string text, bool flexible = false)
        {
            var go = Clone(UiTemplates.Options(UiTemplates.Label), parent);
            var label = go != null ? go.GetComponent<TMP_Text>() : null;
            if (label == null) return null;
            label.text = text;
            label.alignment = TextAlignmentOptions.MidlineLeft;
            if (flexible) SetLayout(go, flexibleWidth: 1f, preferredWidth: -1f);
            return label;
        }

        private InputField CloneInputField(Transform parent, float width)
        {
            var go = Clone(UiTemplates.NewGame(UiTemplates.InputField), parent);
            var field = go != null ? go.GetComponent<InputField>() : null;
            if (field == null) return null;

            field.onEndEdit = new InputField.SubmitEvent();
            field.onValueChanged = new InputField.OnChangeEvent();
            field.characterLimit = 0;
            foreach (var init in go.GetComponents<InitSelected>()) UnityEngine.Object.DestroyImmediate(init); // don't steal focus
            SetLayout(go, flexibleWidth: 0f, preferredWidth: width, minHeight: RowHeight);
            return field;
        }

        private static Image NewSwatch(Transform parent)
        {
            var go = new GameObject("Swatch", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            SetLayout(go, preferredWidth: SwatchSize, minHeight: SwatchSize);
            return image;
        }

        /// <summary>Clones a template under parent and strips game-only parts. Null if the template is missing.</summary>
        private static GameObject Clone(Transform template, Transform parent)
        {
            if (template == null) return null;
            var go = UnityEngine.Object.Instantiate(template.gameObject, parent, false);
            go.SetActive(true);
            foreach (var xlate in go.GetComponentsInChildren<XlateText>(true)) UnityEngine.Object.DestroyImmediate(xlate);
            return go;
        }

        private static void Destroy(GameObject go)
        {
            if (go != null) UnityEngine.Object.Destroy(go);
        }

        private static void SetLayout(GameObject go, float flexibleWidth = -1f, float preferredWidth = -2f, float minHeight = -1f)
        {
            var element = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
            if (flexibleWidth >= 0f) element.flexibleWidth = flexibleWidth;
            if (preferredWidth > -2f) element.preferredWidth = preferredWidth;
            if (minHeight >= 0f) { element.minHeight = minHeight; element.preferredHeight = minHeight; }
        }

        private void Subscribe(Setting setting, Action refresh)
        {
            Action handler = () => refresh();
            setting.AnyChanged += handler;
            _cleanup.Add(() => setting.AnyChanged -= handler);
        }

        private void AddDescription(GameObject go, Setting setting)
        {
            if (go == null || string.IsNullOrEmpty(setting.Description)) return;
            var trigger = go.AddComponent<DescriptionTrigger>();
            trigger.Text = setting.Description;
            trigger.Show = _describe;
        }

        /// <summary>Shows a description when the object is hovered (mouse) or selected (keyboard / gamepad).</summary>
        private sealed class DescriptionTrigger : MonoBehaviour, IPointerEnterHandler, ISelectHandler
        {
            public string Text;
            public Action<string> Show;

            public void OnPointerEnter(PointerEventData eventData) => Show?.Invoke(Text);
            public void OnSelect(BaseEventData eventData) => Show?.Invoke(Text);
        }
    }
}
