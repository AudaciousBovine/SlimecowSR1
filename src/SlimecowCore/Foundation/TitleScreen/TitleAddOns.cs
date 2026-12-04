using UnityEngine;
using Slimecow.Core.Audio;
using Slimecow.Core.SettingsData;
using Slimecow.Core.UI;

namespace Slimecow.Core.Foundation
{
    // Mistress's title add-ons over the game's logo: the "Slimecow" signature at its top-left corner and the
    // "Reslimed" header at its bottom-right. Siblings of the logo on the title canvas, so each jiggles on its own
    // (hover too), with the logo's feel. An invisible frame copies the logo's position and size; the add-ons are
    // pinned to its corners, so they follow the logo's placement. They wait hidden until TitleEntrance spawns them.
    // The frame is the logo art as drawn: the game keeps the logo's aspect (fitted to its box's height, so narrower
    // than the box), and the add-ons are scaled like it, so scale 1 = the art as Mistress drew it next to the logo.
    // Offsets are in logo-art pixels (+x right, +y up) from the corner, independent of the part's own scale.
    // [CHANGED] Restructure (2026-11-26): new (Mistress; plan → "Front-end polish: title in parts", siblings instead
    // of children so the logo's jiggle doesn't shake them).
    // [SOURCE] Unity UI anchors / pivots (corner pinning).
    // [PERFORMANCE] Built once per startup: two images and a frame. The bounces only run while they move.
    // [CHANGED] 2026-12-01 (Mistress): the "Slimecow Signature" setting (Reslimed always shows). Off = the part is built
    // but switched off, so turning it on while on the menu spawns it with its jiggle; the entrance skips it.

    /// <summary>Adds the Slimecow and Reslimed title parts next to the game's logo.</summary>
    internal static class TitleAddOns
    {
        private const string FrameName = "Slimecow Title Frame";
        private const string SlimecowName = "Slimecow Title Slimecow";
        private const string ReslimedName = "Slimecow Title Reslimed";

        // Tuning (Mistress says, we rebuild). Offsets in logo-art pixels from the pinned corner; scale 1 = as drawn.
        // [CHANGED] 2026-11-26, from Mistress's mock-up drawn at the logo art's own size (2000 px wide): both parts at
        // their own size, offsets read straight off it.
        private static readonly Vector2 SlimecowOffset = new Vector2(542f, -63f);  // from the logo art's top-left corner
        private const float SlimecowScale = 1f;
        private static readonly Vector2 ReslimedOffset = new Vector2(-83f, -78f);  // from the logo art's bottom-right corner
        private const float ReslimedScale = 1f;

        private static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        private static readonly Vector2 BottomRight = new Vector2(1f, 0f);

        private static UIBounce _slimecow, _reslimed;

        // Explicit static constructor: the setting below needs Main.Log / the Core group (see CLAUDE.md lessons).
        static TitleAddOns() { }

        /// <summary>[CHANGED] 2026-12-01 (Mistress): shows the Slimecow signature by the logo. Live on the menu.</summary>
        internal static readonly BoolSetting ShowSlimecow = CoreSettings.Group.Bool("titleSlimecow", true,
                "Slimecow Signature", "Shows the Slimecow signature above the Slime Rancher logo.", CoreSettings.GeneralTab)
            .InSection(CoreSettings.TitleScreenSection)
            .ShowIn(SettingsRegistry.MainTab, CoreSettings.GeneralTab, CoreSettings.TitleScreenSection);

        /// <summary>Declares the setting (Main.PreLoad, before the Core group loads) and follows it.</summary>
        internal static void DeclareSettings()
        {
            ShowSlimecow.Changed += OnShowSlimecowChanged; // whole session, like the setting
        }

        // Live: on = switched on and spawned now; off = switched off. No-op without a built part (Unity null off the menu).
        private static void OnShowSlimecowChanged(bool on)
        {
            if (_slimecow == null) return;
            _slimecow.gameObject.SetActive(on);
            if (on) Spawn(_slimecow, 0f);
        }

