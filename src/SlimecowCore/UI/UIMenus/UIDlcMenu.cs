using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Slimecow.Core.Lang;
using Slimecow.Core.Foundation;
using Slimecow.Core.SettingsData;

namespace Slimecow.Core.UI
{
    // The Manage DLC window (Mistress, 2026-11-29; replaces the game's, in its layout and size, our look):
    //   left: a card per DLC item (icon + name; greyed when its pack isn't owned; selected = Phosphor Core yellow)
    //   right: the item's picture, name, description and "Included in <pack>" (packs with several items)
    //   under it: View in Store (Pink) or Installed (dimmed, not clickable)
    // It refreshes the packs when it opens ("Loading…" meanwhile) and when the game window gets focus back (e.g. from
    // the store). Opens on top of whatever is open (e.g. Options).
    // [CHANGED] 2026-11-29: new; the game's DLCManageUI functions (VanillaDlc).
    // [SOURCE] DLCManageUI decompile (refresh, items, buttons, OnApplicationFocus); Mistress's screenshot (layout).
    // [PERFORMANCE] One refresh per open / focus (the game's async call), then a handful of cards. Nothing per frame.

    /// <summary>The Manage DLC window. Open with <see cref="Open"/>.</summary>
    internal sealed class UIDlcMenu
    {
        /// <summary>The menu's layer id (one at a time).</summary>
        public const string LayerId = "Manage DLC";
        // [CHANGED] 2026-12-04 (Mistress): the Options window's height (was the game's 950)
        // [CHANGED] 2026-12-04 (Mistress: not that wide): 960 (was 1130), the list 380 (was 440)
        private static readonly Vector2 WindowSize = new Vector2(960f, 720f);
        private const float ListWidth = 380f;
        private const float ColumnGap = 8f;
        private const float CardIconSize = 48f;
        private const float PictureHeight = 340f;
        private const float IncludedIconSize = 56f;
        private const float ButtonWidth = 260f;
        private const float MinLoadingSeconds = 0.25f; // the game's MIN_LOADING_TIME
        private static readonly Color NotOwnedText = new Color(0f, 0f, 0f, 0.4f); // greyed, like the game's

        // Text (English fallbacks; the game's own keys first).
        // [CHANGED] 2026-12-01: texts in CoreUITexts (core.ui.dlc.…); the game's own text still wins where it has one.

        private Color _windowColor, _cardColor, _selectedColor;
        private UIMenuLayer _layer;
        private UIScrollList _list;
        private RectTransform _info, _infoRoot;
        private Image _picture, _includedIcon;
        private TextMeshProUGUI _name, _description, _included, _loading;
        private GameObject _includedLine;
        private Button _action;
        private TextMeshProUGUI _actionText;
        private readonly List<Button> _cards = new List<Button>();
        private List<VanillaDlcItem> _items = new List<VanillaDlcItem>();
        private int _selected = -1;

        /// <summary>Opens the window on top (or brings it to the front). <paramref name="scaleFrom"/>: a canvas to scale like.</summary>
        public static void Open(Canvas scaleFrom)
        {
            UILayerStack.OpenLayer(LayerId, layer => new UIDlcMenu().Build(layer), scaleFrom);
        }

        private bool Build(UIMenuLayer layer)
        {
            _layer = layer;
            var window = UIWindow.Add(layer.Content, VanillaDlc.Title(CoreUITexts.DlcTitle.Value), WindowSize, layer.Close, footer: true);
            _windowColor = window.Color;
            _cardColor = UIColorShades.Row(_windowColor);
            _selectedColor = ColorPresetLibrary.Get(ColorPresetLibrary.PhosphorCore);

            _list = UIScrollList.Add(window.Content, _windowColor);
            UIStretch.Fill(_list.Root, 0f, 0f, 0f, 0f);
            _list.Root.anchorMax = new Vector2(0f, 1f);
            _list.Root.offsetMax = new Vector2(ListWidth, 0f);
            BuildInfo(window.Content);
            BuildAction(window.Footer);
            _loading = UILabel.Add(window.Content, CoreUITexts.DlcLoading.Value, UIStyle.HeaderSize, UILabel.TextOnDark, TextAlignmentOptions.Center);
            UIStretch.Fill(_loading.rectTransform);

            layer.gameObject.AddComponent<FocusWatcher>().Owner = this;
            UIBounce.AddIntroOnly(window.Root.gameObject);
            UIStagger.AddTo(window.Root.gameObject).Play();
            Refresh();
            return true;
        }

