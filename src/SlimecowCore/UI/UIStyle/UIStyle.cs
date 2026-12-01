namespace Slimecow.Core.UI
{
    // Look values many UI elements share: text sizes, layout spacing and corner sizes.
    // [CHANGED] Restructure (2026-11-25): moved to UI/UIStyle and renamed UIStyle (was UI/Kit/UiStyle); namespace
    // SlimecowCore. Trimmed to the shared values (Mistress): colours become colour presets, state colours go to
    // UIStateColoring, outlines to UIOutline, one-element sizes / timings to their element or behavior, the font
    // name to VanillaFonts (docs/plan.md → "Core folder structure" → "Colours and state colouring"). Until their
    // owners return they wait in Legacy/UI/Kit/UiStyleLeftovers.cs. Unused values dropped.
    // [SOURCE] Sizes tuned in game with Mistress (2026-11-21 to 24).
    // [PERFORMANCE] Constants only.

    /// <summary>Shared look constants for the UI. Element-specific values live with their element.</summary>
    public static class UIStyle
    {
        // ---- Text sizes ------------------------------------------------------------------------------------------
        /// <summary>Window titles.</summary>
        public const float TitleSize = 40f;
        /// <summary>Section headers.</summary>
        public const float HeaderSize = 34f;
        /// <summary>Normal text.</summary>
        public const float BodySize = 24f;
        /// <summary>Hints and secondary text.</summary>
        public const float SmallSize = 20f;

        // ---- Layout ----------------------------------------------------------------------------------------------
        /// <summary>Gap between neighbouring parts.</summary>
        public const float Spacing = 16f;
        /// <summary>Height of one list / settings row.</summary>
        public const float RowHeight = 50f;
        /// <summary>Width of a control (slider, dropdown, field) in a settings row.</summary>
        public const float ControlWidth = 300f;

        // ---- Corner sizes ----------------------------------------------------------------------------------------
        // The source sprites are large (28 px corners), so smaller parts scale their corners down through
        // Image.pixelsPerUnitMultiplier: a higher value means smaller corners.

        /// <summary>Windows and panels.</summary>
        public const float CornersLarge = 1f;
        /// <summary>Checkboxes, fields and small panels.</summary>
        public const float CornersSmall = 2.5f;
        /// <summary>Capsule buttons at about 50 px height.</summary>
        public const float CornersCapsule = 3f;
        /// <summary>Keycaps (8 px corners; the 16 px of the source looked round).</summary>
        public const float CornersKeycap = 2f;
        /// <summary>Boxy frames: their small art drawn at twice the size.</summary>
        public const float CornersBoxy = 0.5f;
        /// <summary>Boxy art's transparent edge in source pixels; divided by the corner multiplier on screen.</summary>
        public const float BoxyArtMargin = 7f;
    }
}
