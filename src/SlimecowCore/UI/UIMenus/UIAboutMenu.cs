using System;
using TMPro;
using UnityEngine;
using Slimecow.Core.Lang;
using Slimecow.Core.Foundation;
using Slimecow.Core.SettingsData;

namespace Slimecow.Core.UI
{
    // The About page (Mistress, 2026-11-29; replaces the game's About window, in its layout and size, our look):
    //   [Monomi Park logo]  [credits: one slot card per section, title + names]
    //   copyright / version
    //   footer: [Unity privacy info] [Forum] [Support]
    // The credits, logo and copyright are the game's own (VanillaAbout, translated). Forum / Support are the main menu's
    // links (its ContactPanel, hidden there now). Opens on top of whatever is open (e.g. Options).
    // [CHANGED] 2026-11-29: new. No "Play Credits Sequence" (Mistress: that plays when you beat the game).
    // [SOURCE] About dump 2026-11-29 (layout, sizes); DataPrivacyHandler (the game's privacy button component).
    // [PERFORMANCE] Built per open (one window, ~16 cards); nothing per frame. Labels English for now.

    /// <summary>The About page. Open with <see cref="Open"/>.</summary>
    internal sealed class UIAboutMenu
    {
        /// <summary>The menu's layer id (one at a time).</summary>
        public const string LayerId = "About";
        // [CHANGED] 2026-12-04 (Mistress: a little narrower): 1000 (was the game's 1180)
        private static readonly Vector2 WindowSize = new Vector2(1000f, 800f);
        private const float LogoWidth = 400f;      // the game's
        private const float LogoPadding = 24f;     // clear of the panel's rounded corners (Mistress)
        private const float ColumnGap = 8f;
        private const float InfoLineHeight = 36f;  // copyright / version lines (the game's)
        // [CHANGED] 2026-12-02 (Mistress: they overlapped the Back button): 260 (was 340), like the Mods footer buttons;
        // gap 8 like the Mods footer (was 16).
        private const float ButtonWidth = 260f;
        private const float ButtonGap = 8f;

        // Text (English for now; Features/Localization later).
        // [CHANGED] 2026-12-01: texts in CoreUITexts (core.ui.about.…); the game's own text still wins where it has one.
        private const string PrivacyKey = "b.unity_privacy_info";

        private Color _windowColor;

        /// <summary>Opens the About page on top (or brings it to the front). <paramref name="scaleFrom"/>: a canvas to scale like.</summary>
        public static void Open(Canvas scaleFrom)
        {
            UILayerStack.OpenLayer(LayerId, layer => new UIAboutMenu().Build(layer), scaleFrom);
        }

        private bool Build(UIMenuLayer layer)
        {
            var window = UIWindow.Add(layer.Content, VanillaAbout.Title(CoreUITexts.AboutTitle.Value), WindowSize, layer.Close, footer: true);
            _windowColor = window.Color;

            // [CHANGED] 2026-12-04 (Mistress): the three links sit in the body, under the copyright / version lines (were
            // in the footer, which keeps only Back).
            float infoHeight = 2f * InfoLineHeight;
            float linksHeight = UICapsuleButton.Height;
            var top = NewArea(window.Content, "Top", linksHeight + UIWindow.Padding + infoHeight + UIWindow.Padding, 0f);
            BuildLogo(top);
            BuildCredits(top);
            BuildInfo(window.Content, infoHeight, linksHeight + UIWindow.Padding);
            BuildLinks(window.Content, linksHeight);

            UIBounce.AddIntroOnly(window.Root.gameObject);
            UIStagger.AddTo(window.Root.gameObject).Play();
            Main.Log.Debug("UIAboutMenu: opened.");
            return true;
        }

        // The logo, in a panel on the left.
        private void BuildLogo(RectTransform top)
        {
            var panel = UISpriteImage.Add(top, "Logo Panel", UISpriteLibrary.Panel, UIColorShades.Panel(_windowColor));
            var rect = panel.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = new Vector2(LogoWidth, 0f);
            UIBounce.AddIntroOnly(panel.gameObject);

            var sprite = VanillaAbout.Logo();
            if (sprite == null) return; // logged by VanillaAbout
            var logo = new GameObject("Logo", typeof(RectTransform)).AddComponent<UnityEngine.UI.Image>();
            logo.transform.SetParent(panel.transform, false);
            logo.sprite = sprite;
            logo.preserveAspect = true;
            logo.raycastTarget = false;
            // [CHANGED] 2026-12-04 (Mistress: its square corners poked into the panel's round ones): kept clear of them
            UIStretch.Fill(logo.rectTransform, LogoPadding, LogoPadding, LogoPadding, LogoPadding);
        }

