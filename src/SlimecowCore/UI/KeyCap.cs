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

    /// <summary>[CHANGED] Keycap size presets; heights and font sizes are constants in UiStyle.</summary>
    public enum KeyCapSize
    {
        /// <summary>UiStyle.KeycapHeight / KeycapFontSize (window close keys, standalone keys).</summary>
        Normal,
        /// <summary>UiStyle.KeycapSmallHeight / KeycapSmallFontSize (keys inside buttons).</summary>
        Small
    }

    /// <summary>A keycap showing a key name. Create with <see cref="Create"/>.</summary>
    public sealed class KeyCap : MonoBehaviour
    {
        public const string DefaultFont = Kit.UiStyle.FontName;
        private const float SourceWidth = 58f;   // UI_Keycap.png size: width of one 1× key relative to its height
        private const float SourceHeight = 67f;
        private const float LipFraction = 6f / 67f; // bottom lip of the sprite; text sits above it
        private const float SidePadding = 6f;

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
        /// <param name="size">Normal or Small: fixed height and font size (UiStyle); width follows from the size class.</param>
        /// <param name="tint">Keycap colour (the sprite is white, so this is the final colour).</param>
        /// <param name="textColor">Label colour.</param>
        /// <param name="widthUnits">1, 2 or 3; 0 = pick from the label (<see cref="SizeFor"/>).</param>
        public static KeyCap Create(Transform parent, string label, KeyCapSize size, Color tint, Color textColor, int widthUnits = 0)
        {
            bool small = size == KeyCapSize.Small;
            float height = small ? Kit.UiStyle.KeycapSmallHeight : Kit.UiStyle.KeycapHeight;
            float fontSize = small ? Kit.UiStyle.KeycapSmallFontSize : Kit.UiStyle.KeycapFontSize;

            var go = new GameObject("KeyCap " + label, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var cap = go.AddComponent<KeyCap>();
            cap._rect = (RectTransform)go.transform;
            cap._height = height;

            cap._image = go.AddComponent<Image>();
            cap._image.sprite = UiSprites.Get(UiSprites.Keycap);
            cap._image.type = Image.Type.Sliced;
            cap._image.pixelsPerUnitMultiplier = Kit.UiStyle.CornersKeycap; // [CHANGED] rounded square, not a circle
            cap._image.color = tint;

            cap._text = CreateText(go.transform, height, fontSize, textColor);
            cap.SetLabel(label, widthUnits);
            return cap;
        }

        // ---- Close key (shared by every Slimecow window) ------------------------------------------------------------
        // [CHANGED] One helper so all windows show the same Esc key in the same spot (Mistress). Esc keycap instead of
        // the game's × (Mistress's design): shows the key that closes the window; clickable.
        // [SOURCE] Position read from the game's Options prefab CloseButton (numbers only), else a corner offset.
        private const string CloseKeyLabel = "Esc";
        private static readonly Vector2 CloseKeyFallbackPosition = new Vector2(-10f, -10f);

        // [CHANGED] Device close key: the Slimepedia tabs' colours (normal orange, hover green, pressed dark green).
        private static readonly Kit.SlimeColors DeviceKey = new Kit.SlimeColors(Kit.UiStyle.FrameOrange,
            Kit.UiStyle.FrameHover, Kit.UiStyle.FramePressed, Kit.ColorStates.Darken(Kit.UiStyle.FrameOrange, Kit.ColorStates.DisabledDarken));

        /// <summary>
        /// Adds the Esc close key to a window frame's top-right corner; clicking it calls onClose.
        /// [CHANGED] <paramref name="offset"/> nudges it, e.g. inwards for frame art with a transparent margin.
        /// [CHANGED] System windows: Boom with cracks on hover. <paramref name="device"/>: the device look instead
        /// (Slimepedia: orange, green hover, dark green pressed, like its tabs; no cracks).
        /// </summary>
        public static KeyCap CloseKey(RectTransform frame, Action onClose, Vector2 offset = default, bool device = false)
        {
            var key = Create(frame, CloseKeyLabel, KeyCapSize.Normal, Color.white,
                             device ? Kit.UiStyle.DeviceText : Kit.UiStyle.TextLight);
            var button = key.MakeClickable(onClose);
            if (device) Kit.UiStyle.ApplySlimeTransition(button, DeviceKey);
            else
            {
                Kit.UiStyle.ApplySlimeTransition(button, Kit.SlimeColors.Boom); // Mistress: closing is a danger action
                Kit.KitCracks.AddTo(key._image, onHover: true);
            }
            var rect = (RectTransform)key.transform;

            // [CHANGED] System windows: inside the window's top-right corner, in the title strip (Mistress), not over
            // the frame's corner as vanilla's close button sits. The device keeps the vanilla spot (+ its offset).
            if (!device)
            {
                rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
                rect.anchoredPosition = new Vector2(-Kit.UiStyle.CloseKeyInset, -Kit.UiStyle.CloseKeyInset) + offset;
                return key;
            }

            var vanilla = UiTemplates.Options(UiTemplates.MainPanel + "/" + UiTemplates.CloseButton) as RectTransform;
            if (vanilla != null)
            {
                rect.anchorMin = vanilla.anchorMin;
                rect.anchorMax = vanilla.anchorMax;
                rect.pivot = vanilla.pivot;
                rect.anchoredPosition = vanilla.anchoredPosition;
            }
            else
            {
                rect.anchorMin = rect.anchorMax = Vector2.one;
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = CloseKeyFallbackPosition;
            }
            rect.anchoredPosition += offset;
            return key;
        }

        /// <summary>
        /// [CHANGED] A small keycap at the left end of a capsule button (UiStyle.ButtonKeycapInset), in a darker shade of
        /// the button. Returns where the button's text should start (after the keycap + UiStyle.ButtonKeycapGap).
        /// Shared by hold buttons and dialog buttons.
        /// </summary>
        public static float PlaceInButton(Transform button, string keyName, Color buttonTint, Color textColor)
        {
            var cap = Create(button, keyName, KeyCapSize.Small, Kit.UiStyle.Darker(buttonTint), textColor);
            var rect = (RectTransform)cap.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 0.5f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.anchoredPosition = new Vector2(Kit.UiStyle.ButtonKeycapInset, ButtonFaceOffset);
            return Kit.UiStyle.ButtonKeycapInset + rect.sizeDelta.x + Kit.UiStyle.ButtonKeycapGap;
        }

        private const float ButtonFaceOffset = 2f; // on the capsule's face, above its lip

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

            Kit.UiStyle.ApplyVanillaTransition(button); // [CHANGED] vanilla hover / press colours, shared kit constants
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

        // [CHANGED] Fixed font size from UiStyle (no auto-size / measuring: both varied with when the key was built,
        // e.g. inside a hidden window). Wider labels get wider keys via SizeFor instead of smaller text.
        private static TMP_Text CreateText(Transform parent, float height, float fontSize, Color color)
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
            text.enableAutoSizing = false;
            text.fontSize = fontSize;
            text.raycastTarget = false;
            return text;
        }
    }
}
