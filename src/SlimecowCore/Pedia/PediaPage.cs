using System;
using SlimecowCore.Settings;
using SlimecowCore.UI.Kit;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Id = PediaDirector.Id;

namespace SlimecowCore.Pedia
{
    // [CHANGED] The device's right panel: an entry's full Slimepedia page (Mistress: "the whole entry, not just the
    // description"). Header = portrait, title, intro; below, a scrolling list of section cards with the same texts and
    // section names vanilla shows, chosen by the entry's vanilla tab:
    //   Tutorials: Instructions (gamepad version when using a gamepad), About.
    //   Slimes: Diet, Favorite, Slimeology, Rancher Risks, Plortonomics.
    //   Resources: Type, Favored By (entry-specific label if any), How To Use (if any), About.
    //   Ranch: About, then each plot upgrade's name and description (if any).
    //   Everything else: About.
    // Locked entries show the "locked" texts, as vanilla. Sections whose text doesn't exist are left out.
    // Later (step 6): module sections from Core's registry; maybe icon chips.
    // [SOURCE] PediaUI decompile (SelectEntry, Populate*Desc: text keys); UI dump of PediaUI (section label keys in the
    //          "ui" bundle: l.instructions, l.about, l.diet, l.favorite, l.biology, l.risks, l.plorts,
    //          l.resource_type, l.how_to_use, l.favored_by).
    // [PERFORMANCE] Per selected entry: a handful of cards built, the previous ones destroyed. Nothing per frame.

    /// <summary>The info panel of the device. Owned by <see cref="PediaWindow"/>.</summary>
    internal sealed class PediaPage
    {
        private const float PortraitSize = 200f;
        private const float TitleMinSize = 26f;
        private const float HeaderGap = 16f;
        private const float CardGap = 12f;
        private const int CardPadding = 18;
        private const float SectionTitleSize = 28f;
        private const float SectionTextSize = 22f;
        private const string Bundle = "pedia";
        private const string UpgradesFallback = "Upgrades";

        private readonly Image _portrait;
        private readonly TextMeshProUGUI _title, _intro;
        private readonly KitScroll _scroll;
        private readonly MessageBundle _text;

        /// <summary>Builds the empty page inside <paramref name="panel"/>.</summary>
        internal PediaPage(RectTransform panel, float padding)
        {
            _text = SRSingleton<GameContext>.Instance.MessageDirector.GetBundle(Bundle);

            _portrait = Kit.NewRect(panel, "Portrait").gameObject.AddComponent<Image>();
            _portrait.preserveAspect = true;
            _portrait.raycastTarget = false;
            var p = _portrait.rectTransform;
            p.anchorMin = p.anchorMax = p.pivot = new Vector2(0f, 1f);
            p.sizeDelta = new Vector2(PortraitSize, PortraitSize);
            p.anchoredPosition = new Vector2(padding, -padding);

            float textLeft = padding * 2f + PortraitSize;
            _title = Kit.Label(panel, "", UiStyle.TitleSize, UiStyle.DeviceText, TextAlignmentOptions.BottomLeft);
            _title.fontStyle = FontStyles.Bold;
            // [CHANGED] Long titles wrap, and shrink if two lines still don't fit (Mistress: "Ranching Basics: …").
            _title.enableWordWrapping = true;
            _title.enableAutoSizing = true;
            _title.fontSizeMin = TitleMinSize;
            _title.fontSizeMax = UiStyle.TitleSize;
            Strip(_title.rectTransform, textLeft, padding, padding, PortraitSize * 0.45f);
            _intro = Kit.Label(panel, "", UiStyle.BodySize, UiStyle.DeviceText, TextAlignmentOptions.TopLeft);
            _intro.fontStyle = FontStyles.Italic;
            _intro.enableWordWrapping = true;
            Strip(_intro.rectTransform, textLeft, padding + PortraitSize * 0.45f + 8f, padding, PortraitSize * 0.55f);

            _scroll = KitScroll.Create(panel, background: false, autoHideBar: true, padding: new RectOffset(0, 0, 0, 0), device: true);
            ((VerticalLayoutGroup)_scroll.Content.GetComponent<VerticalLayoutGroup>()).spacing = CardGap;
            Kit.Fill(_scroll.Root, padding, padding, padding, padding + PortraitSize + HeaderGap);
        }

        /// <summary>Shows <paramref name="entry"/> (null clears the page).</summary>
        internal void Show(PediaEntry entry)
        {
            ClearCards();
            bool has = entry != null;
            _portrait.enabled = has && entry.Icon != null;
            _portrait.sprite = has ? entry.Icon : null;
            _title.text = has ? entry.Name : "";
            _intro.text = has ? Text("m.intro." + entry.TextKey) : "";
            if (!has) return;

            try { BuildSections(entry.Id, entry.TextKey); }
            catch (Exception e) { Main.Log.Error($"PediaPage: building {entry.Id} failed: {e}"); }
            ScrollToTop();
        }

