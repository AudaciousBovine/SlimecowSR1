using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SlimecowCore
{
    // Builds the Settings window's rows (Mistress, 2026-11-27): a section header, and one slot card per setting with
    // its label on the left and its control in a fixed column on the right (every control lines up). Each control and
    // its setting stay in sync both ways (live apply); every subscription is undone in Teardown when the window closes.
    // Controls come back one type at a time (slice 2): Bool done; other types show their label only for now. A stored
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

            switch (setting)
            {
                case BoolSetting b: size.minHeight = CheckboxSize; Checkbox(column, b); break;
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

        private static RectTransform NewRect(Transform parent, string name)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            return rect;
        }
    }
}