        /// <summary>Builds both add-ons, hidden until spawned. Logs and skips if the logo isn't found.</summary>
        internal static void Apply()
        {
            try
            {
                var logo = VanillaTitle.Logo();
                if (logo == null || logo.sprite == null)
                {
                    Main.Log.Warn("TitleAddOns: the game's logo wasn't found; no title add-ons.");
                    return;
                }
                var logoRect = (RectTransform)logo.transform;
                // [CHANGED] The logo's drawn scale (aspect kept: the smaller fit), not its box width (which made the
                // add-ons ~1.3× too big).
                var art = logo.sprite.rect.size;
                float artToScreen = Mathf.Min(logoRect.rect.width / art.x, logoRect.rect.height / art.y);
                var frame = CopyFrame(logoRect, art * artToScreen);
                _slimecow = AddPart(frame, SlimecowName, UISpriteLibrary.TitleSlimecow, TopLeft,
                                    SlimecowOffset * artToScreen, SlimecowScale * artToScreen);
                if (_slimecow != null && !ShowSlimecow.Value) _slimecow.gameObject.SetActive(false);
                _reslimed = AddPart(frame, ReslimedName, UISpriteLibrary.TitleReslimed, BottomRight,
                                    ReslimedOffset * artToScreen, ReslimedScale * artToScreen);
                // [CHANGED] 2026-12-03 (Mistress): each part has its own voice when clicked.
                if (_slimecow != null) SoundEffectTrigger.AddTo(_slimecow.gameObject, click: SoundEffectLibrary.TitleSlimecowClick);
                if (_reslimed != null) SoundEffectTrigger.AddTo(_reslimed.gameObject, click: SoundEffectLibrary.TitleReslimedClick);
                if (Main.Log.DebugEnabled)
                    Main.Log.Debug($"TitleAddOns: built (logo {logoRect.rect.width:0}×{logoRect.rect.height:0}, art scale {artToScreen:0.000}).");
            }
            catch (System.Exception e) { Main.Log.Error("TitleAddOns: building failed: " + e); }
        }

        /// <summary>Spawns the Slimecow signature (fade in + jiggle) after <paramref name="delay"/> seconds; no-op while it's off.</summary>
        internal static void SpawnSlimecow(float delay)
        {
            if (ShowSlimecow.Value) Spawn(_slimecow, delay);
        }

        /// <summary>Spawns the Reslimed header (fade in + jiggle) after <paramref name="delay"/> seconds.</summary>
        internal static void SpawnReslimed(float delay) => Spawn(_reslimed, delay);

        private static void Spawn(UIBounce part, float delay)
        {
            if (part == null) return; // not built, or gone with the menu (Unity null)
            part.PlayIntro(delay);
            part.Jiggle(TitleLogo.StartJiggle, delay);
        }

        // An invisible sibling right after the logo (drawn above it), centred on the logo's box and the size the logo
        // art is drawn at. Centre-anchored, so it works whatever the logo's own anchors are.
        private static RectTransform CopyFrame(RectTransform logo, Vector2 drawnSize)
        {
            var frame = new GameObject(FrameName, typeof(RectTransform)).GetComponent<RectTransform>();
            frame.SetParent(logo.parent, false);
            frame.SetSiblingIndex(logo.GetSiblingIndex() + 1);
            var center = (Vector2)logo.localPosition + (new Vector2(0.5f, 0.5f) - logo.pivot) * logo.rect.size;
            frame.anchorMin = frame.anchorMax = frame.pivot = new Vector2(0.5f, 0.5f);
            frame.sizeDelta = drawnSize;
            frame.localPosition = center;
            frame.localScale = logo.localScale;
            return frame;
        }

        // A part pinned by its own corner to the frame's same corner, moved by offset (canvas units), its art sized by
        // scale, hidden. [CHANGED] The offset no longer scales with the part (shrinking a part moved it).
        private static UIBounce AddPart(RectTransform frame, string name, string sprite, Vector2 corner, Vector2 offset,
                                        float scale)
        {
            var image = UISpriteImage.Add(frame, name, sprite, ColorPresetLibrary.Get(ColorPresetLibrary.White));
            if (image.sprite == null) return null; // the library warned
            image.raycastTarget = true; // hover jiggle (the title canvas has a raycaster, see TitleLogo)
            var rect = image.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = corner;
            rect.sizeDelta = image.sprite.rect.size * scale;
            rect.anchoredPosition = offset;
            var bounce = UIBounce.AddTo(image.gameObject);
            TitleLogo.ApplyFeel(bounce);
            bounce.HideForIntro(); // the title canvas is lifted above the transition: hide until spawned
            return bounce;
        }
    }
}
