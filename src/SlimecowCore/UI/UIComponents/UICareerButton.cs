using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Slimecow.Core.Lang;
using Slimecow.Core.SaveData;
using Slimecow.Core.SettingsData;

namespace Slimecow.Core.UI
{
    // [CHANGED] 2026-12-01: new (Mistress's Career button; docs/plan.md → "Main menu layout"). A menu bubble two rows tall
    // showing the current Career profile: its icon on the left spanning both rows; row 1 a small "Career Profile" header
    // above the profile's name; row 2 its numbers as icon + number with a tooltip (achievements, saves; more later).
    // Follows the current profile (CareerLibrary.Changed). A component, so other screens (the Load / New Game profile
    // selector) can reuse it; the stat row is shared with the profile cards (UICareerMenu).
    // Icons: Beatrix = Mistress's art; a profile without one = the game's Pink Slime icon; the stat icons are the game's
    // [CHANGED] 2026-12-03: stat icons achieveGold (achievements) and iconSSBlueprints (saves), Mistress's picks.
    // [SOURCE] Mistress's sketch; our UIBubbleButton (restyled at another height), UITooltip.
    // [PERFORMANCE] Built once per menu visit; a refresh (icon, two texts, a folder listing) per profile change.

    /// <summary>The Career button: the current profile's icon, name and numbers.</summary>
    public static class UICareerButton
    {
        private const string Name = "Slimecow Career Button";
        public const float Height = 120f;     // two rows plus spacing (Mistress)
        private const float IconSize = 104f;  // fills the height inside the bubble's padding
        private const float HeaderSize = 18f, NameSize = 32f, StatSize = 20f; // Mistress
        private const float StatIconSize = 26f;
        private const float TextLeft = UIBubbleButton.SidePadding + IconSize + UIBubbleButton.SidePadding;
        private const float TextRight = 24f;  // clear of the round end
        private const float HeaderTop = 10f, HeaderHeight = 22f, NameHeight = 38f, StatsTop = 72f, StatsHeight = 30f;

        /// <summary>
        /// Adds the Career button under <paramref name="parent"/>: a copy of <paramref name="template"/> (a styled menu
        /// bubble, for its look and sounds) at <see cref="Height"/>, calling <paramref name="onClick"/>. Null if the
        /// template is missing (logged).
        /// </summary>
        public static Button Add(Transform parent, Button template, Action onClick)
        {
            if (template == null) { Main.Log.Warn("UICareerButton: no button to copy; no Career button."); return null; }
            var go = UnityEngine.Object.Instantiate(template.gameObject, parent, false);
            go.name = Name;
            foreach (var xlate in go.GetComponentsInChildren<XlateText>(true)) UnityEngine.Object.DestroyImmediate(xlate);
            var label = go.GetComponentInChildren<TMP_Text>(true);
            if (label != null) label.gameObject.SetActive(false); // our own texts below
            RemoveBubble(go.transform);
            var button = go.GetComponent<Button>();
            button.targetGraphic = go.GetComponent<Image>(); // the styled copy pointed at its (removed) shade layer
            button.onClick = new Button.ButtonClickedEvent(); // drops the copied listener
            button.onClick.AddListener(() => onClick?.Invoke());
            UIBubbleButton.Apply(button, Height, UIBubbleButton.TextSize);

            var view = go.AddComponent<View>();
            view.Build((RectTransform)go.transform);
            return button;
        }

        // The copy's bubble layers go, so the bubble is styled again at this height (its round ends stay half-circles).
        private static void RemoveBubble(Transform button)
        {
            var old = new List<GameObject>();
            foreach (Transform child in button) if (child.name.StartsWith("Slimecow Bubble")) old.Add(child.gameObject);
            foreach (var child in old) UnityEngine.Object.DestroyImmediate(child);
        }

