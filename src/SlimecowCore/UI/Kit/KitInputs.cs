using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SlimecowCore.UI.Kit
{
    // [CHANGED] Input controls for the UI kit: checkbox, slider, dropdown, text field. Built from bundled sprites
    // (checkbox = Slot, slider track = ScrollTrack sideways, slider knob = ScrollHandle, dropdown = blue Capsule with
    // a Panel popup, text field = white Slot) and UiStyle values.
    // [SOURCE] Standard Unity UI (Toggle, Slider) and TextMeshPro (TMP_Dropdown, TMP_InputField), wired the way Unity's
    //          own "Create UI" menu builds them (template / viewport / content / item for dropdowns).
    // [PERFORMANCE] Built once per page; no per-frame scripts (Unity's controls handle input and transitions).

    /// <summary>Factory for kit input controls. Callers set values and add listeners.</summary>
    public static class KitInputs
    {
        private const float DropdownItemHeight = 40f;
        private const float DropdownListHeight = 220f;
        private const float ArrowSize = 20f;
        private const float DropdownInset = 8f; // list inset inside the popup frame
        private const float DropdownItemTextInset = 14f; // [CHANGED] item text padding (no tick any more)
        private const float CapsuleTextLift = 3f; // text sits on the capsule face, above its lip

        // ---- Checkbox --------------------------------------------------------------------------------------------

        /// <summary>A checkbox (white rounded box, tick when on).</summary>
        public static Toggle Checkbox(Transform parent)
        {
            var box = Kit.Picture(parent, "Checkbox", UiSprites.Slot, UiStyle.MenuWhite, UiStyle.CornersSmall * 2f);
            Kit.Layout(box, UiStyle.CheckboxSize, UiStyle.CheckboxSize);
            var toggle = box.gameObject.AddComponent<Toggle>();
            toggle.targetGraphic = box;
            UiStyle.ApplyVanillaTransition(toggle);

            var tick = Kit.Picture(box.transform, "Tick", UiSprites.Checkmark, Color.white); // own colours
            // [CHANGED] Bigger than the box so it overflows a little (Mistress's design), nudged up-right like a hand tick.
            var tr = tick.rectTransform;
            tr.anchorMin = tr.anchorMax = tr.pivot = new Vector2(0.5f, 0.5f);
            tr.sizeDelta = Vector2.one * UiStyle.CheckboxSize * UiStyle.CheckmarkScale;
            tr.anchoredPosition = UiStyle.CheckmarkOffset;
            tick.raycastTarget = false;
            toggle.graphic = tick;
            return toggle;
        }

        // ---- Slider ----------------------------------------------------------------------------------------------

        /// <summary>A horizontal slider: grey track, white fill, white pill knob.</summary>
        public static Slider Slider(Transform parent, float width = UiStyle.ControlWidth)
        {
            var root = Kit.NewRect(parent, "Slider");
            Kit.Layout(root, width, UiStyle.RowHeight);
            var slider = root.gameObject.AddComponent<Slider>();

            var track = Kit.Picture(root, "Track", UiSprites.ScrollTrack, UiStyle.SliderTrack, UiStyle.CornersCapsule);
            CentreBand(track.rectTransform, UiStyle.SliderTrackHeight, 0f);

            // [CHANGED] Fill area inset like the handle area, so the fill's end follows the handle centre; the fill
            // reaches back to the track start (left offset), so it always runs track start → under the handle.
            float halfHandle = UiStyle.SliderHandleWidth / 2f;
            var fillArea = Kit.NewRect(root, "Fill Area");
            CentreBand(fillArea, UiStyle.SliderTrackHeight, halfHandle);
            // [CHANGED] White Slot sprite: tints multiply with the sprite, and the shaded ScrollTrack made the pink dark.
            var fill = Kit.Picture(fillArea, "Fill", UiSprites.Slot, UiStyle.SliderFill, UiStyle.CornersSliderFill);
            fill.rectTransform.offsetMin = new Vector2(-halfHandle, 0f);
            fill.rectTransform.offsetMax = Vector2.zero;

            var handleArea = Kit.NewRect(root, "Handle Area");
            Kit.Fill(handleArea, UiStyle.SliderHandleWidth / 2f, 0f, UiStyle.SliderHandleWidth / 2f, 0f);
            var handle = Kit.Picture(handleArea, "Handle", UiSprites.ScrollHandle, UiStyle.MenuWhite, UiStyle.CornersCapsule);
            handle.rectTransform.sizeDelta = new Vector2(UiStyle.SliderHandleWidth, 0f);

            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
            UiStyle.ApplyVanillaTransition(slider);
            return slider;
        }

        // ---- Dropdown --------------------------------------------------------------------------------------------

        /// <summary>A dropdown (blue capsule, white text, arrow) with a light-blue popup list.</summary>
        public static TMP_Dropdown Dropdown(Transform parent, IList<string> options, float width = UiStyle.ControlWidth)
        {
            var image = Kit.Picture(parent, "Dropdown", UiSprites.Capsule, UiStyle.DropdownBlue, UiStyle.CornersCapsule);
            Kit.Layout(image, width, UiStyle.RowHeight);
            var dropdown = image.gameObject.AddComponent<TMP_Dropdown>();
            dropdown.targetGraphic = image;
            UiStyle.ApplyVanillaTransition(dropdown);

            // [CHANGED] True middle alignment (midline sat capitals high) and a smaller lift for the capsule lip.
            var caption = Kit.Label(image.transform, "", UiStyle.BodySize, UiStyle.TextLight, TextAlignmentOptions.Left);
            Kit.Fill(caption.rectTransform, 20f, CapsuleTextLift, 20f + ArrowSize + 8f, 0f);
            dropdown.captionText = caption;

            var arrow = Kit.Picture(image.transform, "Arrow", UiSprites.DropdownArrow, UiStyle.TextLight);
            var ar = arrow.rectTransform;
            ar.anchorMin = ar.anchorMax = new Vector2(1f, 0.5f);
            ar.pivot = new Vector2(1f, 0.5f);
            ar.sizeDelta = new Vector2(ArrowSize, ArrowSize);
            ar.anchoredPosition = new Vector2(-18f, 3f);

            BuildDropdownTemplate(dropdown, image.transform);
            dropdown.ClearOptions();
            dropdown.AddOptions(new List<string>(options));
            return dropdown;
        }

        /// <summary>
        /// [CHANGED] Gives an existing dropdown (e.g. one of the game's) the kit's popup list: builds it under the
        /// dropdown and makes it the dropdown's template + item text. Returns the new template (the caller keeps the old
        /// one to restore). The caption is left as it is.
        /// </summary>
        public static GameObject AttachKitList(TMP_Dropdown dropdown)
        {
            BuildDropdownTemplate(dropdown, dropdown.transform);
            return dropdown.template.gameObject;
        }

        // Popup: Template (panel + ScrollRect) > Viewport (mask) > Content > Item (Toggle: background, tick, label).
        private static void BuildDropdownTemplate(TMP_Dropdown dropdown, Transform parent)
        {
            // [CHANGED] Frame = UI_Panel with small corners; the list is clipped by a rounded mask of the same shape.
            var template = Kit.Picture(parent, "Template", UiSprites.Panel, UiStyle.PanelBlue, UiStyle.CornersSmall).rectTransform;
            template.anchorMin = new Vector2(0f, 0f);
            template.anchorMax = new Vector2(1f, 0f);
            template.pivot = new Vector2(0.5f, 1f);
            template.sizeDelta = new Vector2(0f, DropdownListHeight);
            template.anchoredPosition = new Vector2(0f, -4f);
            var scroll = template.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30f;

            var viewportImage = Kit.Picture(template, "Viewport", UiSprites.Panel, Color.white, UiStyle.CornersSmall);
            var viewport = viewportImage.rectTransform;
            Kit.Fill(viewport, DropdownInset, DropdownInset, DropdownInset, DropdownInset);
            viewport.gameObject.AddComponent<Mask>().showMaskGraphic = false; // rounded clip, not a rectangle

            var content = Kit.NewRect(viewport, "Content");
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = new Vector2(0f, DropdownItemHeight);

            var item = Kit.NewRect(content, "Item");
            item.anchorMin = new Vector2(0f, 0.5f);
            item.anchorMax = new Vector2(1f, 0.5f);
            item.sizeDelta = new Vector2(0f, DropdownItemHeight);
            var itemToggle = item.gameObject.AddComponent<Toggle>();

            var itemBack = Kit.Picture(item, "Item Background", UiSprites.Slot, UiStyle.MenuWhite, UiStyle.CornersSmall);
            Kit.Fill(itemBack.rectTransform, 0f, 2f, 0f, 2f);
            itemToggle.targetGraphic = itemBack;
            UiStyle.ApplyVanillaTransition(itemToggle);

            // [CHANGED] Selected item = pink background instead of a tick (Mistress), so the text needs no left gap.
            var itemSelected = Kit.Picture(item, "Item Selected", UiSprites.Slot, UiStyle.Pink, UiStyle.CornersSmall);
            Kit.Fill(itemSelected.rectTransform, 0f, 2f, 0f, 2f);
            itemToggle.graphic = itemSelected;

            var itemLabel = Kit.Label(item, "", UiStyle.BodySize, UiStyle.TextDark, TextAlignmentOptions.Left);
            Kit.Fill(itemLabel.rectTransform, DropdownItemTextInset, 0f, DropdownItemTextInset, 0f);

            scroll.viewport = viewport;
            scroll.content = content;
            dropdown.template = template;
            dropdown.itemText = itemLabel;
            template.gameObject.SetActive(false); // TMP_Dropdown shows clones of it
            KitDropdownPlacer.AddTo(dropdown); // [CHANGED] unclipped list, opens up when there's no room below
        }

        // ---- Text field ------------------------------------------------------------------------------------------

        /// <summary>A single-line text field (white rounded box, dark text).</summary>
        // [CHANGED] Text fields use the game's SRInputField with legacy Text (Mistress's choice) instead of
        // TMP_InputField: the game's input module (SRStandaloneInputModule.UpdateModule) deselects any mouse-selected
        // object that isn't an InputField, so TMP fields could never take focus. SRInputField also opens the Steam
        // on-screen keyboard on gamepad submit, titled with the translated descKey.
        // [SOURCE] SRStandaloneInputModule / SRInputField decompiles; vanilla New Game name box (UI dump).
        // [PERFORMANCE] Built once per page; the font is read once from the New Game prefab and cached.

        /// <summary>
        /// A single-line text field (white rounded box) like the game's own text boxes.
        /// </summary>
        /// <param name="descKey">"ui" bundle key for the Steam on-screen keyboard's title (gamepad). May be null.</param>
        public static InputField TextField(Transform parent, string descKey = null, float width = UiStyle.ControlWidth)
        {
            var box = Kit.Picture(parent, "TextField", UiSprites.Slot, UiStyle.MenuWhite, UiStyle.CornersSmall);
            Kit.Layout(box, width, UiStyle.RowHeight);

            var area = Kit.NewRect(box.transform, "Text Area");
            Kit.Fill(area, 14f, 6f, 14f, 6f);
            area.gameObject.AddComponent<RectMask2D>();

            var textRect = Kit.NewRect(area, "Text");
            Kit.Fill(textRect, 0f, 0f, 0f, 0f);
            var text = textRect.gameObject.AddComponent<Text>();
            text.font = LegacyFont();
            text.fontSize = Mathf.RoundToInt(UiStyle.BodySize);
            text.color = UiStyle.TextDark;
            text.alignment = TextAnchor.MiddleLeft;
            text.supportRichText = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;

            // Inactive while wiring, so the field initialises with its references in place.
            box.gameObject.SetActive(false);
            var field = box.gameObject.AddComponent<SRInputField>();
            field.textComponent = text;
            field.lineType = InputField.LineType.SingleLine;
            field.caretColor = UiStyle.TextDark;
            field.descKey = descKey ?? "";
            field.targetGraphic = box;
            UiStyle.ApplyVanillaTransition(field);
            box.gameObject.SetActive(true);
            return field;
        }

        private static Font _legacyFont;

        // The game's text-box font: read from the vanilla New Game name box (legacy Text), else Unity's built-in Arial.
        private static Font LegacyFont()
        {
            if (_legacyFont != null) return _legacyFont;
            var vanilla = UiTemplates.NewGame(UiTemplates.InputField + "/" + UiTemplates.InputFieldText);
            var vanillaText = vanilla != null ? vanilla.GetComponent<Text>() : null;
            _legacyFont = vanillaText != null ? vanillaText.font : null;
            if (_legacyFont == null)
            {
                Main.Log.Warn("KitInputs: vanilla text-box font not found, using Arial.");
                _legacyFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
            }
            else Main.Log.Debug("KitInputs: text-box font " + _legacyFont.name);
            return _legacyFont;
        }

        // ---- Helpers ---------------------------------------------------------------------------------------------

        // A horizontal band of fixed height, centred vertically, full width with side insets.
        private static void CentreBand(RectTransform rect, float height, float inset)
        {
            rect.anchorMin = new Vector2(0f, 0.5f);
            rect.anchorMax = new Vector2(1f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = new Vector2(inset, -height / 2f);
            rect.offsetMax = new Vector2(-inset, height / 2f);
        }

        /// <summary>
        /// [CHANGED] Mouse wheel over a text field that is being edited calls <c>onStep(+1 / -1)</c> (wheel up / down)
        /// (Mistress: numeric value boxes). When the field isn't being edited the wheel passes on to the parent, so the
        /// page still scrolls.
        /// [SOURCE] Unity EventSystems IScrollHandler; forwarding like ScrollRect-in-ScrollRect setups (general practice).
        /// [PERFORMANCE] Event-driven: runs only on wheel events over the field. No per-frame work.
        /// </summary>
        public sealed class WheelStep : MonoBehaviour, UnityEngine.EventSystems.IScrollHandler
        {
            private InputField _field;
            private System.Action<int> _onStep;

            /// <summary>Adds wheel stepping to <paramref name="field"/>.</summary>
            public static void Add(InputField field, System.Action<int> onStep)
            {
                var wheel = field.gameObject.AddComponent<WheelStep>();
                wheel._field = field;
                wheel._onStep = onStep;
            }

            public void OnScroll(UnityEngine.EventSystems.PointerEventData data)
            {
                if (_field != null && _field.isFocused && data.scrollDelta.y != 0f)
                {
                    try { _onStep?.Invoke(data.scrollDelta.y > 0f ? 1 : -1); }
                    catch (System.Exception e) { Main.Log.Error("WheelStep: step failed: " + e); }
                    return;
                }
                // Not editing: let the scroll list behind handle the wheel.
                if (transform.parent != null)
                    UnityEngine.EventSystems.ExecuteEvents.ExecuteHierarchy(transform.parent.gameObject, data,
                        UnityEngine.EventSystems.ExecuteEvents.scrollHandler);
            }
        }
    }
}
