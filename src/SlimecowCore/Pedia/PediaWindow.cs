using System;
using SlimecowCore.UI;
using SlimecowCore.UI.Kit;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SlimecowCore.Pedia
{
    // [CHANGED] The rancher's interface device (Mistress's Slimepedia design, status/Slimepedia.md): a yellow device
    // frame (UI_Frame_Boxy) holding one blue glowing screen (UI_Frame_BoxyGlow); on the screen our usual panels in blue:
    // left = filter chips above an entry grid (PediaGrid), right = the entry's info. Category tabs (icon buttons: Boxy
    // orange, hover BoxyGlow green, pressed / open dark green) along the bottom, centred.
    // - The game's own UIInputLocker is added, as on vanilla's Slimepedia prefab: it locks gameplay input while open.
    // - Esc (the game's cancel), Menu Back or the Slimepedia key closes it; the frame can be dragged by its top strip.
    // - Opens on the category / entry the game asks for (e.g. a "new entry" popup); the plain Slimepedia key asks for
    //   BASICS, which opens the category used last this session instead.
    // [SOURCE] UI dump of vanilla's PediaUI(Clone) (Canvas sorting 20, UIInputLocker); BaseUI / PediaUI decompiles.
    // [PERFORMANCE] Built on open; a category switch rebuilds the grid (PediaGrid). Per frame while open: key checks.

    /// <summary>The device window. Opened by <see cref="SlimepediaFeature"/> via <see cref="Open"/>.</summary>
    internal sealed class PediaWindow : BaseUI
    {
        /// <summary>The device's top-level categories (Mistress's order).</summary>
        internal enum Category { Codex, Gadgets, Info, Market, Achievements, Map } // [CHANGED] Achievements (Mistress)

        private const string WindowName = "Slimecow Slimepedia";
        private static readonly Vector2 WindowSize = new Vector2(1600f, 1000f); // [CHANGED] taller: room for the header
        private static readonly string[] CategoryLabels = { "Codex", "Gadgets", "Info", "Market", "Achievements", "Map" };
        private static readonly string[] CategoryIcons =
            { UiSprites.PediaTabCodex, UiSprites.PediaTabGadgets, UiSprites.PediaTabInfo, UiSprites.PediaTabMarket,
              UiSprites.PediaTabAchievements, UiSprites.PediaTabMap };
        private const float Inset = 34f;            // frame edge (art margin + lip) to content
        private const float BottomInset = 30f;      // [CHANGED] was 48: less empty space under the tabs (Mistress)
        private static readonly Vector2 TabSize = new Vector2(110f, 84f); // [CHANGED] icon tabs
        private const float TabCorners = 1f, TabIconInset = 12f;
        private const float TabGap = -4f;           // [CHANGED] tight (Mistress); the art's transparent edge adds ~14
        private const float ScreenGap = 16f;        // screen ↔ tab row / header
        private const float HeaderHeight = 80f;     // [CHANGED] Slimepedia logo (Mistress)
        private const float TabsGap = 4f;           // [CHANGED] screen ↔ tabs: the art edges already add space (Mistress)
        private const string LogoSprite = "slimepedia_logo"; // the game's, on its Slimepedia prefab (UI dump)
        private const string LogoFallback = "SLIMEPEDIA";
        private const float ScreenPadding = 30f;    // screen edge (art margin + glow) to its panels
        private const float PanelGap = 16f;
        private const float ListPanelWidth = 600f;  // filters + entry grid
        private const float PanelPadding = 20f;     // panel edge to its content

        /// <summary>The open device, or null.</summary>
        internal static PediaWindow Current { get; private set; }

        private static Category _lastCategory = Category.Codex; // reopened by the plain Slimepedia key (this session)

        private readonly KitFrameButton[] _tabs = new KitFrameButton[CategoryLabels.Length];
        private Category _category;
        private PediaGrid _grid;
        private RectTransform _listPanel;
        private TextMeshProUGUI _placeholder; // Market / Map until steps 4–5
        private PediaPage _page;
        private RectTransform _infoPanel;
        private PediaAchievements _achievements; // [CHANGED]
        private GameObject _hints; // [CHANGED] filter click hints (bottom left)
        private MenuKey _back;
        private MenuKey _pediaKey; // the Slimepedia key closes it too (Mistress)

        /// <summary>Opens the device at <paramref name="id"/> (reuses an open one). Null if it couldn't be built.</summary>
        internal static PediaWindow Open(PediaDirector.Id id)
        {
            if (Current != null) return Current;
            var root = new GameObject(WindowName);
            root.SetActive(false); // components first, then Awake / OnEnable
            SettingsWindow.SetupCanvas(root);
            root.AddComponent<UIInputLocker>(); // the game's own input lock, as on its Slimepedia
            var window = root.AddComponent<PediaWindow>();
            window._back = new MenuKey(MenuKeys.Back);
            // Read as a MenuKey: the game's gameplay actions (incl. pedia) are locked while the device is open.
            // ignoreHeld: the key press that opened it must not close it straight away.
            window._pediaKey = new MenuKey(SRInput.Actions.pedia, ignoreHeld: true);
            window.Build(root.transform);
            Current = window;
            root.SetActive(true);

            bool plainKey = id == PediaDirector.DEFAULT_PEDIA_ENTRY; // the key asks for BASICS: reopen the last category
            window.Show(plainKey ? _lastCategory : PediaCatalog.CategoryOf(id), plainKey ? (PediaDirector.Id?)null : id);

            return window;
        }

        public override void OnDestroy()
        {
            if (Current == this) Current = null;
            base.OnDestroy();
        }

        // Esc (the game's cancel), Menu Back or the Slimepedia key closes, as in our other windows. Replaces BaseUI.Update.
        public override void Update()
        {
            bool back = _back != null && _back.WasPressed(); // read every frame: MenuKey tracks the previous frame
            bool pedia = _pediaKey != null && _pediaKey.WasPressed();
            bool cancel = SRInput.PauseActions.cancel.WasPressed;
            if ((back || pedia || cancel) && !MenuKeys.TypingInTextField()) Close();
        }

        public override bool Closeable() => true; // public: the publicizer exposes BaseUI's

        // ---- Layout -----------------------------------------------------------------------------------------------

        private void Build(Transform root)
        {
            var frame = Kit.Picture(root, "Device", UiSprites.FrameBoxy, UiStyle.DeviceYellow, UiStyle.CornersBoxy).rectTransform;
            frame.sizeDelta = WindowSize;
            frame.GetComponent<Image>().raycastTarget = true; // blocks clicks to whatever is behind
            frame.gameObject.AddComponent<KitDraggable>();
            // [CHANGED] Pulled in by the Boxy art's transparent edge, so it sits on the visible corner (Mistress).
            float edge = UiStyle.BoxyArtMargin / UiStyle.CornersBoxy;
            KeyCap.CloseKey(frame, Close, new Vector2(-edge, -edge));

            var body = Kit.NewRect(frame, "Body");
            Kit.Fill(body, Inset, BottomInset, Inset, Inset);
            BuildTabs(body);
            BuildHeader(body);
            _hints = BuildHints(body);

            // Mistress's layout: one blue glowing screen above the tabs; our usual panels (blue) inside it.
            var screen = Kit.Picture(body, "Screen", UiSprites.FrameBoxyGlow, UiStyle.DeviceScreen, UiStyle.CornersBoxy).rectTransform;
            Kit.Fill(screen, 0f, TabSize.y + TabsGap, 0f, HeaderHeight + ScreenGap);
            var panels = Kit.NewRect(screen, "Panels");
            Kit.Fill(panels, ScreenPadding, ScreenPadding, ScreenPadding, ScreenPadding);

            _listPanel = Panel(panels, "List", true);
            _grid = new PediaGrid(this, _listPanel, PanelPadding, ShowEntry);
            _placeholder = Kit.Label(panels, "", UiStyle.HeaderSize, UiStyle.TextDark, TextAlignmentOptions.Center);
            Kit.Fill(_placeholder.rectTransform, 0f, 0f, 0f, 0f);
            _infoPanel = Panel(panels, "Info", false);
            _page = new PediaPage(_infoPanel, PanelPadding); // step 3: the full page
            _achievements = new PediaAchievements(panels, PanelPadding); // [CHANGED] whole-screen achievements
        }

        // Category tabs along the bottom, centred (Mistress): icon buttons, the open one shown pressed.
        private void BuildTabs(Transform body)
        {
            var row = Kit.NewRect(body, "Categories");
            row.anchorMin = Vector2.zero;
            row.anchorMax = new Vector2(1f, 0f);
            row.pivot = new Vector2(0.5f, 0f);
            row.offsetMin = Vector2.zero;
            row.offsetMax = new Vector2(0f, TabSize.y);
            Kit.Row(row, TabGap).childAlignment = TextAnchor.MiddleCenter;

            var normal = new KitFrameButton.Look(UiSprites.FrameBoxy, UiStyle.FrameOrange);
            var hover = new KitFrameButton.Look(UiSprites.FrameBoxyGlow, UiStyle.FrameHover);
            var pressed = new KitFrameButton.Look(UiSprites.FrameBoxy, UiStyle.FramePressed);
            // [CHANGED] Map sits on its own at the right end of the bar (Mistress); the others stay centred.
            var mapSlot = Kit.NewRect(body, "Map Tab");
            mapSlot.anchorMin = mapSlot.anchorMax = mapSlot.pivot = new Vector2(1f, 0f);
            mapSlot.sizeDelta = TabSize;
            Kit.Row(mapSlot, 0f);

            var categories = (Category[])Enum.GetValues(typeof(Category));
            for (int i = 0; i < categories.Length; i++)
            {
                var category = categories[i];
                var parent = category == Category.Map ? mapSlot : row;
                var tab = KitFrameButton.Create(parent, "Tab " + CategoryLabels[i], UiSprites.Get(CategoryIcons[i]), TabSize,
                                                normal, hover, pressed, TabCorners, TabIconInset, CategoryLabels[i]);
                tab.Clicked += button =>
                {
                    if (button != PointerEventData.InputButton.Left) return;
                    if (category == Category.Map) OpenMap(); // [CHANGED] a button that leaves for the map
                    else Show(category, null);
                };
                _tabs[i] = tab;
            }
        }

        // [CHANGED] The Slimepedia logo across the top (Mistress): the game's own sprite, found on its Slimepedia prefab;
        // the word in our title style if it can't be found.
        private static void BuildHeader(Transform body)
        {
            var header = Kit.NewRect(body, "Header");
            header.anchorMin = new Vector2(0f, 1f);
            header.anchorMax = Vector2.one;
            header.pivot = new Vector2(0.5f, 1f);
            header.offsetMin = new Vector2(0f, -HeaderHeight);
            header.offsetMax = Vector2.zero;

            var logo = GameLogo();
            if (logo != null)
            {
                var image = Kit.NewRect(header, "Logo").gameObject.AddComponent<Image>();
                image.sprite = logo;
                image.preserveAspect = true;
                image.raycastTarget = false;
                Kit.Fill(image.rectTransform, 0f, 0f, 0f, 0f);
                return;
            }
            Main.Log.Warn("PediaWindow: the game's Slimepedia logo wasn't found; showing the word instead.");
            var title = Kit.Label(header, LogoFallback, UiStyle.TitleSize, UiStyle.TextDark, TextAlignmentOptions.Center);
            title.fontStyle = FontStyles.Bold;
            Kit.Fill(title.rectTransform, 0f, 0f, 0f, 0f);
        }

        private static Sprite GameLogo()
        {
            var prefab = SRSingleton<SceneContext>.Instance.PediaDirector.pediaPanelPrefab;
            if (prefab == null) return null;
            foreach (var image in prefab.GetComponentsInChildren<Image>(true))
                if (image.sprite != null && image.sprite.name == LogoSprite) return image.sprite;
            return null;
        }

        // ---- Filter hints ([CHANGED] Mistress: bottom left, beside the tabs) ------------------------------------------
        // Each hint = the input (mouse button icon, Shift keycap) + Mistress's symbol for what it does, with a tooltip.
        // [SOURCE] Kit mouse icons (UiSprites.Mouse*), KeyCap, Mistress's Icon_Pedia_Hint_* art.
        // Sized to fit left of the centred tabs (~470 wide at 1600).
        // [CHANGED] Bigger, pairs closer together (the icons' own transparent edges already leave space; Mistress).
        private const float HintMouseSize = 52f, HintIconSize = 42f, HintInnerGap = -6f, HintGap = 14f;
        private const string ShiftLabel = "Shift";

        private static GameObject BuildHints(Transform body)
        {
            var row = Kit.NewRect(body, "Filter Hints");
            row.anchorMin = row.anchorMax = row.pivot = Vector2.zero;
            row.sizeDelta = new Vector2(0f, TabSize.y);
            Kit.Row(row, HintGap).childAlignment = TextAnchor.MiddleLeft;
            var fit = row.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;

            Hint(row, null, UiSprites.MouseLeft, UiSprites.PediaHintContains, "Left click: must contain (replaces the selection)");
            Hint(row, null, UiSprites.MouseMiddle, UiSprites.PediaHintIncludes, "Middle click: may include (replaces the selection)");
            Hint(row, null, UiSprites.MouseRight, UiSprites.PediaHintExclude, "Right click: hide / show");
            // [CHANGED] Shift works with any click, so no mouse button here (Mistress).
            Hint(row, ShiftLabel, null, UiSprites.PediaHintAdd, "Shift + Click: Add Filter");
            return row.gameObject;
        }

        private static void Hint(Transform row, string key, string mouse, string symbol, string tooltip)
        {
            var hint = Kit.NewRect(row, "Hint");
            Kit.Row(hint, HintInnerGap).childAlignment = TextAnchor.MiddleLeft;
            Kit.HitArea(hint); // the tooltip covers the whole pair
            if (key != null)
            {
                var cap = KeyCap.Create(hint, key, KeyCapSize.Small, UiStyle.TabIdle, UiStyle.TextDark);
                var size = ((RectTransform)cap.transform).sizeDelta;
                Kit.Layout(cap, size.x, size.y);
            }
            if (mouse != null) HintImage(hint, mouse, HintMouseSize);
            HintImage(hint, symbol, HintIconSize);
            Kit.AddTooltip(hint.gameObject, tooltip, onHover: true, onSelect: false);
        }

        private static void HintImage(Transform parent, string sprite, float size)
        {
            var image = Kit.NewRect(parent, sprite).gameObject.AddComponent<Image>();
            image.sprite = UiSprites.Get(sprite);
            image.preserveAspect = true;
            image.raycastTarget = false;
            Kit.Layout(image, size, size);
        }

        // One of our usual panels in blue: the left one (list) at a fixed width, the right one (info) fills the rest.
        private static RectTransform Panel(Transform parent, string name, bool left)
        {
            var panel = Kit.Panel(parent, UiStyle.DevicePanel).rectTransform;
            panel.name = name;
            panel.anchorMin = Vector2.zero;
            panel.anchorMax = new Vector2(left ? 0f : 1f, 1f);
            panel.pivot = new Vector2(0f, 0.5f);
            panel.offsetMin = new Vector2(left ? 0f : ListPanelWidth + PanelGap, 0f);
            panel.offsetMax = new Vector2(left ? ListPanelWidth : 0f, 0f);
            return panel;
        }

        // ---- Categories and entries -------------------------------------------------------------------------------

        private void Show(Category category, PediaDirector.Id? select)
        {
            try
            {
                _category = category;
                for (int i = 0; i < _tabs.Length; i++) _tabs[i].Selected = i == (int)category;
                if (category == Category.Market || category == Category.Achievements)
                {
                    // [TEMPORARY] step 4 (market prices); Achievements: one whole-screen panel.
                    _listPanel.gameObject.SetActive(false);
                    bool achievements = category == Category.Achievements;
                    _infoPanel.gameObject.SetActive(!achievements); // [CHANGED] Achievements: one panel over the whole screen
                    if (achievements) _achievements.Show(this); else _achievements.Hide();
                    _hints.SetActive(false);
                    _placeholder.text = category == Category.Market ? "Market: coming in step 4" : "";
                    ShowEntry(null);
                    return;
                }
                _lastCategory = category;
                _placeholder.text = "";
                _listPanel.gameObject.SetActive(true);
                _infoPanel.gameObject.SetActive(true);
                _achievements.Hide();
                _hints.SetActive(true);
                _grid.Show(category, select);
            }
            catch (Exception e) { Main.Log.Error($"PediaWindow: showing {category} failed: {e}"); }
        }

        // The right panel for an entry (null clears it).
        private void ShowEntry(PediaEntry entry) => _page.Show(entry);

        // ---- Map ([CHANGED] step 5, Mistress) ------------------------------------------------------------------------
        // The Map tab leaves the device for the game's own map. Closing the map returns to the game, except with the
        // Slimepedia key (Tab), which reopens the device on the category it was on.
        // [SOURCE] Map / MapUI decompiles: Map (SRSingleton) .OpenMap(Zone.NONE) is what the map key does; MapUI
        //          (a BaseUI) closes itself (map key, Esc) by switching off.
        // [PERFORMANCE] The watcher exists only while a map opened from the device is showing: one key check per frame.

        private void OpenMap()
        {
            if (SRSingleton<Map>.Instance == null) { Main.Log.Warn("PediaWindow: the game's map isn't available here."); return; }
            new GameObject(MapWatcher.ObjectName).AddComponent<MapWatcher>();
            Close(); // the map opens next frame, once the device's input lock is released
        }

        /// <summary>Opens the game's map a frame after the device closed; Tab while it's open brings the device back.</summary>
        private sealed class MapWatcher : MonoBehaviour
        {
            internal const string ObjectName = "Slimecow Map Watcher";
            private MenuKey _pediaKey;
            private bool _opened;

            private void Update()
            {
                try
                {
                    var map = SRSingleton<Map>.Instance;
                    if (map == null || map.mapUI == null) { Destroy(gameObject); return; }
                    if (!_opened)
                    {
                        _opened = true;
                        map.OpenMap(ZoneDirector.Zone.NONE); // as the map key does
                        _pediaKey = new MenuKey(SRInput.Actions.pedia, ignoreHeld: true);
                        return;
                    }
                    if (!map.mapUI.gameObject.activeSelf) { Destroy(gameObject); return; } // closed: back to the game
                    if (!_pediaKey.WasPressed()) return;

                    map.mapUI.Close();
                    Destroy(gameObject);
                    // The game's own way in (our hook opens the device; the plain key request = last category).
                    SRSingleton<SceneContext>.Instance.PediaDirector.ShowPedia(PediaDirector.DEFAULT_PEDIA_ENTRY);
                }
                catch (Exception e)
                {
                    Main.Log.Error("PediaWindow: the map watcher failed: " + e);
                    Destroy(gameObject);
                }
            }
        }
    }
}