        /// <summary>[CHANGED] 2026-12-01 (slice 3b): a profile icon from the game's set: "game:" + its Identifiable id.</summary>
        public const string GameIconPrefix = "game:";

        /// <summary>A profile's icon: its own (ours or the game's), Beatrix's art, or the placeholder (the game's Pink Slime). May be null.</summary>
        public static Sprite IconFor(CareerProfile profile)
        {
            if (profile != null && profile.BuiltIn) return UISpriteLibrary.Get(UISpriteLibrary.IconCareerBeatrix);
            if (profile != null && profile.Icon.StartsWith(GameIconPrefix, StringComparison.Ordinal)
                && Enum.IsDefined(typeof(Identifiable.Id), profile.Icon.Substring(GameIconPrefix.Length)))
                return GameIcon((Identifiable.Id)Enum.Parse(typeof(Identifiable.Id), profile.Icon.Substring(GameIconPrefix.Length)));
            if (profile != null && !string.IsNullOrEmpty(profile.Icon) && UISpriteLibrary.HasBundled(profile.Icon))
                return UISpriteLibrary.Get(profile.Icon);
            return GameIcon(Identifiable.Id.PINK_SLIME);
        }

        private static Sprite GameIcon(Identifiable.Id id)
        {
            var lookup = SRSingleton<GameContext>.Instance?.LookupDirector;
            return lookup != null ? lookup.GetIcon(id) : null;
        }

        // ---- The button's content -----------------------------------------------------------------------------------

        private sealed class View : MonoBehaviour
        {
            private Image _icon;
            private TextMeshProUGUI _name;
            private StatRow _stats;

            internal void Build(RectTransform root)
            {
                _icon = new GameObject("Icon", typeof(RectTransform)).AddComponent<Image>();
                var icon = _icon.rectTransform;
                icon.SetParent(root, false);
                icon.anchorMin = icon.anchorMax = icon.pivot = new Vector2(0f, 0.5f);
                icon.sizeDelta = new Vector2(IconSize, IconSize);
                icon.anchoredPosition = new Vector2(UIBubbleButton.SidePadding, 0f);
                _icon.preserveAspect = true;
                _icon.raycastTarget = false;

                var white = ColorPresetLibrary.Get(ColorPresetLibrary.White);
                var header = Text(root, HeaderSize, white, HeaderTop, HeaderHeight);
                UILanguageText.Set(header, CoreUITexts.CareerHeader);
                _name = Text(root, NameSize, white, HeaderTop + HeaderHeight, NameHeight);
                _name.fontStyle = FontStyles.Bold;

                var row = new GameObject("Stats", typeof(RectTransform)).GetComponent<RectTransform>();
                row.SetParent(root, false);
                Place(row, StatsTop, StatsHeight);
                _stats = StatRow.Add(row, StatIconSize, StatSize, white);

                Refresh();
                CareerLibrary.Changed += Refresh; // removed in OnDestroy (the button is always switched on once)
            }

            private void OnDestroy() => CareerLibrary.Changed -= Refresh;

            private void Refresh()
            {
                try
                {
                    var profile = CareerLibrary.Current;
                    _icon.sprite = IconFor(profile);
                    _icon.enabled = _icon.sprite != null;
                    _name.text = profile.Name;
                    _stats.Show(profile);
                }
                catch (Exception e) { Main.Log.Error("UICareerButton: refreshing failed: " + e); }
            }

            private static TextMeshProUGUI Text(RectTransform root, float size, Color color, float top, float height)
            {
                var text = UILabel.Add(root, "", size, color, TextAlignmentOptions.Left);
                text.raycastTarget = false;
                text.enableAutoSizing = true;
                text.fontSizeMax = size;
                text.fontSizeMin = UIBubbleButton.MinTextSize;
                text.overflowMode = TextOverflowModes.Ellipsis;
                Place(text.rectTransform, top, height);
                return text;
            }