        // ---- Sections (vanilla's, by the entry's vanilla tab) -----------------------------------------------------

        private void BuildSections(Id id, string key)
        {
            if (Array.IndexOf(PediaUI.TUTORIALS_ENTRIES, id) >= 0 && id != Id.SPLASH)
            {
                string gamepad = "m.instructions.gamepad." + key;
                Card("l.instructions", "Instructions",
                     InputDirector.UsingGamepad() && _text.Exists(gamepad) ? Text(gamepad) : Text("m.instructions." + key));
                Card("l.about", "About", Text("m.desc." + key));
            }
            else if (Array.IndexOf(PediaUI.SLIMES_ENTRIES, id) >= 0)
            {
                Card("l.diet", "Diet", Text("m.diet." + key));
                Card("l.favorite", "Favorite", Text("m.favorite." + key));
                Card("l.biology", "Slimeology", Text("m.slimeology." + key));
                Card("l.risks", "Rancher Risks", Text("m.risks." + key));
                Card("l.plorts", "Plortonomics", Text("m.plortonomics." + key));
            }
            else if (Array.IndexOf(PediaUI.RESOURCES_ENTRIES, id) >= 0)
            {
                Card("l.resource_type", "Type", Text("m.resource_type." + key));
                string favoredLabel = _text.Exists("l.favored_by." + key) ? Text("l.favored_by." + key)
                                                                         : GameText.Get("l.favored_by", "Favored By");
                CardWithTitle(favoredLabel, Text("m.favored_by." + key));
                Card("l.how_to_use", "How To Use", Text("m.how_to_use." + key));
                Card("l.about", "About", Text("m.desc." + key));
            }
            else if (Array.IndexOf(PediaUI.RANCH_ENTRIES, id) >= 0)
            {
                Card("l.about", "About", Text("m.desc." + key));
                UpgradesCard(key);
            }
            else Card("l.about", "About", Text("m.desc." + key));
        }

        // A plot's upgrades (vanilla: every LandPlot.Upgrade with a name text for this entry).
        private void UpgradesCard(string key)
        {
            var body = new System.Text.StringBuilder();
            foreach (LandPlot.Upgrade upgrade in Enum.GetValues(typeof(LandPlot.Upgrade)))
            {
                string up = upgrade.ToString().ToLowerInvariant();
                string name = "m.upgrade.name." + key + "." + up;
                if (!_text.Exists(name)) continue;
                if (body.Length > 0) body.Append("\n\n");
                body.Append("<b>").Append(Text(name)).Append("</b>\n").Append(Text("m.upgrade.desc." + key + "." + up));
            }
            CardWithTitle(UpgradesFallback, body.ToString());
        }

        private void Card(string titleKey, string titleFallback, string text) =>
            CardWithTitle(GameText.Get(titleKey, titleFallback), text);

        // A section card: bold title over the wrapped text. Skipped when there's no text.
        private void CardWithTitle(string title, string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            var card = Kit.Slot(_scroll.Content, UiStyle.DeviceCard);
            card.raycastTarget = false;
            Kit.Column(card, 6f, new RectOffset(CardPadding, CardPadding, CardPadding, CardPadding));

            var head = Kit.Label(card.transform, title, SectionTitleSize, UiStyle.DeviceText, TextAlignmentOptions.TopLeft);
            head.fontStyle = FontStyles.Bold;
            var body = Kit.Label(card.transform, text, SectionTextSize, UiStyle.DeviceText, TextAlignmentOptions.TopLeft);
            body.enableWordWrapping = true;
        }

        private void ClearCards()
        {
            foreach (Transform child in _scroll.Content)
            {
                child.gameObject.SetActive(false); // out of this frame's layout; destroyed at the frame's end
                UnityEngine.Object.Destroy(child.gameObject);
            }
        }

        private void ScrollToTop()
        {
            var rect = _scroll.Root.GetComponent<ScrollRect>();
            if (rect == null) return;
            Canvas.ForceUpdateCanvases();
            rect.verticalNormalizedPosition = 1f;
        }

        private string Text(string key) => _text != null && _text.Exists(key) ? _text.Get(key) : "";

        // A top-anchored strip: left inset, distance from the top, right inset, height.
        private static void Strip(RectTransform rect, float left, float top, float right, float height)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 1f);
            rect.offsetMin = new Vector2(left, -top - height);
            rect.offsetMax = new Vector2(-right, -top);
        }
    }
}
