using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SlimecowCore
{
    // Restyles an existing game button in place as a Slimecow bubble (Mistress), in three layers from her art:
    //   the button's own image = white bubble fill tinted Bubble Pink → "Shade" child (lighting; swapped for hover /
    //   press) → "Frame" child (white ring) → the button's own text (white).
    // The control itself is kept, so clicks and keyboard selection stay vanilla. The game's MeshButtonStyler
    // re-applies its look whenever the control is enabled, so it's switched off.
    // [CHANGED] Restructure (2026-11-26): from the old MainMenuStyle; no restore / setting for now (Mistress); the
    // language dropdown part comes back later. Colours from ColorPresetLibrary.
    // [SOURCE] MeshButtonStyler decompile (OnEnable → ApplyStyle); Unity Selectable sprite-swap transition.
    // [PERFORMANCE] Once per button when styled. Hover / press is Unity's own sprite swap; nothing per frame.

    /// <summary>Gives a game button the Slimecow bubble look.</summary>
    public static class UIBubbleButton
    {
        private const string ShadeName = "Slimecow Bubble Shade";
        private const string FrameName = "Slimecow Bubble Frame";
        private const float BubbleArtHeight = 64f; // the PNGs' height: their 32 px ends make a full half-circle

        /// <summary>
        /// Styles <paramref name="control"/> as a bubble. Returns false (nothing changed) if it has no image; true if
        /// styled or already styled.
        /// </summary>
        public static bool Apply(Selectable control)
        {
            if (control == null || control.image == null) return false;
            if (control.transform.Find(ShadeName) != null) return true; // already styled

            var styler = control.GetComponent<MeshButtonStyler>();
            if (styler != null) styler.enabled = false;

            float height = ((RectTransform)control.transform).rect.height;
            float corners = BubbleArtHeight / Mathf.Max(1f, height); // ends stay a half-circle at any height
            var white = ColorPresetLibrary.Get(ColorPresetLibrary.White);
            UISpriteImage.Set(control.image, UISpriteLibrary.Bubble, ColorPresetLibrary.Get(ColorPresetLibrary.BubblePink), corners);
            var shade = Layer(control, ShadeName, UISpriteLibrary.BubbleShade, white, corners, 0);
            Layer(control, FrameName, UISpriteLibrary.BubbleFrame, white, corners, 1);

            control.targetGraphic = shade;
            control.transition = Selectable.Transition.SpriteSwap;
            var hover = UISpriteLibrary.Get(UISpriteLibrary.BubbleShadeHover);
            control.spriteState = new SpriteState
            {
                highlightedSprite = hover,
                selectedSprite = hover, // keyboard / gamepad focus reads as hover
                pressedSprite = UISpriteLibrary.Get(UISpriteLibrary.BubbleShadePress),
            };

            foreach (var text in control.GetComponentsInChildren<TMP_Text>(true)) text.color = white;
            if (Main.Log.DebugEnabled) Main.Log.Debug($"UIBubbleButton: '{control.name}' styled (height {height:0}).");
            return true;
        }

        // A full-size, click-through image child at a sibling index (above the fill, below the text).
        private static Image Layer(Selectable control, string name, string sprite, Color tint, float corners, int index)
        {
            var image = UISpriteImage.Add(control.transform, name, sprite, tint, corners);
            UIStretch.Fill(image.rectTransform);
            image.raycastTarget = false;
            image.gameObject.AddComponent<LayoutElement>().ignoreLayout = true; // e.g. a row layout on the control
            image.transform.SetSiblingIndex(index);
            return image;
        }
    }
}
