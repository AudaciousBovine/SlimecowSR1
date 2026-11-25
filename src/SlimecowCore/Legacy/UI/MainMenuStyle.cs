using System.Collections.Generic;
using SlimecowCore.UI.Kit;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SlimecowCore.UI
{
    // [CHANGED] Slimecow's main menu controls (Mistress, setting "Main Menu Buttons", default on), drawn like the SR2
    // advert's button but recolourable, in three layers from Mistress's art (see UiSprites / SpriteLayers):
    //   control image = white fill tinted UiStyle.Pink → "Shade" child (lighting; swaps for hover / press) →
    //   "Frame" child (white ring) → the control's own text (white).
    // Applies to the column's buttons and the language dropdown (whose globe icon and arrow become ours, in white).
    // The controls themselves are kept (clicks and selection stay vanilla). The game's Mesh*Styler re-applies its
    // look every time a control is enabled (whenever the menu comes back), so it's switched off while styled;
    // switching it back on restores the game's look, after our saved originals.
    // Colours become theme values later (Mistress: a themes mod).
    // [SOURCE] MeshButtonStyler decompile (OnEnable → ApplyStyle); Unity Selectable sprite-swap transition.
    // [PERFORMANCE] Runs once per main-menu load and when the setting changes. Nothing per frame.

    /// <summary>Applies / removes the bubble style on the main menu's buttons and language dropdown.</summary>
    internal static class MainMenuStyle
    {
        private const string ShadeName = "Slimecow Bubble Shade";
        private const string FrameName = "Slimecow Bubble Frame";
        private const string LanguageIconName = "Image"; // language dropdown children (UI dump)
        private const string LanguageArrowName = "Arrow";
        private const float BubbleArtHeight = 64f; // the PNGs' height: their 32 px ends make a full half-circle

        private struct Original
        {
            public Image Fill; // the control's own image (its target graphic before styling)
            public Graphic Target;
            public Sprite Sprite;
            public Color Color;
            public Image.Type Type;
            public float PixelsPerUnit;
            public Selectable.Transition Transition;
            public ColorBlock Colors;
            public SpriteState Sprites;
            public TMP_Text[] Texts;
            public Color[] TextColors;
            public Image[] Icons;        // child images replaced by ours (language globe, arrow)
            public Sprite[] IconSprites;
            public Color[] IconColors;
            public RectTransform Template; // dropdowns: the game's popup list (ours replaces it while styled)
            public TMP_Text ItemText;
            public GameObject KitList;
        }

        // Keyed by control; entries of destroyed controls (old menus) are dropped on each Apply.
        private static readonly Dictionary<Selectable, Original> Originals = new Dictionary<Selectable, Original>();
        private static readonly List<Selectable> Stale = new List<Selectable>();

        /// <summary>
        /// Styles or restores every button in <paramref name="column"/> and the <paramref name="language"/> dropdown
        /// per the setting. Both may be null.
        /// </summary>
        internal static void Apply(Transform column, Selectable language)
        {
            DropStale();
            if (column != null)
                foreach (Transform child in column)
                {
                    var button = child.GetComponent<Button>();
                    if (button != null) Toggle(button, null);
                }
            if (language != null) Toggle(language, LanguageIcons(language));
        }

        private static void Toggle(Selectable control, Image[] icons)
        {
            if (control.image == null) return;
            try { if (ModSettings.BubbleMenuButtons.Value) Style(control, icons); else Restore(control); }
            catch (System.Exception e) { Main.Log.Error($"MainMenuStyle: '{control.name}' failed: {e}"); }
        }

        // The language dropdown's globe and arrow; our sprites replace them (Mistress).
        private static Image[] LanguageIcons(Selectable language)
        {
            var icon = language.transform.Find(LanguageIconName);
            var arrow = language.transform.Find(LanguageArrowName);
            return new[] { icon != null ? icon.GetComponent<Image>() : null, arrow != null ? arrow.GetComponent<Image>() : null };
        }

        private static void Style(Selectable control, Image[] icons)
        {
            if (Originals.ContainsKey(control)) return; // already styled
            Originals[control] = Save(control, icons);

            SetStylers(control, false);
            var fill = control.image;
            float corners = BubbleArtHeight / Mathf.Max(1f, ((RectTransform)control.transform).rect.height);
            Kit.Kit.SetSprite(fill, UiSprites.Bubble, UiStyle.Pink, corners);
            var shade = Layer(control, ShadeName, UiSprites.BubbleShade, corners, 0);
            Layer(control, FrameName, UiSprites.BubbleFrame, corners, 1);

            // Hover / select / press swap the lighting layer, like the advert button's own sprites.
            control.targetGraphic = shade;
            control.transition = Selectable.Transition.SpriteSwap;
            var hover = UiSprites.Get(UiSprites.BubbleShadeHover);
            control.spriteState = new SpriteState
            {
                highlightedSprite = hover,
                selectedSprite = hover,
                pressedSprite = UiSprites.Get(UiSprites.BubbleShadePress),
            };

            foreach (var t in Originals[control].Texts) t.color = UiStyle.TextLight;
            if (icons != null)
            {
                SetIcon(icons[0], UiSprites.LanguageIcon);
                if (icons.Length > 1) SetIcon(icons[1], UiSprites.DropdownArrow);
            }

            // [CHANGED] Dropdowns: the kit's popup list instead of the game's (Mistress).
            if (control is TMP_Dropdown dropdown)
            {
                var o = Originals[control];
                o.Template = dropdown.template;
                o.ItemText = dropdown.itemText;
                o.KitList = KitInputs.AttachKitList(dropdown);
                Originals[control] = o;
            }
        }

        private static Original Save(Selectable control, Image[] icons)
        {
            var fill = control.image;
            var texts = control.GetComponentsInChildren<TMP_Text>(true);
            var o = new Original
            {
                Fill = fill, Target = control.targetGraphic, Sprite = fill.sprite, Color = fill.color, Type = fill.type,
                PixelsPerUnit = fill.pixelsPerUnitMultiplier, Transition = control.transition, Colors = control.colors,
                Sprites = control.spriteState, Texts = texts, TextColors = new Color[texts.Length],
                Icons = icons ?? new Image[0],
            };
            for (int i = 0; i < texts.Length; i++) o.TextColors[i] = texts[i].color;
            o.IconSprites = new Sprite[o.Icons.Length];
            o.IconColors = new Color[o.Icons.Length];
            for (int i = 0; i < o.Icons.Length; i++)
            {
                if (o.Icons[i] == null) continue;
                o.IconSprites[i] = o.Icons[i].sprite;
                o.IconColors[i] = o.Icons[i].color;
            }
            return o;
        }

        private static void SetIcon(Image image, string sprite)
        {
            if (image == null) { Main.Log.Warn($"MainMenuStyle: language dropdown part for '{sprite}' not found."); return; }
            image.sprite = UiSprites.Get(sprite);
            image.color = UiStyle.TextLight;
            image.preserveAspect = true;
        }

        // A full-size, click-through image child at a sibling index (above the fill, below the text).
        private static Image Layer(Selectable control, string name, string sprite, float corners, int index)
        {
            var image = Kit.Kit.Picture(control.transform, name, sprite, UiStyle.MenuWhite, corners);
            Kit.Kit.Fill(image.rectTransform, 0f, 0f, 0f, 0f);
            image.raycastTarget = false;
            image.gameObject.AddComponent<LayoutElement>().ignoreLayout = true; // e.g. the dropdown's row layout
            image.transform.SetSiblingIndex(index);
            return image;
        }

        private static void Restore(Selectable control)
        {
            if (!Originals.TryGetValue(control, out var o)) return;
            Originals.Remove(control);

            DestroyChild(control.transform, ShadeName);
            DestroyChild(control.transform, FrameName);
            control.targetGraphic = o.Target;
            if (o.Fill != null)
            {
                o.Fill.sprite = o.Sprite;
                o.Fill.color = o.Color;
                o.Fill.type = o.Type;
                o.Fill.pixelsPerUnitMultiplier = o.PixelsPerUnit;
            }
            control.transition = o.Transition;
            control.colors = o.Colors;
            control.spriteState = o.Sprites;
            for (int i = 0; i < o.Texts.Length; i++)
                if (o.Texts[i] != null) o.Texts[i].color = o.TextColors[i];
            for (int i = 0; i < o.Icons.Length; i++)
            {
                if (o.Icons[i] == null) continue;
                o.Icons[i].sprite = o.IconSprites[i];
                o.Icons[i].color = o.IconColors[i];
            }
            if (control is TMP_Dropdown dropdown && o.Template != null)
            {
                dropdown.template = o.Template;
                dropdown.itemText = o.ItemText;
                if (o.KitList != null) Object.Destroy(o.KitList);
            }
            SetStylers(control, true); // re-applies the game's style on enable
        }

        private static void DestroyChild(Transform parent, string name)
        {
            var child = parent.Find(name);
            if (child != null) Object.Destroy(child.gameObject);
        }

        // The game's style components (buttons and dropdowns have different ones).
        private static void SetStylers(Selectable control, bool enabled)
        {
            var button = control.GetComponent<MeshButtonStyler>();
            if (button != null) button.enabled = enabled;
            var dropdown = control.GetComponent<MeshDropdownStyler>();
            if (dropdown != null) dropdown.enabled = enabled;
        }

        private static void DropStale()
        {
            Stale.Clear();
            foreach (var c in Originals.Keys) if (c == null) Stale.Add(c);
            foreach (var c in Stale) Originals.Remove(c);
        }
    }
}
