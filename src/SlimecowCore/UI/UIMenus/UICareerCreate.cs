using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Slimecow.Core.Audio;
using Slimecow.Core.Foundation;
using Slimecow.Core.Lang;
using Slimecow.Core.SaveData;
using Slimecow.Core.SettingsData;

namespace Slimecow.Core.UI
{
    // [CHANGED] 2026-12-01: new (Mistress, Career slice 3b; docs/design.md → profile creation). The New Career Profile
    // window, opened from the Career Profiles menu: first name (required: Create stays greyed until it's filled), last
    // name (optional), profile name (empty = "First Last", shown greyed as a hint), Earth contact ("Casey"), and an icon
    // from the game's own save-slot set (its New Game window's icons; stored as "game:<id>"). Create makes the profile
    // and selects it (Mistress: no New Game yet), then closes.
    // [SOURCE] Mistress's design; NewGameUI.availIconIds (the game's icon set), LookupDirector.GetIcon; our UITextBox,
    //          UISlotCard shades, UICapsuleButton.
    // [PERFORMANCE] Built once per open; typing updates one hint text and one button state. Nothing per frame.

    /// <summary>The New Career Profile window. Open with <see cref="Open"/>.</summary>
    internal sealed class UICareerCreate
    {
        /// <summary>The window's layer id (one at a time).</summary>
        public const string LayerId = "CareerCreate";
        private static readonly Vector2 WindowSize = new Vector2(680f, 660f);
        private const float LabelWidth = 220f, BoxWidth = 380f, RowGap = 12f;
        private const int NameLimit = 32;
        private const float IconCell = 64f, IconPadding = 6f, IconGap = 8f;
        private const float CreateWidth = 200f;
        private const float HintAlpha = 0.4f; // [CHANGED] Mistress: the hint reads as a faded grey, not as typed text

        private readonly Action<CareerProfile> _created;
        private InputField _first, _last, _name, _contact;
        private TextMeshProUGUI _nameHint;
        private Button _create;
        private readonly List<Button> _iconCells = new List<Button>();
        private Identifiable.Id[] _icons = new Identifiable.Id[0];
        private int _icon;
        private Color _cellColor, _selectedColor;

        private UICareerCreate(Action<CareerProfile> created) { _created = created; }

        /// <summary>
        /// Opens the window on top. <paramref name="created"/> gets the new (already selected) profile.
        /// <paramref name="scaleFrom"/>: a game canvas.
        /// </summary>
        public static void Open(Canvas scaleFrom, Action<CareerProfile> created)
        {
            var window = new UICareerCreate(created);
            UILayerStack.OpenLayer(LayerId, window.Build, scaleFrom);
        }

        private bool Build(UIMenuLayer layer)
        {
            // A rebuild (language change) keeps what was typed and picked.
            // [CHANGED] 2026-12-03 (Mistress): a new profile starts as the next free "Rancher N"
            string first = _first != null ? _first.text : CareerLibrary.NextRancherName(), last = _last?.text, name = _name?.text, contact = _contact?.text ?? CareerProfile.DefaultContact;
            _iconCells.Clear();

            var window = UIWindow.Add(layer.Content, CoreUITexts.CareerCreateTitle.Value, WindowSize, layer.Close, footer: true);
            _cellColor = UIColorShades.Row(window.Color);
            _selectedColor = ColorPresetLibrary.Get(ColorPresetLibrary.PhosphorCore);

            var column = window.Content.gameObject.AddComponent<VerticalLayoutGroup>();
            column.spacing = RowGap;
            column.childControlWidth = column.childControlHeight = true;
            column.childForceExpandWidth = true;
            column.childForceExpandHeight = false;

            _name = Field(window.Content, CoreUITexts.CareerProfileName.Value, name); // [CHANGED] Mistress: on top
            _first = Field(window.Content, CoreUITexts.CareerFirstName.Value, first);
            _last = Field(window.Content, CoreUITexts.CareerLastName.Value, last);
            _contact = Field(window.Content, CoreUITexts.CareerContact.Value, contact);
            _nameHint = AddHint(_name);
            AddIcons(window.Content);
            AddFooter(window.Footer);

            _first.onValueChanged.AddListener(_ => Changed());
            _last.onValueChanged.AddListener(_ => Changed());
            _name.onValueChanged.AddListener(_ => Changed());
            Changed();

            UIBounce.AddIntroOnly(window.Root.gameObject);
            UIStagger.AddTo(window.Root.gameObject).Play();
            return true;
        }

        // ---- Fields -------------------------------------------------------------------------------------------------

        private static InputField Field(RectTransform parent, string label, string value)
        {
            var row = new GameObject("Row " + label, typeof(RectTransform));
            row.transform.SetParent(parent, false);
            var layout = row.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = RowGap;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;

            var text = UILabel.Add(row.transform, label, UIStyle.BodySize, UILabel.TextOnDark);
            var size = text.gameObject.AddComponent<LayoutElement>();
            size.minWidth = size.preferredWidth = LabelWidth;
            size.minHeight = size.preferredHeight = UITextBox.Height;

            var field = UITextBox.Add(row.transform, BoxWidth, InputField.ContentType.Standard, centred: false);
            field.characterLimit = NameLimit;
            if (!string.IsNullOrEmpty(value)) field.text = value;
            return field;
        }

