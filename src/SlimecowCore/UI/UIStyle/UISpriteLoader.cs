using System;
using System.Collections.Generic;
using UnityEngine;

namespace Slimecow.Core.UI
{
    // Turns a bundled library entry into a sprite: decodes our PNG (embedded in SlimecowCore.dll), processes and cuts
    // it. Keeps nothing except the shade reference greys; caching is the library's job. Vanilla sprites come from
    // VanillaSprites; [CHANGED] 2026-11-26: Recut gives them our own 9-slice border.
    // [CHANGED] Restructure (2026-11-25): split out of UiSprites (Mistress: library / loader / processing); namespace
    // SlimecowCore. A PNG that fails to decode now destroys its empty texture (was leaked). The shade reference is
    // per reference file (was hard-wired to the bubble).
    // [SOURCE] Unity Texture2D.LoadImage + Sprite.Create with 9-slice borders.
    // [PERFORMANCE] Called once per sprite (the library caches). Textures: mipmaps off, CPU copy freed after upload.
    // The old game-sprite scan (backup when our PNG was missing) is left out for now: Legacy/UI/UISpriteLeftovers.cs.

    /// <summary>Loads sprites for <see cref="UISpriteLibrary"/>.</summary>
    internal static class UISpriteLoader
    {
        // Must match the LogicalName prefix of the embedded images in SlimecowCore.csproj.
        private const string ResourcePrefix = "SlimecowCore.UI.";
        // [CHANGED] 2026-11-27: .jpg too (Mistress's backgrounds); tried in this order.
        private static readonly string[] Extensions = { ".png", ".jpg" };
        private const float PixelsPerUnit = 100f; // matches the game canvases' reference pixels per unit

        private static readonly Dictionary<string, float> ShadeReferences = new Dictionary<string, float>();

        /// <summary>True if an image named <paramref name="file"/> (.png or .jpg) is bundled. Doesn't load it.</summary>
        internal static bool Exists(string file) => ResourceName(file) != null;

        // The embedded resource name of a bundled image, or null if there is none.
        private static string ResourceName(string file)
        {
            var assembly = typeof(UISpriteLoader).Assembly;
            foreach (var extension in Extensions)
            {
                string resource = ResourcePrefix + file + extension;
                if (assembly.GetManifestResourceInfo(resource) != null) return resource;
            }
            return null;
        }

        /// <summary>
        /// Our bundled image for <paramref name="name"/>, processed and cut as the entry says. Null if the file is
        /// missing or fails to load (a failure is logged; a missing file is not, the library reports that).
        /// </summary>
        internal static Sprite LoadBundled(string name, UISpriteEntry entry)
        {
            try
            {
                bool process = entry.Process != UISpriteProcess.None;
                var texture = Decode(entry.Source ?? name, readable: process);
                if (texture == null) return null;
                texture.name = name;
                if (process)
                {
                    UISpriteProcessing.Apply(texture, entry.Process, ShadeReference(entry.ShadeReference));
                    texture.Apply(false, true); // upload, then free the CPU copy
                }

                var crop = entry.Crop;
                var rect = crop.width > 0f && crop.height > 0f && crop.xMax <= texture.width && crop.yMax <= texture.height
                    ? crop : new Rect(0, 0, texture.width, texture.height);
                float scale = entry.ArtScale > 0f ? entry.ArtScale : 1f; // half-size art looks the same on screen
                var sprite = Sprite.Create(texture, rect, new Vector2(0.5f, 0.5f), PixelsPerUnit * scale, 0,
                                           SpriteMeshType.FullRect, entry.Border * scale);
                sprite.name = name;
                return sprite;
            }
            catch (Exception e)
            {
                Main.Log.Warn($"UISpriteLoader: loading bundled '{name}' failed: {e.Message}");
                return null;
            }
        }

        /// <summary>
        /// [CHANGED] A game sprite cut our way: a new sprite on the game's own texture with the entry's 9-slice border
        /// and art scale (game textures aren't readable, so no pixel processing). Returns <paramref name="source"/>
        /// unchanged when the entry has no border. The texture stays the game's: never <see cref="Free"/> the result.
        /// </summary>
        // [SOURCE] Sprite.Create works on unreadable textures (it only references them).
        // [PERFORMANCE] Once per sprite (the library caches); no pixels copied.
        internal static Sprite Recut(Sprite source, string name, UISpriteEntry entry)
        {
            if (source == null || entry.Border == Vector4.zero) return source;
            float scale = entry.ArtScale > 0f ? entry.ArtScale : 1f;
            var rect = source.packed ? source.textureRect : source.rect;
            var sprite = Sprite.Create(source.texture, rect, new Vector2(0.5f, 0.5f), PixelsPerUnit * scale, 0,
                                       SpriteMeshType.FullRect, entry.Border * scale);
            sprite.name = name;
            return sprite;
        }

        /// <summary>Destroys a sprite and its texture. Null is ignored.</summary>
        internal static void Free(Sprite sprite)
        {
            if (sprite == null) return;
            if (sprite.texture != null) UnityEngine.Object.Destroy(sprite.texture);
            UnityEngine.Object.Destroy(sprite);
        }

        // A bundled image as a texture, or null if missing / undecodable. Readable textures keep their CPU copy.
        // [SOURCE] Texture2D.LoadImage decodes both PNG and JPG.
        private static Texture2D Decode(string file, bool readable)
        {
            string resource = ResourceName(file);
            if (resource == null) return null;
            using (var stream = typeof(UISpriteLoader).Assembly.GetManifestResourceStream(resource))
            {
                if (stream == null) return null;
                var bytes = new byte[stream.Length];
                int read = 0;
                while (read < bytes.Length) read += stream.Read(bytes, read, bytes.Length - read);

                var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!texture.LoadImage(bytes, !readable)) // true = free the CPU copy
                {
                    UnityEngine.Object.Destroy(texture);
                    Main.Log.Warn($"UISpriteLoader: '{resource}' could not be decoded.");
                    return null;
                }
                texture.wrapMode = TextureWrapMode.Clamp;
                texture.filterMode = FilterMode.Bilinear;
                return texture;
            }
        }

        // The body grey of a reference image (its centre pixel): shading is relative to it, so hover / press art keeps
        // its brightness difference from the normal art. Read once per reference file.
        private static float ShadeReference(string file)
        {
            if (string.IsNullOrEmpty(file)) return UISpriteProcessing.DefaultReference;
            if (ShadeReferences.TryGetValue(file, out var cached)) return cached;

            var texture = Decode(file, readable: true);
            float grey = texture != null ? UISpriteProcessing.CentreGrey(texture) : UISpriteProcessing.DefaultReference;
            if (texture != null) UnityEngine.Object.Destroy(texture);
            ShadeReferences[file] = grey;
            return grey;
        }
    }
}
