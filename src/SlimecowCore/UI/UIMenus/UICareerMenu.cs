using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Slimecow.Core.Foundation;
using Slimecow.Core.Lang;
using Slimecow.Core.SaveData;
using Slimecow.Core.SettingsData;

namespace Slimecow.Core.UI
{
    // [CHANGED] 2026-12-01: new (Mistress, Career slice 3a; docs/design.md → Career profiles). The Career Profiles menu: a
    // layer window with a card per profile (icon, name, achievements, saves; "Current" on the current one). Clicking a
    // card picks it (Phosphor Core yellow); Select makes it the current profile (Continue / Load and the Career button
    // follow). [CHANGED] 2026-12-01 (slice 3b): Create New opens the New Career Profile window; the menu rebuilds with
    // the new profile picked. [CHANGED] 2026-12-02 (slice 3c, Mistress): clicking a card makes it the current profile
    // straight away (no Select button); Delete (right, greyed for Beatrix) opens the Delete Career Profile window for it.
    // [SOURCE] Our UIModsMenu (list of slot cards, selection colour, entrance); UICareerButton's stat row.
    // [PERFORMANCE] Built once per open: a card per profile, one folder listing each for its save count. A click
    //               recolours two cards and switches the profile (the main menu's save list is read once). Nothing per frame.

    /// <summary>The Career Profiles menu. Open with <see cref="Open"/>.</summary>
    internal sealed class UICareerMenu
    {
        /// <summary>The menu's layer id (one at a time).</summary>
        public const string LayerId = "Career";
        private static readonly Vector2 WindowSize = new Vector2(760f, 640f);
        private const float CardIconSize = 96f;
        private const float CardGap = 12f;
        private const float StatIconSize = 24f;
        private const float FooterButtonWidth = 200f;
        private const float FooterButtonGap = 8f; // [CHANGED] 2026-12-04: between Edit and Delete

        private readonly List<Button> _cards = new List<Button>();
        private readonly List<GameObject> _currentTags = new List<GameObject>();
        private Color _cardColor, _selectedColor;
        private int _selected = -1;
        private UIMenuLayer _layer;
        private Button _delete, _edit;

        /// <summary>Opens the menu on top (or brings it to the front). <paramref name="scaleFrom"/>: a game canvas.</summary>
        public static void Open(Canvas scaleFrom)
        {
            var menu = new UICareerMenu();
            UILayerStack.OpenLayer(LayerId, menu.Build, scaleFrom);
        }

        private bool Build(UIMenuLayer layer)
        {
            var profiles = CareerLibrary.Profiles;
            _layer = layer;
            _cards.Clear();
            _currentTags.Clear();
            _selected = -1;

            var window = UIWindow.Add(layer.Content, CoreUITexts.CareerMenuTitle.Value, WindowSize, layer.Close, footer: true);
            _cardColor = UIColorShades.Row(window.Color);
            _selectedColor = ColorPresetLibrary.Get(ColorPresetLibrary.PhosphorCore);

            var list = UIScrollList.Add(window.Content, window.Color);
            UIStretch.Fill(list.Root);
            AddCreateCard(list.Content, window.Color);
            for (int i = 0; i < profiles.Count; i++) AddCard(list.Content, window.Color, profiles[i], i);
            AddFooter(window.Footer);
            ShowCurrent();

            UIBounce.AddIntroOnly(window.Root.gameObject);
            UIStagger.AddTo(window.Root.gameObject).Play();
            Main.Log.Debug($"UICareerMenu: opened with {profiles.Count} profiles.");
            return true;
        }

        private static int IndexOf(CareerProfile profile)
        {
            var all = CareerLibrary.Profiles;
            for (int i = 0; i < all.Count; i++) if (all[i] == profile) return i;
            return 0;
        }

        // ---- Cards --------------------------------------------------------------------------------------------------

        private void AddCard(Transform parent, Color windowColor, CareerProfile profile, int index)
        {
            var button = UISlotCard.AddButton(parent, windowColor, () => Pick(index));
            _cards.Add(button);

            var row = new GameObject("Row", typeof(RectTransform));
            row.transform.SetParent(button.transform, false);
            var rowLayout = row.AddComponent<HorizontalLayoutGroup>();
            rowLayout.spacing = CardGap;
            rowLayout.childAlignment = TextAnchor.MiddleLeft;
            rowLayout.childControlWidth = rowLayout.childControlHeight = true;
            rowLayout.childForceExpandWidth = false;
            rowLayout.childForceExpandHeight = false;

            var icon = new GameObject("Icon", typeof(RectTransform)).AddComponent<Image>();
            icon.transform.SetParent(row.transform, false);
            icon.sprite = UICareerButton.IconFor(profile);
            icon.enabled = icon.sprite != null;
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            var iconSize = icon.gameObject.AddComponent<LayoutElement>();
            iconSize.minWidth = iconSize.preferredWidth = CardIconSize;
            iconSize.minHeight = iconSize.preferredHeight = CardIconSize;

            var texts = new GameObject("Texts", typeof(RectTransform));
            texts.transform.SetParent(row.transform, false);
            var column = texts.AddComponent<VerticalLayoutGroup>();
            column.childAlignment = TextAnchor.MiddleLeft;
            column.childControlWidth = column.childControlHeight = true;
            column.childForceExpandWidth = column.childForceExpandHeight = false;
            texts.AddComponent<LayoutElement>().flexibleWidth = 1f;

            var nameLine = new GameObject("Name Line", typeof(RectTransform));
            nameLine.transform.SetParent(texts.transform, false);
            var nameLayout = nameLine.AddComponent<HorizontalLayoutGroup>();
            nameLayout.spacing = CardGap;
            nameLayout.childControlWidth = nameLayout.childControlHeight = true;
            nameLayout.childForceExpandWidth = nameLayout.childForceExpandHeight = false;
            var name = UILabel.Add(nameLine.transform, profile.Name, UIStyle.BodySize, UILabel.TextOnLight);
            name.fontStyle = FontStyles.Bold;
            var tag = UILabel.Add(nameLine.transform, CoreUITexts.CareerCurrent.Value, UIStyle.SmallSize, UILabel.TextOnLight);
            _currentTags.Add(tag.gameObject);

            var stats = new GameObject("Stats", typeof(RectTransform)).GetComponent<RectTransform>();
            stats.SetParent(texts.transform, false);
            UICareerButton.StatRow.Add(stats, StatIconSize, UIStyle.SmallSize, UILabel.TextOnLight).Show(profile);
        }