        // ---- Right: the selected item -------------------------------------------------------------------------------

        private void BuildInfo(RectTransform content)
        {
            var scroll = UIScrollList.Add(content, _windowColor, autoHideBar: true);
            UIStretch.Fill(scroll.Root, ListWidth + ColumnGap, 0f, 0f, 0f);
            _info = scroll.Content;
            _infoRoot = scroll.Root;

            var card = UISlotCard.Add(_info, _windowColor);
            _picture = new GameObject("Picture", typeof(RectTransform)).AddComponent<Image>();
            _picture.transform.SetParent(card.transform, false);
            _picture.preserveAspect = true;
            _picture.raycastTarget = false;
            var size = _picture.gameObject.AddComponent<LayoutElement>();
            size.minHeight = size.preferredHeight = PictureHeight;
            _name = UILabel.Add(card.transform, "", UIStyle.HeaderSize, UILabel.TextOnLight, TextAlignmentOptions.Center);
            _name.fontStyle = FontStyles.Bold;
            _name.enableWordWrapping = true;
            _description = UILabel.Add(card.transform, "", UIStyle.BodySize, UILabel.TextOnLight, TextAlignmentOptions.Center);
            _description.fontStyle = FontStyles.Italic;
            _description.enableWordWrapping = true;

            // "Included in <pack>" with the pack's icon. [CHANGED] 2026-12-04 (Mistress: every piece of information is in a
            // slot; the text was cut off): its own light card, the text wrapping beside the icon.
            var includedCard = UISlotCard.Add(_info, _windowColor);
            var line = new GameObject("Included", typeof(RectTransform));
            line.transform.SetParent(includedCard.transform, false);
            var row = line.AddComponent<HorizontalLayoutGroup>();
            row.spacing = UIBubbleButton.IconTextGap * 2f;
            row.childAlignment = TextAnchor.MiddleLeft;
            row.childControlWidth = row.childControlHeight = true;
            row.childForceExpandWidth = row.childForceExpandHeight = false;
            _includedIcon = new GameObject("Icon", typeof(RectTransform)).AddComponent<Image>();
            _includedIcon.transform.SetParent(line.transform, false);
            _includedIcon.preserveAspect = true;
            var iconSize = _includedIcon.gameObject.AddComponent<LayoutElement>();
            iconSize.minWidth = iconSize.preferredWidth = iconSize.minHeight = iconSize.preferredHeight = IncludedIconSize;
            _included = UILabel.Add(line.transform, "", UIStyle.BodySize, UILabel.TextOnLight, TextAlignmentOptions.Left);
            _included.fontStyle = FontStyles.Italic;
            _included.enableWordWrapping = true;
            _included.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f; // the rest of the card's width, wrapping
            _includedLine = includedCard.gameObject;
            UIBounce.AddIntroOnly(includedCard.gameObject);
            UIBounce.AddIntroOnly(card.gameObject);
        }

        // View in Store / Installed, centred in the footer.
        private void BuildAction(RectTransform footer)
        {
            _action = UICapsuleButton.Add(footer, CoreUITexts.DlcViewInStore.Value, ColorPresetLibrary.Get(ColorPresetLibrary.PinkSlime),
                                          new Vector2(ButtonWidth, 0f), ShowInStore);
            var rect = (RectTransform)_action.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            _actionText = _action.GetComponentInChildren<TextMeshProUGUI>();
        }

        // ---- Refresh ------------------------------------------------------------------------------------------------

        private void Refresh()
        {
            if (_layer == null) return;
            _layer.StartCoroutine(RefreshAsync());
        }