            // A strip right of the icon, top / height measured from the button's top.
            private static void Place(RectTransform rect, float top, float height)
            {
                rect.anchorMin = new Vector2(0f, 1f);
                rect.anchorMax = Vector2.one;
                rect.pivot = new Vector2(0.5f, 1f);
                rect.offsetMin = new Vector2(TextLeft, -(top + height));
                rect.offsetMax = new Vector2(-TextRight, -top);
            }
        }

        // ---- The numbers (shared with the profile cards) ------------------------------------------------------------

        /// <summary>A row of icon + number items with tooltips: achievements, saves.</summary>
        internal sealed class StatRow
        {
            private const float ItemGap = 16f, IconTextGap = 4f;
            private TextMeshProUGUI _achievements, _saves;
            private GameObject _achievementsItem, _savesItem;

            /// <summary>Fills <paramref name="parent"/> (left-aligned, vertically centred).</summary>
            internal static StatRow Add(RectTransform parent, float iconSize, float textSize, Color color)
            {
                var layout = parent.gameObject.AddComponent<HorizontalLayoutGroup>();
                layout.spacing = ItemGap;
                layout.childAlignment = TextAnchor.MiddleLeft;
                layout.childControlWidth = layout.childControlHeight = true;
                layout.childForceExpandWidth = layout.childForceExpandHeight = false;
                var row = new StatRow();
                // [CHANGED] 2026-12-03 (Mistress's picks; were the Gold / Pink Plort placeholders)
                row._achievementsItem = Item(parent, UISpriteLibrary.Get(UISpriteLibrary.IconStatAchievements), iconSize,
                                             textSize, color, out row._achievements);
                row._savesItem = Item(parent, UISpriteLibrary.Get(UISpriteLibrary.IconStatSaves), iconSize, textSize, color,
                                      out row._saves);
                return row;
            }

            /// <summary>Shows <paramref name="profile"/>'s numbers.</summary>
            internal void Show(CareerProfile profile)
            {
                if (CareerStats.Achievements(profile, out int earned, out int total))
                {
                    _achievements.text = earned + "/" + total;
                    UITooltip.SetText(_achievementsItem, CoreUITexts.CareerAchievementsTip.Format(earned, total));
                }
                else
                {
                    _achievements.text = "–";
                    UITooltip.SetText(_achievementsItem, CoreUITexts.CareerAchievementsLater.Value);
                }
                int saves = CareerStats.Saves(profile);
                _saves.text = saves.ToString();
                UITooltip.SetText(_savesItem, CoreUITexts.CareerSavesTip.Format(saves));
            }

            // An icon and its number; the item is the tooltip's hover area (a clear graphic, so the button below still
            // gets the click).
            private static GameObject Item(RectTransform parent, Sprite icon, float iconSize, float textSize, Color color,
                                           out TextMeshProUGUI text)
            {
                var item = new GameObject("Stat", typeof(RectTransform));
                item.transform.SetParent(parent, false);
                var hover = item.AddComponent<Image>();
                hover.color = Color.clear;
                var layout = item.AddComponent<HorizontalLayoutGroup>();
                layout.spacing = IconTextGap;
                layout.childAlignment = TextAnchor.MiddleLeft;
                layout.childControlWidth = layout.childControlHeight = true;
                layout.childForceExpandWidth = layout.childForceExpandHeight = false;

                var image = new GameObject("Icon", typeof(RectTransform)).AddComponent<Image>();
                image.transform.SetParent(item.transform, false);
                image.sprite = icon;
                image.enabled = icon != null;
                image.preserveAspect = true;
                image.raycastTarget = false;
                var size = image.gameObject.AddComponent<LayoutElement>();
                size.minWidth = size.preferredWidth = iconSize;
                size.minHeight = size.preferredHeight = iconSize;

                text = UILabel.Add(item.transform, "", textSize, color, TextAlignmentOptions.Left);
                text.raycastTarget = false;
                return item;
            }
        }
    }
}