        // [CHANGED] 2026-12-04 (Mistress: Create New is a blank card, always at the top, a big button): a card as tall as
        // a profile card, its text centred; opens New Career Profile (was a footer button).
        // [CHANGED] 2026-12-04 (Mistress): a profile card's layout: her pink plus as its icon, "Create New" bigger.
        private void AddCreateCard(Transform parent, Color windowColor)
        {
            var button = UISlotCard.AddButton(parent, windowColor, OpenCreate);
            var row = new GameObject("Row", typeof(RectTransform));
            row.transform.SetParent(button.transform, false);
            var rowLayout = row.AddComponent<HorizontalLayoutGroup>();
            rowLayout.spacing = CardGap;
            rowLayout.childAlignment = TextAnchor.MiddleLeft;
            rowLayout.childControlWidth = rowLayout.childControlHeight = true;
            rowLayout.childForceExpandWidth = rowLayout.childForceExpandHeight = false;

            var icon = new GameObject("Icon", typeof(RectTransform)).AddComponent<Image>();
            icon.transform.SetParent(row.transform, false);
            icon.sprite = UISpriteLibrary.Get(UISpriteLibrary.IconPlusPink);
            icon.enabled = icon.sprite != null;
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            var iconSize = icon.gameObject.AddComponent<LayoutElement>();
            iconSize.minWidth = iconSize.preferredWidth = iconSize.minHeight = iconSize.preferredHeight = CardIconSize;

            var text = UILabel.Add(row.transform, CoreUITexts.CareerCreateCard.Value, UIStyle.HeaderSize, UILabel.TextOnLight);
            text.fontStyle = FontStyles.Bold;
            text.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        }

        // A click makes the card's profile current (Mistress); refused (logged) off the main menu.
        private void Pick(int index)
        {
            var profiles = CareerLibrary.Profiles;
            if (index < 0 || index >= profiles.Count || !CareerLibrary.Select(profiles[index])) return;
            ShowCurrent();
        }

        // The current profile's card: yellow, "Current"; Delete only for a player's profile.
        private void ShowCurrent()
        {
            int current = IndexOf(CareerLibrary.Current);
            if (_selected >= 0 && _selected < _cards.Count) UIColorShades.ApplyStates(_cards[_selected], _cardColor);
            _selected = current;
            if (current < _cards.Count) UIColorShades.ApplyStates(_cards[current], _selectedColor);
            for (int i = 0; i < _currentTags.Count; i++) _currentTags[i].SetActive(i == current);
            UICapsuleButton.SetInteractable(_delete, !CareerLibrary.Current.BuiltIn); // [CHANGED] 2026-12-02: with its X keycap
            UICapsuleButton.SetInteractable(_edit, !CareerLibrary.Current.BuiltIn);   // [CHANGED] 2026-12-04: Beatrix stays as she is
        }

        // ---- Footer: Delete (right) ([CHANGED] 2026-12-02, Mistress: where Select was) -----------------------------------
        // [CHANGED] 2026-12-02 (Mistress): Delete shows and takes Menu Delete (X). 2026-12-04: Create New is a card now.

        private void AddFooter(RectTransform footer)
        {
            var boom = UIColorRoles.Danger;
            _delete = UICapsuleButton.Add(footer, CoreUITexts.CareerDelete.Value, boom, new Vector2(FooterButtonWidth, 0f), OpenDelete);
            UICapsuleButton.AddKey(_delete, boom, MenuKeyLibrary.Delete, listen: true);
            var rect = (RectTransform)_delete.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 0.5f);
            rect.anchoredPosition = Vector2.zero;

            // [CHANGED] 2026-12-04 (Mistress): Edit, beside Delete (Pink: it changes, it doesn't destroy)
            _edit = UICapsuleButton.Add(footer, CoreUITexts.CareerEdit.Value, UIColorRoles.Edit,
                                        new Vector2(FooterButtonWidth, 0f), OpenEdit);
            var editRect = (RectTransform)_edit.transform;
            editRect.anchorMin = editRect.anchorMax = editRect.pivot = new Vector2(1f, 0.5f);
            editRect.anchoredPosition = new Vector2(-(FooterButtonWidth + FooterButtonGap), 0f);
        }

        private Canvas ScaleFrom => _layer != null ? _layer.ScaleFrom : null;

        private void OpenCreate() => UICareerCreate.Open(ScaleFrom, _ => Rebuild());

        private void OpenDelete() => UICareerDelete.Open(CareerLibrary.Current, ScaleFrom, Rebuild);

        private void OpenEdit() => UILayerStack.Toggle(UICareerCreate.LayerId,
            () => UICareerCreate.OpenEdit(CareerLibrary.Current, ScaleFrom, _ => Rebuild()));

        // After a create / delete: the cards change (the current profile is picked again).
        private void Rebuild()
        {
            if (_layer != null) UILayerStack.Rebuild(_layer);
        }
    }
}
