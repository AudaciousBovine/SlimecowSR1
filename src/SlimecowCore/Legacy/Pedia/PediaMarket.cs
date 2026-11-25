using System;
using System.Collections.Generic;
using SlimecowCore.Settings;
using SlimecowCore.UI.Kit;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SlimecowCore.Pedia
{
    // [CHANGED] The device's Market tab (Mistress, step 4, basic): the plort exchange's board. Every plort is listed
    // (an exchange shows them all, Mistress), in the market board's order, as cards: icon, name, today's price with the
    // coin icon, and the change since yesterday (the board's arrows, tinted). "Market closed" while the market is shut.
    // [SOURCE] EconomyDirector decompile: prices update once a day (nextUpdateTime = next hour 0), so
    //          GetChangeInValue = today - yesterday; IsMarketShutdown = first dailyShutdownMins of the day (dynamic modes).
    //          MarketUI decompile: plort order (plorts), arrow sprites (upImg / downImg / unchImg), coin icon (its
    //          PriceEntry prefab), no arrows when the mode's market isn't dynamic. Layout as PediaAchievements.
    // [PERFORMANCE] ~20 cards built one per frame on the first visit per device open; later visits replay the pop-in.
    //               Prices can't change while the device is open (paused): no events, nothing per frame.

    /// <summary>The market panel. Owned by <see cref="PediaWindow"/>.</summary>
    internal sealed class PediaMarket
    {
        private const int Columns = 4;
        private static readonly Vector2 CardSize = new Vector2(340f, 120f);
        private const float CardGap = 12f, CardPadding = 14f, IconSize = 90f;
        private const float NameSize = 22f, PriceSize = 30f, ChangeSize = 22f, CoinSize = 30f, ArrowSize = 26f;
        private const float RowGap = 6f, PriceChangeGap = 18f;
        private const string ActorBundle = "actor", PediaBundle = "pedia";
        private const string TitleKey = "t.plort_market", TitleFallback = "Plort Market";
        private const string ClosedText = "Market closed: today's prices are being set.";

        private readonly RectTransform _panel;
        private readonly TextMeshProUGUI _title, _closed;
        private readonly RectTransform _grid;
        private readonly KitStagger _replay;
        private readonly CanvasGroup _group;
        private KitCascade _cascade;

        // From the game's market board, read once per build (null when no board is loaded: plain fallbacks).
        private Sprite _coin, _up, _down, _same;

        /// <summary>Builds the (hidden) panel filling <paramref name="parent"/>.</summary>
        internal PediaMarket(Transform parent, float padding)
        {
            _panel = Kit.Panel(parent, UiStyle.DevicePanel).rectTransform;
            _panel.name = "Market";
            Kit.Fill(_panel, 0f, 0f, 0f, 0f);
            Kit.Column(_panel, CardGap, new RectOffset((int)padding, (int)padding, (int)padding, (int)padding));

            _title = Kit.Label(_panel, TitleFallback, UiStyle.HeaderSize, UiStyle.DeviceText, TextAlignmentOptions.Center);
            _title.fontStyle = FontStyles.Bold;
            Kit.Layout(_title, preferredHeight: UiStyle.RowHeight);
            _closed = Kit.Label(_panel, ClosedText, UiStyle.BodySize, UiStyle.TrendDown, TextAlignmentOptions.Center);
            Kit.Layout(_closed, preferredHeight: UiStyle.RowHeight);

            var scroll = KitScroll.Create(_panel, background: false, autoHideBar: true, padding: new RectOffset(0, 0, 0, 0), device: true);
            Kit.Layout(scroll.Root, flexibleWidth: 1f).flexibleHeight = 1f;
            _grid = Kit.NewRect(scroll.Content, "Plorts");
            var grid = _grid.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = CardSize;
            grid.spacing = new Vector2(CardGap, CardGap);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = Columns;
            grid.childAlignment = TextAnchor.UpperCenter;
            _replay = KitStagger.AddTo(_grid.gameObject); // replays the pop-in on later visits
            _replay.PlayOnEnable = false;
            _replay.StepSeconds = UiStyle.CascadeStep;

            _group = _panel.gameObject.AddComponent<CanvasGroup>(); // hidden by alpha, as PediaAchievements
            SetVisible(false);
        }

        /// <summary>Shows the panel; the first time per device open the cards cascade in. <paramref name="host"/> runs it.</summary>
        internal void Show(MonoBehaviour host)
        {
            SetVisible(true);
            if (_cascade != null)
            {
                if (!_cascade.Busy) _replay.Play();
                return;
            }
            try
            {
                var econ = SRSingleton<SceneContext>.Instance.EconomyDirector;
                bool dynamic = SRSingleton<SceneContext>.Instance.GameModeConfig.GetModeSettings().plortMarketDynamic;
                _title.text = GameText.Get(PediaBundle, TitleKey, TitleFallback);
                _closed.gameObject.SetActive(econ.IsMarketShutdown());

                var plorts = PlortOrder(econ);
                _cascade = new KitCascade(host);
                foreach (var id in plorts)
                {
                    int? price = econ.GetCurrValue(id);
                    if (!price.HasValue) continue; // not sold in this mode (e.g. Saber in Rush)
                    int change = dynamic ? econ.GetChangeInValue(id) ?? 0 : 0;
                    _cascade.Add(() => Card(id, price.Value, change, dynamic));
                }
            }
            catch (Exception e) { Main.Log.Error("PediaMarket: showing the prices failed: " + e); }
        }

        internal void Hide() => SetVisible(false);

        private void SetVisible(bool visible)
        {
            _group.alpha = visible ? 1f : 0f;
            _group.blocksRaycasts = visible;
        }

        // The market board's order and art; the economy's own list when no board is loaded.
        private List<Identifiable.Id> PlortOrder(EconomyDirector econ)
        {
            var ids = new List<Identifiable.Id>();
            var board = FindBoard();
            if (board != null && board.plorts != null)
            {
                _up = board.upImg; _down = board.downImg; _same = board.unchImg;
                var entry = board.priceEntryPrefab != null ? board.priceEntryPrefab.GetComponent<PriceEntry>() : null;
                _coin = entry != null && entry.coinIcon != null ? entry.coinIcon.sprite : null;
                foreach (var plort in board.plorts) ids.Add(plort.id);
                return ids;
            }
            Main.Log.Warn("PediaMarket: the market board isn't loaded; using the economy's plort list.");
            foreach (var value in econ.baseValueMap)
                if (value.accept != null) ids.Add(value.accept.id);
            return ids;
        }

        private static MarketUI FindBoard()
        {
            MarketUI any = null;
            foreach (var board in Resources.FindObjectsOfTypeAll<MarketUI>())
            {
                if (board.gameObject.scene.IsValid()) return board; // the one in the world
                if (any == null) any = board;                      // a loaded prefab still has the order and art
            }
            return any;
        }

        // One card: icon left; name above, price (coin) and change (arrow + amount) below.
        private GameObject Card(Identifiable.Id id, int price, int change, bool dynamic)
        {
            var card = Kit.Slot(_grid, UiStyle.DeviceCard);
            card.name = "Plort " + id;
            card.raycastTarget = false;
            var rect = card.rectTransform;

            var icon = Image(rect, "Icon", SRSingleton<GameContext>.Instance.LookupDirector.GetIcon(id), IconSize);
            var ir = icon.rectTransform;
            ir.anchorMin = ir.anchorMax = ir.pivot = new Vector2(0f, 0.5f);
            ir.anchoredPosition = new Vector2(CardPadding, 0f);

            float textLeft = CardPadding * 2f + IconSize;
            var name = Kit.Label(rect, PlortName(id), NameSize, UiStyle.DeviceText, TextAlignmentOptions.TopLeft);
            name.fontStyle = FontStyles.Bold;
            name.enableAutoSizing = true;
            name.fontSizeMin = NameSize - 6f;
            name.fontSizeMax = NameSize;
            Kit.Fill(name.rectTransform, textLeft, CardSize.y * 0.55f, CardPadding, CardPadding);

            var row = Kit.NewRect(rect, "Price");
            Kit.Fill(row, textLeft, CardPadding, CardPadding, CardSize.y * 0.45f + RowGap);
            Kit.Row(row, RowGap).childAlignment = TextAnchor.MiddleLeft;
            if (_coin != null) Kit.Layout(Image(row, "Coin", _coin, CoinSize), CoinSize, CoinSize);
            var amount = Kit.Label(row, price.ToString(), PriceSize, UiStyle.DeviceText, TextAlignmentOptions.MidlineLeft);
            amount.fontStyle = FontStyles.Bold;
            if (dynamic) Change(row, change);
            return card.gameObject;
        }

        // Arrow + amount vs yesterday, green up / red down (the board shows the size of the change; the arrow its sign).
        private void Change(Transform row, int change)
        {
            var gap = Kit.NewRect(row, "Gap");
            Kit.Layout(gap, PriceChangeGap, 1f);
            var arrow = change > 0 ? _up : change < 0 ? _down : _same;
            if (arrow != null) Kit.Layout(Image(row, "Trend", arrow, ArrowSize), ArrowSize, ArrowSize);
            var color = change > 0 ? UiStyle.TrendUp : change < 0 ? UiStyle.TrendDown : UiStyle.DeviceText;
            string text = arrow != null ? Math.Abs(change).ToString() : change.ToString("+0;-0;0");
            Kit.Label(row, text, ChangeSize, color, TextAlignmentOptions.MidlineLeft);
        }

        private static Image Image(Transform parent, string name, Sprite sprite, float size)
        {
            var image = Kit.NewRect(parent, name).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            image.rectTransform.sizeDelta = new Vector2(size, size);
            return image;
        }

        // The game's name for the plort ("actor" bundle, l.<id>); the id itself if the text is missing.
        private static string PlortName(Identifiable.Id id)
        {
            string key = id.ToString().ToLowerInvariant();
            return GameText.Get(ActorBundle, "l." + key, key.Replace('_', ' '));
        }
    }
}
