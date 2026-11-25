using System;
using SlimecowCore.UI.Kit;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SlimecowCore.Pedia
{
    // [CHANGED] The device's Map tab (Mistress): the game's own map, shown inside the device.
    // The live MapUI is borrowed while the tab shows: it is switched on with its own Canvas disabled (hides its frame,
    // title, counts, close button and arrow controls) and only its "Scroll View" (map, fog, clouds, disruption, markers)
    // is moved into our screen. Leaving the tab or closing the device puts everything back and closes the map the
    // game's way. The zone name and key / treasure pod counts are drawn over the map in our style.
    // - Centring on the player and keeping the zoom between opens is vanilla (MapUI.RefreshMap).
    // [SOURCE] Map / MapUI / BaseUI decompiles (OpenMap = SetActive + MapUI.OpenMap; Close = cue + SetActive(false));
    //          UI dump of MapUI (own Canvas + UIInputLocker; Disruption lives inside Scroll View/Viewport/Content).
    // [PERFORMANCE] One reparent each way and one read of four texts per open. While shown, the game's MapUI.Update runs
    //               (scroll / zoom input), exactly as with the vanilla map; nothing of ours per frame.

    /// <summary>The Map tab: borrows the game's map view. Owned by <see cref="PediaWindow"/>.</summary>
    internal sealed class PediaMap
    {
        private const float CardMargin = 16f, CardPadding = 14f, CardGap = 6f, CountIconSize = 40f, CountGap = 8f;

        /// <summary>The map currently borrowed by a device, or null. Read by the Map.CloseMap hook.</summary>
        internal static PediaMap Borrowing { get; private set; }

        private readonly RectTransform _area;
        private readonly TextMeshProUGUI _zone;
        private readonly Count _keys, _pods;

        private MapUI _ui;
        private Canvas _canvas;
        private RectTransform _view;
        private Transform _home;
        private int _homeIndex;
        private Vector2 _anchorMin, _anchorMax, _pivot, _offsetMin, _offsetMax;
        private Vector3 _scale;

        /// <summary>Builds the (hidden) map area filling <paramref name="parent"/>.</summary>
        internal PediaMap(Transform parent)
        {
            _area = Kit.Panel(parent, UiStyle.DevicePanel).rectTransform;
            _area.name = "Map";
            Kit.Fill(_area, 0f, 0f, 0f, 0f);

            // Info card over the map's top-left corner, sized to its content.
            var card = Kit.Panel(_area, UiStyle.MapCard).rectTransform; // [CHANGED] dark blue, like the map's sea (Mistress)
            card.name = "Map Info";
            card.anchorMin = card.anchorMax = card.pivot = new Vector2(0f, 1f);
            card.anchoredPosition = new Vector2(CardMargin, -CardMargin);
            int pad = (int)CardPadding;
            Kit.Column(card, CardGap, new RectOffset(pad, pad, pad, pad));
            var fit = card.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            _zone = Kit.Label(card, "", UiStyle.HeaderSize, UiStyle.TextLight, TextAlignmentOptions.Left);
            _zone.fontStyle = FontStyles.Bold;
            _keys = new Count(card, "Keys");
            _pods = new Count(card, "Treasure Pods");
            card.SetAsLastSibling(); // above the borrowed view

            _area.gameObject.SetActive(false);
        }

        /// <summary>True while the game's map is shown here.</summary>
        internal bool IsBorrowed => _view != null;

        /// <summary>Shows the tab and borrows the game's map. False (and the tab hidden) if the map isn't available.</summary>
        internal bool Show()
        {
            if (_view != null) { _area.gameObject.SetActive(true); return true; }
            var map = SRSingleton<Map>.Instance;
            if (map == null || map.mapUI == null || map.mapUI.scrollRect == null)
            {
                Main.Log.Warn("PediaMap: the game's map isn't available here.");
                return false;
            }
            try
            {
                _area.gameObject.SetActive(true);
                _ui = map.mapUI;
                _canvas = _ui.GetComponent<Canvas>();
                if (_canvas != null) _canvas.enabled = false; // its frame and widgets stay hidden
                _ui.gameObject.SetActive(true);                // as Map.OpenMap does
                Borrow((RectTransform)_ui.scrollRect.transform);
                Borrowing = this;
                _ui.OpenMap();                                 // the game's cue, fog reveal, markers, centring
                ReadInfo();
                return true;
            }
            catch (Exception e)
            {
                Main.Log.Error("PediaMap: borrowing the game's map failed: " + e);
                Hide();
                return false;
            }
        }

        /// <summary>Hides the tab and gives the map back to the game (closed). Safe to call any time.</summary>
        internal void Hide()
        {
            _area.gameObject.SetActive(false);
            if (Borrowing == this) Borrowing = null;
            if (_ui == null) return;
            try
            {
                if (_view != null && _home != null) Return();
                if (_canvas != null) _canvas.enabled = true;
                if (_ui.gameObject.activeSelf) _ui.Close(); // the game's close: cue, reveals cleared, switched off
            }
            catch (Exception e) { Main.Log.Error("PediaMap: giving the map back failed: " + e); }
            finally
            {
                _view = null;
                _ui = null;
                _canvas = null;
            }
        }

        // Moves the map's scroll view into our area (stretched); remembers where it was.
        private void Borrow(RectTransform view)
        {
            _view = view;
            _home = view.parent;
            _homeIndex = view.GetSiblingIndex();
            _anchorMin = view.anchorMin; _anchorMax = view.anchorMax; _pivot = view.pivot;
            _offsetMin = view.offsetMin; _offsetMax = view.offsetMax; _scale = view.localScale;

            view.SetParent(_area, false);
            view.SetAsFirstSibling(); // under the info card
            view.localScale = Vector3.one;
            view.pivot = new Vector2(0.5f, 0.5f);
            Kit.Fill(view, 0f, 0f, 0f, 0f);
        }

        private void Return()
        {
            _view.SetParent(_home, false);
            _view.SetSiblingIndex(_homeIndex);
            _view.anchorMin = _anchorMin; _view.anchorMax = _anchorMax; _view.pivot = _pivot;
            _view.offsetMin = _offsetMin; _view.offsetMax = _offsetMax; _view.localScale = _scale;
        }

        // The zone name and counts the game just set in RefreshMap (its lines are switched off when not relevant).
        private void ReadInfo()
        {
            _zone.text = _ui.currentLocationNameText != null ? _ui.currentLocationNameText.text : "";
            _keys.Set(_ui.keyCountLine, _ui.keyCount);
            _pods.Set(_ui.treasurePodCountLine, _ui.treasurePodCount);
        }

        /// <summary>One count line: the game's icon + "x / y".</summary>
        private sealed class Count
        {
            private readonly GameObject _row;
            private readonly Image _icon;
            private readonly TextMeshProUGUI _text;

            internal Count(Transform parent, string name)
            {
                var row = Kit.NewRect(parent, name);
                Kit.Row(row, CountGap).childAlignment = TextAnchor.MiddleLeft;
                _icon = Kit.NewRect(row, "Icon").gameObject.AddComponent<Image>();
                _icon.preserveAspect = true;
                _icon.raycastTarget = false;
                Kit.Layout(_icon, CountIconSize, CountIconSize);
                _text = Kit.Label(row, "", UiStyle.BodySize, UiStyle.TextLight, TextAlignmentOptions.Left);
                _row = row.gameObject;
                _row.SetActive(false);
            }

            // Shown only when the game shows its line; the icon is the game's own (map_counter_*).
            internal void Set(GameObject line, TMP_Text amount)
            {
                bool shown = line != null && amount != null && line.activeSelf;
                _row.SetActive(shown);
                if (!shown) return;
                _text.text = amount.text;
                if (_icon.sprite != null) return;
                var gameIcon = line.GetComponentInChildren<Image>(true);
                if (gameIcon != null) _icon.sprite = gameIcon.sprite;
            }
        }
    }
}
