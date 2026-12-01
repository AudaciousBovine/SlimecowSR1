using UnityEngine;

namespace Slimecow.Core.UI
{
    // Turns greyscale art into tintable sprites when it loads. Unity's UI colouring only multiplies (tint × texture),
    // so grey art can't reach bright colours. Instead:
    // - Mask: the shape in white (alpha kept), so the tint shows exactly;
    // - Shade: each pixel compared to a reference grey (the body): darker → black, lighter → white, with alpha by how
    //   far it is, so drawn over the tinted fill it reproduces the art's lighting on any colour;
    // - Brighten: greys stretched so the lightest becomes white, shading kept.
    // [CHANGED] Restructure (2026-11-25): split out of UiSprites as UISpriteProcessing (was SpriteLayers; renamed so it
    // isn't confused with real layered art like overlays, Mistress); namespace SlimecowCore.
    // [SOURCE] General practice for recolourable UI (separate colour and lighting layers).
    // [PERFORMANCE] Once per sprite at first load (small textures). Nothing per frame.

    /// <summary>How a bundled image is changed when it loads.</summary>
    internal enum UISpriteProcess { None, Mask, Shade, Brighten }

    /// <summary>Pixel processing for tintable sprites. Textures must be readable.</summary>
    internal static class UISpriteProcessing
    {
        /// <summary>Reference grey (0–255) when the reference art is missing.</summary>
        internal const float DefaultReference = 166f;

        // Pixels at or below this alpha count as empty when looking for the lightest grey.
        private const byte VisibleAlpha = 8;

        /// <summary>Applies <paramref name="process"/> to the texture. Shade compares against <paramref name="reference"/>.</summary>
        internal static void Apply(Texture2D texture, UISpriteProcess process, float reference)
        {
            switch (process)
            {
                case UISpriteProcess.Mask: MakeWhite(texture); break;
                case UISpriteProcess.Shade: MakeShade(texture, reference); break;
                case UISpriteProcess.Brighten: Brighten(texture); break;
            }
        }

        /// <summary>RGB set to white, alpha kept.</summary>
        internal static void MakeWhite(Texture2D texture)
        {
            var pixels = texture.GetPixels32();
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255, 255, 255, pixels[i].a);
            texture.SetPixels32(pixels);
        }

        /// <summary>Lighting relative to <paramref name="reference"/> (0–255 grey) as black / white with alpha.</summary>
        internal static void MakeShade(Texture2D texture, float reference)
        {
            reference = Mathf.Clamp(reference, 1f, 254f);
            var pixels = texture.GetPixels32();
            for (int i = 0; i < pixels.Length; i++)
            {
                var p = pixels[i];
                float grey = (p.r + p.g + p.b) / 3f;
                bool darker = grey <= reference;
                float strength = darker ? 1f - grey / reference : (grey - reference) / (255f - reference);
                byte rgb = darker ? (byte)0 : (byte)255;
                pixels[i] = new Color32(rgb, rgb, rgb, (byte)Mathf.RoundToInt(Mathf.Clamp01(strength) * p.a));
            }
            texture.SetPixels32(pixels);
        }

        /// <summary>
        /// Stretches the greys of the visible pixels so the lightest becomes white; darker parts keep their relative
        /// shading. Alpha unchanged.
        /// </summary>
        internal static void Brighten(Texture2D texture)
        {
            var pixels = texture.GetPixels32();
            float max = 1f;
            for (int i = 0; i < pixels.Length; i++)
                if (pixels[i].a > VisibleAlpha) max = Mathf.Max(max, (pixels[i].r + pixels[i].g + pixels[i].b) / 3f);
            float scale = 255f / max;
            for (int i = 0; i < pixels.Length; i++)
            {
                var p = pixels[i];
                pixels[i] = new Color32((byte)Mathf.Min(255f, p.r * scale), (byte)Mathf.Min(255f, p.g * scale),
                                        (byte)Mathf.Min(255f, p.b * scale), p.a);
            }
            texture.SetPixels32(pixels);
        }

        /// <summary>The grey (0–255) of the texture's centre pixel.</summary>
        internal static float CentreGrey(Texture2D texture)
        {
            var c = (Color32)texture.GetPixel(texture.width / 2, texture.height / 2);
            return (c.r + c.g + c.b) / 3f;
        }
    }
}
