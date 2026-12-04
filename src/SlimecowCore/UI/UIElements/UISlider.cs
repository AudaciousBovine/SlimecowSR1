using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using Slimecow.Core.Audio;
using Slimecow.Core.SettingsData;

namespace Slimecow.Core.UI
{
    // A slider with its value box (Mistress's design): a track, a fill (Pink Slime in Settings; the channel's colour in
    // the colour picker), a Phosphor knob with a lift bounce, and the value in a text box you can type in (Enter /
    // click away applies; invalid input reverts) or step with the mouse wheel while editing. Values are clamped and
    // rounded to the step. Numbers use a "." decimal point; "," is accepted.
    // [CHANGED] 2026-11-29: moved out of UISettingRows (the colour picker needs it too) with its apply / format / wheel
    // logic, so both share one behaviour.
    // [SOURCE] Our old KitInputs.Slider / SettingRows.SliderControl; Unity Slider.
    // [PERFORMANCE] Built once; nothing per frame. The owner is called on every drag step (as Unity's Slider does).

    /// <summary>A slider + value box. Build with <see cref="Add"/>; show outside changes with <see cref="SetValueWithoutNotify"/>.</summary>
    public sealed class UISlider
    {
        /// <summary>Height of the slider and its value box.</summary>
        public const float Height = UITextBox.Height;
        /// <summary>Width of the value box.</summary>
        public const float ValueWidth = 90f;
        private const float Spacing = 8f;
        private const float TrackHeight = 20f;
        private const float KnobWidth = 22f;
        private const float SlotArtCorner = 28f;  // the slot sprite's corner border, in art pixels
        private const float KnobArtCorner = 39f;  // the scroll handle sprite's corner border
        private const float DefaultWheelSteps = 100f; // wheel step = range / this, for decimals without a step

        /// <summary>The root (holds the slider and the value box side by side; fills its width in layouts).</summary>
        public RectTransform Root { get; private set; }
        /// <summary>The Unity slider.</summary>
        public Slider Slider { get; private set; }
        /// <summary>The value box.</summary>
        public InputField ValueBox { get; private set; }
        /// <summary>The fill image (e.g. to recolour it).</summary>
        public Image Fill { get; private set; }
        /// <summary>The current value (clamped, rounded to the step).</summary>
        public float Value { get; private set; }

        private float _min, _max, _step, _wheelStep;
        private bool _whole, _syncing;
        private string _format;
        private Action<float> _onChanged;

        /// <summary>
        /// Adds a slider from <paramref name="min"/> to <paramref name="max"/> (must be finite, max &gt; min) under
        /// <paramref name="parent"/>. <paramref name="step"/>: decimals round to it (0 = none); <paramref name="whole"/>:
        /// whole numbers. <paramref name="onChanged"/> gets each new value the player sets (not ones from
        /// <see cref="SetValueWithoutNotify"/>). Starts at <paramref name="min"/>. Not positioned. Never null.
        /// </summary>
        public static UISlider Add(Transform parent, float min, float max, float step, bool whole,
                                   Color trackColor, Color fillColor, Action<float> onChanged)
        {
            var s = new UISlider
            {
                _min = min, _max = max, _step = step, _whole = whole, _onChanged = onChanged,
                _format = whole || step >= 1f ? "0" : step >= 0.1f ? "0.0" : "0.00",
                _wheelStep = whole ? 1f : step > 0f ? step : (max - min) / DefaultWheelSteps,
            };
            s.Root = NewRect(parent, "Slider");
            var size = s.Root.gameObject.AddComponent<LayoutElement>();
            size.minHeight = size.preferredHeight = Height;
            size.flexibleWidth = 1f;
            var row = s.Root.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.spacing = Spacing;
            row.childAlignment = TextAnchor.MiddleLeft;
            row.childControlWidth = row.childControlHeight = true;
            row.childForceExpandWidth = row.childForceExpandHeight = false;

            s.Slider = s.BuildSlider(trackColor, fillColor);
            s.ValueBox = UITextBox.Add(s.Root, ValueWidth,
                                       whole ? InputField.ContentType.IntegerNumber : InputField.ContentType.DecimalNumber, centred: true);
            s.Slider.minValue = min;
            s.Slider.maxValue = max;
            s.Slider.wholeNumbers = whole;
            s.SetValueWithoutNotify(min);

            s.Slider.onValueChanged.AddListener(v => { if (!s._syncing) s.Apply(v); });
            s.ValueBox.onEndEdit.AddListener(text =>
            {
                if (TryParse(text, out float typed)) s.Apply(typed);
                s.ValueBox.text = s.Format(s.Value); // also reverts invalid input
            });
            UITextBox.AddWheelStep(s.ValueBox, steps => s.Apply(s.Value + steps * s._wheelStep));
            return s;
        }

