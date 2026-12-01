using UnityEngine;
using UnityEngine.UI;

namespace Slimecow.Core.UI
{
    // The one fixed set of derived colours (Mistress, 2026-11-26; docs/plan.md → "Slime roles"): every colour's hover,
    // pressed, disabled, panel and row shades come from its base the same way.
    // [CHANGED] Restructure (2026-11-26): new; replaces the old ColorStates / SlimeColors.FromBase (rounded values).
    // StateBlock is the "derived" half of UIStateColoring (plan); that behavior wraps it when it comes back.
    // [SOURCE] Unity Color.Lerp; Unity Selectable ColorBlock (colour-tint transition).
    // [PERFORMANCE] Plain maths, called when building. Nothing per frame (Unity switches the states itself).

    /// <summary>Derived shades of a base colour.</summary>
    public static class UIColorShades
    {
        /// <summary>Hover: this far toward white.</summary>
        public const float HoverLighten = 0.25f;
        /// <summary>Pressed: this much darker.</summary>
        public const float PressedDarken = 0.15f;
        /// <summary>Disabled: this much darker.</summary>
        public const float DisabledDarken = 0.6f;
        /// <summary>Panels: this far toward white.</summary>
        public const float PanelLighten = 0.5f;
        /// <summary>Rows, cards, text fields and tracks: this far toward white.</summary>
        public const float RowLighten = 0.75f;

        /// <summary><paramref name="color"/> moved <paramref name="amount"/> (0–1) toward white; alpha kept.</summary>
        public static Color Lighten(Color color, float amount) => Blend(color, Color.white, amount);

        /// <summary><paramref name="color"/> moved <paramref name="amount"/> (0–1) toward black; alpha kept.</summary>
        public static Color Darken(Color color, float amount) => Blend(color, Color.black, amount);

        /// <summary>Hover shade of <paramref name="color"/>.</summary>
        public static Color Hover(Color color) => Lighten(color, HoverLighten);
        /// <summary>Pressed shade of <paramref name="color"/>.</summary>
        public static Color Pressed(Color color) => Darken(color, PressedDarken);
        /// <summary>Disabled shade of <paramref name="color"/>.</summary>
        public static Color Disabled(Color color) => Darken(color, DisabledDarken);
        /// <summary>Panel shade of a window colour.</summary>
        public static Color Panel(Color color) => Lighten(color, PanelLighten);
        /// <summary>Row / card / field / track shade of a window colour.</summary>
        public static Color Row(Color color) => Lighten(color, RowLighten);

        /// <summary>
        /// Colour states for a control drawn in <paramref name="color"/>: normal, hover (also keyboard-selected),
        /// pressed, disabled. Use with a white graphic (the block's colours are the final colours).
        /// </summary>
        public static ColorBlock StateBlock(Color color)
        {
            var block = ColorBlock.defaultColorBlock;
            block.normalColor = color;
            block.highlightedColor = Hover(color);
            block.selectedColor = Hover(color);
            block.pressedColor = Pressed(color);
            block.disabledColor = Disabled(color);
            block.colorMultiplier = 1f;
            return block;
        }

        /// <summary>
        /// Puts <see cref="StateBlock"/> colours on <paramref name="control"/> (colour-tint transition, its graphic set
        /// to white so the block's colours show as they are). Null is ignored.
        /// </summary>
        public static void ApplyStates(Selectable control, Color color)
        {
            if (control == null) return;
            if (control.targetGraphic != null) control.targetGraphic.color = Color.white;
            control.transition = Selectable.Transition.ColorTint;
            control.colors = StateBlock(color);
        }

        private static Color Blend(Color from, Color to, float amount)
        {
            var c = Color.Lerp(from, to, Mathf.Clamp01(amount));
            c.a = from.a;
            return c;
        }
    }
}
