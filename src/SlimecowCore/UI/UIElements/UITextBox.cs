using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Slimecow.Core.Foundation;

namespace Slimecow.Core.UI
{
    // A text box: a white rounded box, black text, lifting on hover. The box is the game's SRInputField (legacy Text)
    // because the game's input module deselects any mouse-selected object without a legacy InputField, so a
    // TMP_InputField never gets focus (CLAUDE.md). Mistress's pattern (2026-11-27): a TMP label in our font shows the
    // text on top while not editing; while selected the legacy text (caret, selection) shows. Bonus: the Steam
    // on-screen keyboard on gamepad.
    // [CHANGED] 2026-11-29: moved out of UISettingRows (the colour picker needs it too), with the wheel stepping.
    // [SOURCE] Our old KitInputs.TextField (SRInputField + legacy Text); InputField / ISelectHandler (Unity UI).
    // [PERFORMANCE] Built once; switches on select / deselect events only; the label follows onValueChanged. The
    //               wheel only acts on wheel events over the box.

    /// <summary>Text boxes.</summary>
    public static class UITextBox
    {
        /// <summary>Text box height (Mistress: 40, like the other small controls).</summary>
        public const float Height = 40f;
        /// <summary>[CHANGED] 2026-12-02 (Mistress): hover growth of every text box (1.05 made wide boxes overlap).</summary>
        public const float HoverScale = 1.02f;
        private const float TextInset = 8f;                 // text from the box's sides
        private const string BuiltinFontName = "Arial.ttf"; // Unity's built-in legacy font

        private static Font _legacyFont;

        /// <summary>
        /// Adds a text box under <paramref name="parent"/>, <paramref name="width"/> × <see cref="Height"/> (also its
        /// layout size), taking <paramref name="content"/> (numbers, text, ...), text centred or left. Not positioned.
        /// [CHANGED] 2026-12-02 (Mistress: the Trip Name bigger): <paramref name="height"/> / <paramref name="textSize"/>
        /// (0 = <see cref="Height"/> / UIStyle.BodySize). Never null.
        /// </summary>
        public static InputField Add(Transform parent, float width, InputField.ContentType content, bool centred,
                                     float height = 0f, float textSize = 0f)
        {
            if (height <= 0f) height = Height;
            if (textSize <= 0f) textSize = UIStyle.BodySize;
            var box = UISpriteImage.Add(parent, "Text Box", UISpriteLibrary.Slot, Color.white, UIStyle.CornersSmall);
            box.rectTransform.sizeDelta = new Vector2(width, height);
            var size = box.gameObject.AddComponent<LayoutElement>();
            size.minWidth = size.preferredWidth = width;
            size.minHeight = size.preferredHeight = height;

            var area = NewRect(box.transform, "Text Area");
            UIStretch.Fill(area, TextInset, 0f, TextInset, 0f);
            area.gameObject.AddComponent<RectMask2D>();
            var text = NewRect(area, "Text").gameObject.AddComponent<Text>();
            UIStretch.Fill(text.rectTransform);
            text.font = LegacyFont();
            text.fontSize = Mathf.RoundToInt(textSize);
            text.alignment = centred ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
            text.supportRichText = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            var label = UILabel.Add(area, "", textSize, UILabel.TextOnLight,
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
            var bounce = UIBounce.AddTo(box.gameObject);
            bounce.Lift = true;
            bounce.HoverScale = HoverScale; // [CHANGED] 2026-12-02 (Mistress: all text boxes): wide boxes grew too much at 1.05
            return field;
        }

        /// <summary>
        /// While <paramref name="field"/> is being edited, the mouse wheel calls <paramref name="onStep"/> with +1 / -1;
        /// otherwise the wheel goes on to the scroll list behind.
        /// </summary>
        public static void AddWheelStep(InputField field, Action<int> onStep)
        {
            if (field == null) return;
            var wheel = field.gameObject.AddComponent<WheelStep>();
            wheel.Field = field;
            wheel.OnStep = onStep;
        }

        // The legacy font: our UI font's source font when the game ships it, else Unity's built-in Arial. Found once.
        private static Font LegacyFont()
        {
            if (_legacyFont != null) return _legacyFont;
            var tmp = VanillaFonts.Ui;
            _legacyFont = tmp != null ? tmp.sourceFontFile : null;
            if (_legacyFont == null)
            {
                _legacyFont = Resources.GetBuiltinResource<Font>(BuiltinFontName);
                Main.Log.Debug("UITextBox: text boxes use the built-in font (no source font in the UI font).");
            }
            return _legacyFont;
        }

        private static RectTransform NewRect(Transform parent, string name)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            return rect;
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

        // [SOURCE] Unity IScrollHandler; forwarding like a ScrollRect inside a ScrollRect (general practice).
        private sealed class WheelStep : MonoBehaviour, IScrollHandler
        {
            internal InputField Field;
            internal Action<int> OnStep;

            public void OnScroll(PointerEventData data)
            {
                if (Field != null && Field.isFocused && data.scrollDelta.y != 0f)
                {
                    try { OnStep?.Invoke(data.scrollDelta.y > 0f ? 1 : -1); }
                    catch (Exception e) { Main.Log.Error("UITextBox: wheel step failed: " + e); }
                    return;
                }
                if (transform.parent != null)
                    ExecuteEvents.ExecuteHierarchy(transform.parent.gameObject, data, ExecuteEvents.scrollHandler);
            }
        }
    }
}