        // The credits: one card per section (title bold, names below), centred.
        private void BuildCredits(RectTransform top)
        {
            var list = UIScrollList.Add(top, _windowColor);
            UIStretch.Fill(list.Root, LogoWidth + ColumnGap, 0f, 0f, 0f);
            foreach (var section in VanillaAbout.Credits())
            {
                var card = UISlotCard.Add(list.Content, _windowColor);
                var title = UILabel.Add(card.transform, section.Title, UIStyle.HeaderSize, UILabel.TextOnLight, TextAlignmentOptions.Center);
                title.fontStyle = FontStyles.Bold;
                title.enableWordWrapping = true;
                if (section.Lines.Count > 0)
                {
                    var names = UILabel.Add(card.transform, string.Join("\n", section.Lines.ToArray()), UIStyle.BodySize,
                                            UILabel.TextOnLight, TextAlignmentOptions.Center);
                    names.enableWordWrapping = true;
                }
                UIBounce.AddIntroOnly(card.gameObject);
            }
        }

        // The copyright and version lines, under the logo and credits (bottom: room left under them, for the links).
        private static void BuildInfo(RectTransform content, float height, float bottom)
        {
            var area = NewArea(content, "Info", bottom, -1f);
            area.anchorMax = new Vector2(1f, 0f);
            area.offsetMax = new Vector2(0f, bottom + height);
            var copyright = UILabel.Add(area, VanillaAbout.Copyright(CoreUITexts.AboutCopyright.Value), UIStyle.BodySize,
                                        UILabel.TextOnDark, TextAlignmentOptions.Center);
            Line(copyright.rectTransform, 1);
            var version = UILabel.Add(area, CoreUITexts.AboutVersion.Format(VanillaTitle.GameVersion()), UIStyle.BodySize,
                                      UILabel.TextOnDark, TextAlignmentOptions.Center);
            Line(version.rectTransform, 0);
        }

        // Line index from the bottom (0 = the lowest), shrinking long text to fit.
        private static void Line(RectTransform rect, int fromBottom)
        {
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.offsetMin = new Vector2(0f, fromBottom * InfoLineHeight);
            rect.offsetMax = new Vector2(0f, (fromBottom + 1) * InfoLineHeight);
            var text = rect.GetComponent<TextMeshProUGUI>();
            text.enableAutoSizing = true;
            text.fontSizeMax = UIStyle.BodySize;
            text.fontSizeMin = UICapsuleButton.MinTextSize;
        }

        // [Unity privacy info] [Forum] [Support], centred along the bottom of the body ([CHANGED] 2026-12-04, Mistress:
        // in the body, not the footer).
        private static void BuildLinks(RectTransform content, float height)
        {
            var pink = ColorPresetLibrary.Get(ColorPresetLibrary.PinkSlime);
            float step = ButtonWidth + ButtonGap;
            var privacy = Button(content, VanillaText.Get(PrivacyKey, CoreUITexts.AboutPrivacy.Value), pink, -step, height, null);
            AddPrivacyHandler(privacy);
            Button(content, CoreUITexts.AboutForum.Value, pink, 0f, height, () => OpenLink(VanillaMainMenu.ForumUrl()));
            Button(content, CoreUITexts.AboutSupport.Value, pink, step, height, () => OpenLink(VanillaMainMenu.SupportUrl()));
        }

        private static UnityEngine.UI.Button Button(RectTransform parent, string text, Color color, float x, float height, Action onClick)
        {
            var button = UICapsuleButton.Add(parent, text, color, new Vector2(ButtonWidth, height), onClick);
            var rect = (RectTransform)button.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f); // x from the body's bottom centre
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(x, 0f);
            return button;
        }

        // The game's own privacy button component, wired like its prefab (it fetches Unity's privacy page and opens it).
        private static void AddPrivacyHandler(UnityEngine.UI.Button button)
        {
            var handler = button.gameObject.AddComponent<DataPrivacyHandler>();
            handler.sourceButton = button;
            button.onClick.AddListener(handler.OpenDataPrivacyUrl);
        }

        private static void OpenLink(string url)
        {
            if (string.IsNullOrEmpty(url)) { Main.Log.Warn("UIAboutMenu: the link wasn't found."); return; }
            Application.OpenURL(url);
            Main.Log.Debug("UIAboutMenu: opened " + url);
        }

        // An area filling content between bottom and top insets (top < 0: none, set by the caller).
        private static RectTransform NewArea(RectTransform parent, string name, float bottom, float top)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(0f, bottom);
            rect.offsetMax = new Vector2(0f, top < 0f ? 0f : -top);
            return rect;
        }
    }
}