        // The profile name's hint: the default name, greyed, while the box is empty.
        private static TextMeshProUGUI AddHint(InputField field)
        {
            var area = field.transform.Find("Text Area") as RectTransform ?? (RectTransform)field.transform;
            var faded = UILabel.TextOnLight;
            faded.a = HintAlpha;
            var hint = UILabel.Add(area, "", UIStyle.BodySize, faded);
            UIStretch.Fill(hint.rectTransform);
            hint.transform.SetAsFirstSibling(); // under the typed text
            return hint;
        }

        private void Changed()
        {
            string def = CareerProfile.DefaultName(_first.text, _last.text);
            _nameHint.text = def;
            _nameHint.gameObject.SetActive(string.IsNullOrEmpty(_name.text));
            _create.interactable = !string.IsNullOrEmpty(_first.text?.Trim()); // greyed until there's a first name (Mistress)
        }

        // ---- Icons: the game's save-slot set ------------------------------------------------------------------------

        private void AddIcons(RectTransform parent)
        {
            UILabel.Add(parent, CoreUITexts.CareerIcon.Value, UIStyle.BodySize, UILabel.TextOnDark)
                .gameObject.AddComponent<LayoutElement>().minHeight = UITextBox.Height;

            var grid = new GameObject("Icons", typeof(RectTransform));
            grid.transform.SetParent(parent, false);
            var layout = grid.AddComponent<GridLayoutGroup>();
            layout.cellSize = new Vector2(IconCell, IconCell);
            layout.spacing = new Vector2(IconGap, IconGap);
            layout.childAlignment = TextAnchor.UpperLeft;

            _icons = GameIcons();
            var lookup = SRSingleton<GameContext>.Instance?.LookupDirector;
            for (int i = 0; i < _icons.Length; i++)
            {
                int index = i;
                var cell = UISpriteImage.Add(grid.transform, "Icon " + _icons[i], UISpriteLibrary.Slot, Color.white, UIStyle.CornersSmall);
                var button = cell.gameObject.AddComponent<Button>();
                button.targetGraphic = cell;
                button.onClick.AddListener(() => PickIcon(index));
                SoundEffectTrigger.ClickSound(button); // [CHANGED] 2026-12-03: click sound (mouse or key)
                UIBounce.AddTo(cell.gameObject);
                var image = new GameObject("Image", typeof(RectTransform)).AddComponent<Image>();
                image.transform.SetParent(cell.transform, false);
                UIStretch.Fill(image.rectTransform, IconPadding, IconPadding, IconPadding, IconPadding);
                image.sprite = lookup != null ? lookup.GetIcon(_icons[i]) : null;
                image.preserveAspect = true;
                image.raycastTarget = false;
                _iconCells.Add(button);
            }
            PickIcon(Mathf.Clamp(_icon, 0, Math.Max(0, _icons.Length - 1)));
            if (_icons.Length == 0) Main.Log.Warn("UICareerCreate: the game's save icons weren't found; the profile gets the placeholder.");
        }

        // The icons the game's New Game window offers (its prefab on the main menu). Empty if not found.
        private static Identifiable.Id[] GameIcons()
        {
            var menu = VanillaMainMenu.Menu();
            var newGame = menu != null && menu.newGameUI != null ? menu.newGameUI.GetComponent<NewGameUI>() : null;
            return newGame != null && newGame.availIconIds != null ? newGame.availIconIds : new Identifiable.Id[0];
        }

        private void PickIcon(int index)
        {
            if (index < 0 || index >= _iconCells.Count) return;
            _icon = index;
            for (int i = 0; i < _iconCells.Count; i++)
                UIColorShades.ApplyStates(_iconCells[i], i == index ? _selectedColor : _cellColor);
        }

        // ---- Footer: Create -----------------------------------------------------------------------------------------

        private void AddFooter(RectTransform footer)
        {
            var pink = ColorPresetLibrary.Get(ColorPresetLibrary.PinkSlime);
            _create = UICapsuleButton.Add(footer, CoreUITexts.CareerCreate.Value, pink, new Vector2(CreateWidth, 0f), Create);
            var rect = (RectTransform)_create.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
        }

        private void Create()
        {
            string icon = _icon < _icons.Length ? UICareerButton.GameIconPrefix + _icons[_icon] : null;
            var profile = CareerLibrary.Create(_first.text, _last.text, _contact.text, _name.text, icon);
            if (profile == null) return; // no first name (the button is greyed then)
            CareerLibrary.Select(profile);
            UILayerStack.Close(UILayerStack.Find(LayerId));
            try { _created?.Invoke(profile); }
            catch (Exception e) { Main.Log.Error("UICareerCreate: the created handler failed: " + e); }
        }
    }
}
