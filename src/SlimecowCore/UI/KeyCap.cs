using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SlimecowCore.UI
{
    // [CHANGED] Keyboard key display for the UI kit: the bundled keycap sprite (9-sliced) in fixed widths 1× / 2× / 3×,
    // with the label shrinking to fit (Mistress's choice: fixed sizes, no odd key widths). Optionally clickable.
    // [SOURCE] Keycap sprite = the game's ammo_key (hotbar slot keys), bundled as UI_Keycap.png.
    //          TextMeshPro auto-size fits the label; Unity Button for the clickable variant.
    // [PERFORMANCE] Layout and text fitting only when created or relabelled. Nothing per frame.

    /// <summary>A keycap showing a key name. Create with <see cref="Create"/>.</summary>
    public sealed class KeyCap : MonoBehaviour
    {
        public const string DefaultFont = "OpenSans SDF";
        private const float SourceWidth = 58f;   // UI_Keycap.png size: width of one 1× key relative to its height
        private const float SourceHeight = 67f;
        private const float LipFraction = 6f / 67f; // bottom lip of the sprite; text sits above it
        private const float MaxFontFraction = 0.5f;  // largest label = half the key height
        private const float MinFontSize = 8f;
        private const float SidePadding = 6f;
        // [CHANGED] Vanilla button colours (read from the game's close button, 2026-11-21): ColorTint transition,
        // multiplied with the image tint. Hover / selected #C8C8C8, pressed #B0B0B0, disabled #808080, fade 0.1 s.
        public static readonly Color VanillaHover = new Color32(0xC8, 0xC8, 0xC8, 0xFF);    // 78.4 %
        public static readonly Color VanillaPressed = new Color32(0xB0, 0xB0, 0xB0, 0xFF);  // 69 %
        public static readonly Color VanillaDisabled = new Color32(0x80, 0x80, 0x80, 0xFF); // 50 %
        public const float VanillaFadeSeconds = 0.1f;

        private Image _image;
        private TMP_Text _text;
        private RectTransform _rect;
        private float _height;

        /// <summary>The key's current label.</summary>
        public string Label => _text != null ? _text.text : "";

        /// <summary>
        /// Creates a keycap under <paramref name="parent"/>.
        /// </summary>
        /// <param name="label">Key name, e.g. "Esc", "Shift", "Space".</param>
        /// <param name="height">Key height in canvas pixels; width follows from the size class.</param>
        /// <param name="tint">Keycap colour (the sprite is white, so this is the final colour).</param>
        /// <param name="textColor">Label colour.</param>
        /// <param name="widthUnits">1, 2 or 3; 0 = pick from the label (<see cref="SizeFor"/>).</param>
        public static KeyCap Create(Transform parent, string label, float height, Color tint, Color textColor, int widthUnits = 0)
        {
            var go = new GameObject("KeyCap " + label, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var cap = go.AddComponent<KeyCap>();
            cap._rect = (RectTransform)go.transform;
            cap._height = height;

            cap._image = go.AddComponent<Image>();
            cap._image.sprite = UiSprites.Get(UiSprites.Keycap);
            cap._image.type = Image.Type.Sliced;
            cap._image.color = tint;

            cap._text = CreateText(go.transform, height, textColor);
            cap.SetLabel(label, widthUnits);
            return cap;
        }

        /// <summary>Changes the label (and size class, unless one is given).</summary>
        public void SetLabel(string label, int widthUnits = 0)
        {
            int units = widthUnits > 0 ? Mathf.Clamp(widthUnits, 1, 3) : SizeFor(label);
            float unitWidth = _height * SourceWidth / SourceHeight;
            _rect.sizeDelta = new Vector2(unitWidth * units, _height);
            _text.text = label;
            gameObject.name = "KeyCap " + label;
        }

        /// <summary>Changes the keycap colour.</summary>
        public void SetTint(Color tint)
        {
            if (_image != null) _image.color = tint;
        }

        /// <summary>Makes the keycap clickable (colour tint on hover / press) and returns the button.</summary>
        public Button MakeClickable(Action onClick)
        {
            var button = gameObject.GetComponent<Button>() ?? gameObject.AddComponent<Button>();
            button.targetGraphic = _image;

            // [CHANGED] Vanilla hover / press darkening (exact values above). Multiplies with the keycap tint.
            button.transition = Selectable.Transition.ColorTint;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = VanillaHover;
            colors.selectedColor = VanillaHover;
            colors.pressedColor = VanillaPressed;
            colors.disabledColor = VanillaDisabled;
            colors.colorMultiplier = 1f;
            colors.fadeDuration = VanillaFadeSeconds;
            button.colors = colors;
            button.onClick = new Button.ButtonClickedEvent();
            if (onClick != null) button.onClick.AddListener(() => onClick());
            return button;
        }

        /// <summary>Size class for a label: known wide keys first, then by length (1–3 chars → 1×, 4–6 → 2×, else 3×).</summary>
        public static int SizeFor(string label)
        {
            if (string.IsNullOrEmpty(label)) return 1;
            switch (label.ToLowerInvariant())
            {
                case "space": return 3;
                case "shift": case "ctrl": case "enter": case "backspace": case "alt": case "caps": return 2;
            }
            return label.Length <= 3 ? 1 : label.Length <= 6 ? 2 : 3;
        }

        private static TMP_Text CreateText(Transform parent, float height, Color color)
        {
            var go = new GameObject("Label", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(SidePadding, height * LipFraction); // keep the label on the key face
            rect.offsetMax = new Vector2(-SidePadding, 0f);

            var text = go.AddComponent<TextMeshProUGUI>();
            var font = GameFonts.Get(DefaultFont);
            if (font != null) text.font = font;
            text.color = color;
            text.alignment = TextAlignmentOptions.Center;
            text.fontStyle = FontStyles.Bold;
            text.enableWordWrapping = false;
            text.enableAutoSizing = true;
            text.fontSizeMin = MinFontSize;
            text.fontSizeMax = height * MaxFontFraction;
            text.raycastTarget = false;
            return text;
        }
    }
}
