using System;
using SlimecowCore.UI;
using SlimecowCore.UI.Kit;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SlimecowCore.Pedia
{
    // [CHANGED] The rancher's interface device (Mistress's Slimepedia design, status/Slimepedia.md): a yellow device
    // frame (UI_Frame_Boxy) holding one blue glowing screen (UI_Frame_BoxyGlow); on the screen our usual panels in blue:
    // left = filters above an entry grid, right = the entry's info. Category tabs (CODEX, GADGETS, INFO, MARKET, MAP)
    // along the bottom, centred. Step 1: the shell only (frame, tabs, empty panels); content comes in the next steps.
    // - The game's own UIInputLocker is added, as on vanilla's Slimepedia prefab: it locks gameplay input while open.
    // - Esc (the game's cancel), Menu Back or the Slimepedia key closes it; the frame can be dragged by its top strip.
    // [SOURCE] UI dump of vanilla's PediaUI(Clone) (Canvas sorting 20, UIInputLocker); BaseUI decompile; kit windows.
    // [PERFORMANCE] Built on open (a few panels). Per frame while open: BaseUI's key check.

    /// <summary>The device window. Opened by <see cref="SlimepediaFeature"/> via <see cref="Open"/>.</summary>
    internal sealed class PediaWindow : BaseUI
    {
        /// <summary>The device's top-level categories (Mistress's order).</summary>
        internal enum Category { Codex, Gadgets, Info, Market, Map }

        private const string WindowName = "Slimecow Slimepedia";
        private static readonly Vector2 WindowSize = new Vector2(1600f, 900f);
        private static readonly string[] CategoryLabels = { "CODEX", "GADGETS", "INFO", "MARKET", "MAP" };
        private const float Inset = 34f;            // frame edge (art margin + lip) to content
        private const float BottomInset = 48f;      // the frame's shaded lip is at the bottom
        private const float TabRowHeight = 56f;
        private const float TabWidth = 220f;
        private const float TabGap = 10f;
        private const float ScreenGap = 18f;        // [CHANGED] screen ↔ tab row
        private const float ScreenPadding = 30f;    // [CHANGED] screen edge (art margin + glow) to its panels
        private const float PanelGap = 16f;
        private const float ListPanelWidth = 600f;  // filters + entry grid
        private const float PanelPadding = 20f;     // panel edge to its content

        /// <summary>The open device, or null.</summary>
        internal static PediaWindow Current { get; private set; }

        private Category _category;
        private TextMeshProUGUI _listText;  // step 1 placeholders
        private TextMeshProUGUI _infoText;
        private MenuKey _back;
        private MenuKey _pediaKey; // [CHANGED] the Slimepedia key closes it too (Mistress)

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
            window.Show(Category.Codex); // step 2 picks the category of `id`
            return window;
        }

        public override void OnDestroy()
        {
            if (Current == this) Current = null;
            base.OnDestroy();
        }

        // Esc (the game's cancel) or Menu Back closes, as in our other windows. Replaces BaseUI.Update.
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
            KeyCap.CloseKey(frame, Close);

            var body = Kit.NewRect(frame, "Body");
            Kit.Fill(body, Inset, BottomInset, Inset, Inset);
            BuildTabs(body);

            // [CHANGED] Mistress's layout: one blue glowing screen above the tabs; our usual panels (blue) inside it.
            var screen = Kit.Picture(body, "Screen", UiSprites.FrameBoxyGlow, UiStyle.DeviceScreen, UiStyle.CornersBoxy).rectTransform;
            Kit.Fill(screen, 0f, TabRowHeight + ScreenGap, 0f, 0f);
            var panels = Kit.NewRect(screen, "Panels");
            Kit.Fill(panels, ScreenPadding, ScreenPadding, ScreenPadding, ScreenPadding);
            _listText = Panel(panels, "List", true);
            _infoText = Panel(panels, "Info", false);
        }

        // [CHANGED] Category tabs along the bottom, centred (Mistress).
        private void BuildTabs(Transform body)
        {
            var row = Kit.NewRect(body, "Categories");
            row.anchorMin = Vector2.zero;
            row.anchorMax = new Vector2(1f, 0f);
            row.pivot = new Vector2(0.5f, 0f);
            row.offsetMin = Vector2.zero;
            row.offsetMax = new Vector2(0f, TabRowHeight);
            Kit.Row(row, TabGap).childAlignment = TextAnchor.MiddleCenter;

            var group = row.gameObject.AddComponent<ToggleGroup>();
            var categories = (Category[])Enum.GetValues(typeof(Category));
            for (int i = 0; i < categories.Length; i++)
            {
                var category = categories[i];
                var tab = Kit.Tab(row, CategoryLabels[i], group);
                Kit.Layout(tab, TabWidth, TabRowHeight);
                tab.onValueChanged.AddListener(on => { if (on) Show(category); });
                _tabs[i] = tab;
            }
        }

        private readonly Toggle[] _tabs = new Toggle[CategoryLabels.Length];

        // [CHANGED] One of our usual panels in blue: the left one (list) at a fixed width, the right one (info) fills the rest.
        private static TextMeshProUGUI Panel(Transform parent, string name, bool left)
        {
            var panel = Kit.Panel(parent, UiStyle.DevicePanel).rectTransform;
            panel.name = name;
            panel.anchorMin = Vector2.zero;
            panel.anchorMax = new Vector2(left ? 0f : 1f, 1f);
            panel.pivot = new Vector2(0f, 0.5f);
            panel.offsetMin = new Vector2(left ? 0f : ListPanelWidth + PanelGap, 0f);
            panel.offsetMax = new Vector2(left ? ListPanelWidth : 0f, 0f);

            var text = Kit.Label(panel, "", UiStyle.BodySize, UiStyle.TextDark, TextAlignmentOptions.Center);
            Kit.Fill(text.rectTransform, PanelPadding, PanelPadding, PanelPadding, PanelPadding);
            return text;
        }

        // ---- Categories -------------------------------------------------------------------------------------------

        private void Show(Category category)
        {
            _category = category;
            var tab = _tabs[(int)category];
            if (tab != null && !tab.isOn) tab.SetIsOnWithoutNotify(true);
            // [TEMPORARY] step 1 placeholders, replaced by the catalogue / info panel in steps 2–5.
            _listText.text = CategoryLabels[(int)category] + "\nfilters + entry grid";
            _infoText.text = "entry info";
        }
    }
}