        // The game's way: loading (at least a moment), ask the platform, then list the items again.
        private IEnumerator RefreshAsync()
        {
            float until = Time.unscaledTime + MinLoadingSeconds;
            ShowLoading(true);
            yield return VanillaDlc.Refresh();
            while (Time.unscaledTime < until) yield return null;
            try
            {
                _items = VanillaDlc.Items();
                BuildCards();
                Select(FirstOwned());
            }
            catch (System.Exception e) { Main.Log.Error("UIDlcMenu: listing the DLC failed: " + e); }
            ShowLoading(false);
            Main.Log.Debug($"UIDlcMenu: {_items.Count} DLC items.");
        }

        private void ShowLoading(bool on)
        {
            _loading.gameObject.SetActive(on);
            _list.Root.gameObject.SetActive(!on);
            _infoRoot.gameObject.SetActive(!on);
            _action.gameObject.SetActive(!on);
        }

        // ---- Left: the items ----------------------------------------------------------------------------------------

        private void BuildCards()
        {
            for (int i = _list.Content.childCount - 1; i >= 0; i--) Object.Destroy(_list.Content.GetChild(i).gameObject);
            _cards.Clear();
            _selected = -1;
            for (int i = 0; i < _items.Count; i++)
            {
                int index = i;
                var item = _items[i];
                var card = UISlotCard.AddButton(_list.Content, _windowColor, () => Select(index));
                card.interactable = item.Owned;
                var line = new GameObject("Line", typeof(RectTransform));
                line.transform.SetParent(card.transform, false);
                var row = line.AddComponent<HorizontalLayoutGroup>();
                row.spacing = UIBubbleButton.IconTextGap * 2f;
                row.childAlignment = TextAnchor.MiddleLeft;
                row.childControlWidth = row.childControlHeight = true;
                row.childForceExpandWidth = row.childForceExpandHeight = false;
                var icon = new GameObject("Icon", typeof(RectTransform)).AddComponent<Image>();
                icon.transform.SetParent(line.transform, false);
                icon.sprite = item.Icon;
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                var size = icon.gameObject.AddComponent<LayoutElement>();
                size.minWidth = size.preferredWidth = size.minHeight = size.preferredHeight = CardIconSize;
                var name = UILabel.Add(line.transform, item.Name, UIStyle.BodySize,
                                       item.Owned ? UILabel.TextOnLight : NotOwnedText, TextAlignmentOptions.Left);
                name.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                _cards.Add(card);
            }
        }

        private int FirstOwned()
        {
            for (int i = 0; i < _items.Count; i++) if (_items[i].Owned) return i;
            return _items.Count > 0 ? 0 : -1;
        }

        private void Select(int index)
        {
            if (index < 0 || index >= _items.Count) return;
            if (_selected >= 0 && _selected < _cards.Count) UIColorShades.ApplyStates(_cards[_selected], _cardColor);
            _selected = index;
            UIColorShades.ApplyStates(_cards[index], _selectedColor);

            var item = _items[index];
            _picture.sprite = item.Picture != null ? item.Picture : item.Icon;
            _picture.enabled = _picture.sprite != null;
            _name.text = item.Name;
            _description.text = item.Description;
            _includedLine.SetActive(item.IncludedIn != null);
            if (item.IncludedIn != null)
            {
                _included.text = item.IncludedIn;
                _includedIcon.sprite = item.PackageIcon;
                _includedIcon.enabled = item.PackageIcon != null;
            }
            // Installed: dimmed and not clickable; otherwise its store page.
            _actionText.text = item.Installed ? VanillaText.Get(VanillaDlc.InstalledKey, CoreUITexts.DlcInstalled.Value)
                                              : VanillaText.Get(VanillaDlc.ViewInStoreKey, CoreUITexts.DlcViewInStore.Value);
            _action.interactable = !item.Installed;
        }

        private void ShowInStore()
        {
            if (_selected < 0 || _selected >= _items.Count) return;
            VanillaDlc.ShowInStore(_items[_selected].Package);
            Main.Log.Debug("UIDlcMenu: opened the store page of " + _items[_selected].Package);
        }

        // The game window got focus back (e.g. from the store): refresh, as the game's window does.
        private sealed class FocusWatcher : MonoBehaviour
        {
            internal UIDlcMenu Owner;
            private void OnApplicationFocus(bool focus) { if (focus && Owner != null) Owner.Refresh(); }
        }
    }
}