        /// <summary>Shows <paramref name="value"/> (clamped, rounded) without calling the owner.</summary>
        public void SetValueWithoutNotify(float value)
        {
            Value = Clean(value);
            _syncing = true;
            Slider.value = Value;
            _syncing = false;
            if (!ValueBox.isFocused) ValueBox.text = Format(Value);
        }

        /// <summary>
        /// [CHANGED] 2026-12-03 (Mistress): the mouse wheel over <paramref name="area"/> (e.g. the slider's whole row)
        /// moves the slider one step per notch (whole numbers: 1; decimals: the step). The wheel is then the slider's
        /// there: a list around it doesn't scroll while the pointer is on that row. Ignored while the slider is greyed.
        /// <paramref name="area"/> needs a raycast target (a card does). Null-safe.
        /// </summary>
        // [PERFORMANCE] One scroll handler; per notch one value change (as a drag step). Nothing per frame.
        public void WheelOver(GameObject area)
        {
            if (area == null) return;
            var wheel = area.GetComponent<RowWheel>();
            if (wheel == null) wheel = area.AddComponent<RowWheel>();
            wheel.Owner = this;
        }

        private sealed class RowWheel : MonoBehaviour, IScrollHandler
        {
            internal UISlider Owner;

            public void OnScroll(PointerEventData data)
            {
                if (Owner == null || data.scrollDelta.y == 0f || !Owner.Slider.IsInteractable()) { PassOn(data); return; }
                Owner.Apply(Owner.Value + (data.scrollDelta.y > 0f ? 1 : -1) * Owner._wheelStep);
            }

            // Greyed: the wheel scrolls the list as usual.
            private void PassOn(PointerEventData data)
            {
                if (transform.parent != null)
                    ExecuteEvents.ExecuteHierarchy(transform.parent.gameObject, data, ExecuteEvents.scrollHandler);
            }
        }

        // A player's change: cleaned, shown, then passed on.
        private void Apply(float value)
        {
            SetValueWithoutNotify(value);
            try { _onChanged?.Invoke(Value); }
            catch (Exception e) { Main.Log.Error("UISlider: change handler failed: " + e); }
        }

        private float Clean(float v)
        {
            v = Mathf.Clamp(v, _min, _max);
            if (_whole) return Mathf.Round(v);
            return _step > 0f ? Mathf.Round(v / _step) * _step : v;
        }

        private string Format(float v) => v.ToString(_format, CultureInfo.InvariantCulture);

        private static bool TryParse(string text, out float value) =>
            float.TryParse((text ?? "").Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out value);

        private Slider BuildSlider(Color trackColor, Color fillColor)
        {
            var root = NewRect(Root, "Track Area");
            var size = root.gameObject.AddComponent<LayoutElement>();
            size.flexibleWidth = 1f;
            size.minHeight = size.preferredHeight = Height;
            var slider = root.gameObject.AddComponent<Slider>();

            float corners = SlotArtCorner / (TrackHeight / 2f);
            var track = UISpriteImage.Add(root, "Track", UISpriteLibrary.Slot, trackColor, corners);
            CentreBand(track.rectTransform, TrackHeight, 0f);

            // The fill area is inset like the knob's, so the fill ends under the knob's centre; the fill reaches back to
            // the track's start, so it always runs from there to the knob.
            float halfKnob = KnobWidth / 2f;
            var fillArea = NewRect(root, "Fill Area");
            CentreBand(fillArea, TrackHeight, halfKnob);
            Fill = UISpriteImage.Add(fillArea, "Fill", UISpriteLibrary.Slot, fillColor, corners);
            Fill.rectTransform.offsetMin = new Vector2(-halfKnob, 0f);
            Fill.rectTransform.offsetMax = Vector2.zero;

            var knobArea = NewRect(root, "Knob Area");
            UIStretch.Fill(knobArea, halfKnob, 0f, halfKnob, 0f);
            var knob = UISpriteImage.Add(knobArea, "Knob", UISpriteLibrary.ScrollHandle, Color.white, KnobArtCorner / halfKnob);
            knob.rectTransform.sizeDelta = new Vector2(KnobWidth, 0f);

            slider.fillRect = Fill.rectTransform;
            slider.handleRect = knob.rectTransform;
            slider.targetGraphic = knob;
            slider.direction = Slider.Direction.LeftToRight;
            UIColorShades.ApplyStates(slider, ColorPresetLibrary.Get(ColorPresetLibrary.PhosphorSlime));
            UIBounce.AddTo(knob.gameObject).Lift = true;
            SoundEffectTrigger.AddTo(knob.gameObject, press: SoundEffectLibrary.ButtonClick); // [CHANGED] 2026-12-03 (Mistress)
            return slider;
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
