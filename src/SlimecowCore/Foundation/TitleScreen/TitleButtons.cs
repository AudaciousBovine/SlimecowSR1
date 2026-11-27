using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace SlimecowCore
{
    // The title screen's buttons: the game's own main menu buttons, restyled in place as bubbles with a bounce
    // (Mistress). Clicks and keyboard selection stay vanilla.
    // Order (Mistress, 2026-11-26): the title transition covers the menu from Load. One frame later the buttons are
    // styled and given their hidden intro state, then the transition is told to fade. TitleEntrance plays their
    // entrance (UIStagger, 0.04 s apart) at its step after the fade.
    // Styled one frame after Load (as the old MenuButtons did): at Load the menu isn't laid out yet (every button
    // reported height 0, so the bubble ends came out square), and SRML adds its Mods button in that time too.
    // [CHANGED] Restructure (2026-11-26): new; the first piece of the old MenuButtons / MainMenuStyle back. Always on
    // for now (no "Main Menu Buttons" setting yet). The wait runs on the game's MainMenuUI (a MonoBehaviour), so no
    // runner object is needed and it stops with the menu. Fail soft: the transition is told to fade on every path.
    // [PERFORMANCE] Once per startup: a one-frame coroutine, then a handful of buttons. The bounce only runs while
    //               it moves.

    /// <summary>Styles the main menu's buttons and plays the title screen's entrance.</summary>
    internal static class TitleButtons
    {
        private static UIStagger _stagger;
        private static float _pendingDelay = -1f; // >= 0: PlayEntrance came before the buttons were styled

        /// <summary>
        /// Next frame: styles the buttons, hides them in their intro state and lets the title transition fade. Their
        /// entrance comes from <see cref="PlayEntrance"/>. Logs if the menu isn't found.
        /// </summary>
        internal static void Apply()
        {
            var menu = VanillaMainMenu.Menu();
            if (menu == null)
            {
                Main.Log.Warn("TitleButtons: the main menu wasn't found; buttons left as is.");
                TitleTransition.Hide();
                return;
            }
            menu.StartCoroutine(StyleNextFrame(menu));
        }

        private static IEnumerator StyleNextFrame(MainMenuUI menu)
        {
            yield return null; // laid out by now, and SRML's Mods button is in
            try
            {
                var column = menu != null && menu.standardModePanel != null ? menu.standardModePanel.transform : null;
                if (column == null) Main.Log.Warn("TitleButtons: the main menu's button column wasn't found; buttons left as is.");
                else Style(column);
            }
            catch (System.Exception e) { Main.Log.Error("TitleButtons: styling failed: " + e); }
            TitleTransition.Hide(); // the menu is ready (and hidden): fade the background now
        }

        private static void Style(Transform column)
        {
            int styled = 0;
            foreach (Transform child in column)
            {
                var button = child.GetComponent<Button>();
                if (button == null || !UIBubbleButton.Apply(button)) continue;
                UIBounce.AddTo(button.gameObject); // default hover 1.05 / press 0.95
                styled++;
            }
            Main.Log.Debug($"TitleButtons: {styled} buttons styled.");
            HookLayerTest(column); // [TEMPORARY] layer stack test (see the block below)
            UILanguageSelector.Build(); // [CHANGED] moves to its own canvas (hides the column's row); popped in last below

            _stagger = UIStagger.AddTo(column.gameObject);
            _stagger.Hide(); // each button waits in its intro start state
            if (_pendingDelay >= 0f) PlayEntrance(_pendingDelay); // the entrance was asked for already
        }

        // ==== [TEMPORARY] Layer stack test (Mistress, 2026-11-26; removed when the Mods menu takes the button) =========
        // The Mods button opens "Test A" / "Test B" in turn: plain panels, offset so they overlap. SRML's Mods menu is
        // off meanwhile (its listener is dropped).
        private const string TestButtonName = "ModsButton";
        private static readonly Vector2 TestSize = new Vector2(700f, 450f);
        private static bool _testNextIsB;

        private static void HookLayerTest(Transform column)
        {
            var mods = column.Find(TestButtonName);
            var button = mods != null ? mods.GetComponent<Button>() : null;
            if (button == null) { Main.Log.Warn("Layer test: Mods button not found."); return; }
            button.onClick = new Button.ButtonClickedEvent(); // drops SRML's listener
            var scaleFrom = button.GetComponentInParent<Canvas>();
            button.onClick.AddListener(() =>
            {
                bool b = _testNextIsB;
                _testNextIsB = !_testNextIsB;
                UILayerStack.OpenLayer(b ? "Test B" : "Test A", layer => BuildTestPanel(layer, b), scaleFrom);
            });
        }

        private static bool BuildTestPanel(UIMenuLayer layer, bool b)
        {
            // Step 3: A = the game's window, B = its panel; a row of every new library block inside.
            var body = UISpriteImage.Add(layer.Content, "Panel", b ? UISpriteLibrary.Panel : UISpriteLibrary.Window, Color.white);
            var rect = body.rectTransform;
            rect.sizeDelta = TestSize;
            rect.anchoredPosition = b ? new Vector2(150f, -100f) : new Vector2(-150f, 100f);
            UIDraggable.AddTo(body.gameObject); // step 2: drag by the top strip (76)

            float x = -280f;
            TestPart(rect, UISpriteLibrary.Slot, new Vector2(120f, 120f), UIStyle.CornersLarge, ref x);
            TestPart(rect, UISpriteLibrary.Capsule, new Vector2(160f, 60f), UIStyle.CornersCapsule, ref x);
            TestPart(rect, UISpriteLibrary.ScrollTrack, new Vector2(30f, 200f), UIStyle.CornersSmall, ref x);
            TestPart(rect, UISpriteLibrary.ScrollHandle, new Vector2(30f, 120f), UIStyle.CornersSmall, ref x);
            TestPart(rect, UISpriteLibrary.Keycap, new Vector2(50f, 56f), UIStyle.CornersKeycap, ref x);
            TestPart(rect, UISpriteLibrary.FrameButton, new Vector2(110f, 128f), UIStyle.CornersBoxy, ref x);
            TestPart(rect, UISpriteLibrary.FrameButtonGlow, new Vector2(110f, 128f), UIStyle.CornersBoxy, ref x);
            return true;
        }

        private static void TestPart(RectTransform parent, string sprite, Vector2 size, float corners, ref float x)
        {
            var image = UISpriteImage.Add(parent, sprite, sprite, Color.white, corners);
            image.rectTransform.sizeDelta = size;
            image.rectTransform.anchoredPosition = new Vector2(x + size.x / 2f, -40f);
            image.raycastTarget = false;
            x += size.x + 10f;
        }
        // ==== [/TEMPORARY] ==============================================================================================

        /// <summary>
        /// [CHANGED] Pops the buttons in one after another, starting after <paramref name="delay"/> seconds (called by
        /// TitleEntrance). If they aren't styled yet, it plays once they are.
        /// </summary>
        internal static void PlayEntrance(float delay)
        {
            if (_stagger == null) // not styled yet, or gone with the menu
            {
                _pendingDelay = delay;
                return;
            }
            _pendingDelay = -1f;
            _stagger.StartDelay = delay;
            float next = _stagger.Play();
            _stagger = null;
            UILanguageSelector.PlayEntrance(next); // [CHANGED] the last one, one step after the buttons (Mistress)
        }
    }
}
