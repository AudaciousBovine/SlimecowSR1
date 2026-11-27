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
        private static readonly Vector2 TestSize = new Vector2(800f, 500f);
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
                var opened = UILayerStack.OpenLayer(b ? "Test B" : "Test A", layer => BuildTestPanel(layer, b), scaleFrom);
                if (opened != null) DumpLater(opened.transform, opened.Id); // UI value dump
                DumpLater(column, "Main menu column"); // visible by now (not in the intro state)
                var selector = GameObject.Find("Slimecow Language Selector");
                if (selector != null) DumpLater(selector.transform, "Language selector");
            });
        }

        private static bool BuildTestPanel(UIMenuLayer layer, bool b)
        {
            // Step 4b / 4c: A = a long list (bar always) with a capsule every 5th row + two footer buttons; B = a short
            // list whose bar hides (no overflow).
            var window = UIWindow.Add(layer.Content, b ? "Test B" : "Test A", TestSize, layer.Close, footer: !b);
            window.Root.anchoredPosition = b ? new Vector2(150f, -100f) : new Vector2(-150f, 100f);

            var list = UIScrollList.Add(window.Content, window.Color, autoHideBar: b);
            UIStretch.Fill(list.Root);
            int rows = b ? 3 : 20;
            for (int i = 1; i <= rows; i++)
            {
                if (!b && i % 5 == 0)
                {
                    UICapsuleButton.Add(list.Content, "Button in list " + i, window.Color, new Vector2(0f, 0f), null);
                    continue;
                }
                // UISlotCard: fits its text; every 3rd card has a long text to show the height following it.
                string text = i % 3 == 0
                    ? "Row " + i + ": a longer description that wraps onto more lines, so this card grows to fit it."
                    : "Row " + i;
                UISlotCard.AddText(list.Content, window.Color, text);
            }

            if (window.Footer != null)
            {
                var open = UICapsuleButton.Add(window.Footer, "Open Mods Folder", window.Color, new Vector2(260f, 0f), null);
                ((RectTransform)open.transform).anchorMin = ((RectTransform)open.transform).anchorMax =
                    ((RectTransform)open.transform).pivot = new Vector2(0f, 0.5f);
                var config = UICapsuleButton.Add(window.Footer, "Open Config Folder", window.Color, new Vector2(260f, 0f), null);
                var rect = (RectTransform)config.transform;
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 0.5f);
                rect.anchoredPosition = new Vector2(280f, 0f);
            }
            return true;
        }
        // ---- UI value dump (Mistress, 2026-11-26): logs what was actually built, to compare with the set values ------
        // One frame after building (layout done): per part its size, its distance from the parent's edges (left /
        // right / top / bottom), and for text the real font size (after shrink-to-fit), for layout groups their
        // padding / gap, for images the sprite, corners and tint. Max DumpDepth levels, DumpChildren children each.
        private const int DumpDepth = 7, DumpChildren = 8;
        private static readonly Vector3[] DumpCorners = new Vector3[4];
        private static readonly System.Text.StringBuilder DumpText = new System.Text.StringBuilder();
        private static DumpHost _dumpHost;

        private static void DumpLater(Transform root, string what)
        {
            if (root == null) return;
            if (_dumpHost == null)
            {
                _dumpHost = new GameObject("Slimecow UI Dump").AddComponent<DumpHost>();
                Object.DontDestroyOnLoad(_dumpHost.gameObject);
            }
            _dumpHost.StartCoroutine(DumpNextFrame(root, what));
        }

        private static IEnumerator DumpNextFrame(Transform root, string what)
        {
            yield return null;
            if (root == null) yield break;
            Canvas.ForceUpdateCanvases();
            DumpText.Length = 0;
            DumpText.Append("UI dump: ").Append(what).Append('\n');
            DumpNode(root, 0);
            Main.Log.Info(DumpText.ToString());
        }

        private static void DumpNode(Transform t, int depth)
        {
            if (!t.gameObject.activeInHierarchy) return;
            var rect = t as RectTransform;
            DumpText.Append(' ', depth * 2).Append(t.name);
            if (rect != null)
            {
                DumpText.Append($"  size {rect.rect.width:0.#}x{rect.rect.height:0.#}");
                if (t.parent is RectTransform parent && depth > 0) AppendInsets(rect, parent);
                if (t.localScale != Vector3.one) DumpText.Append($"  scale {t.localScale.x:0.##}");
            }
            var text = t.GetComponent<TMPro.TMP_Text>();
            if (text != null)
            {
                text.ForceMeshUpdate();
                DumpText.Append($"  TEXT \"{Short(text.text)}\" size {text.fontSize:0.#}");
                if (text.enableAutoSizing) DumpText.Append($" (auto {text.fontSizeMin:0.#}-{text.fontSizeMax:0.#})");
                DumpText.Append($" {text.fontStyle} {text.alignment} font {(text.font != null ? text.font.name : "none")} colour #{ColorUtility.ToHtmlStringRGB(text.color)}");
            }
            var group = t.GetComponent<HorizontalOrVerticalLayoutGroup>();
            if (group != null)
                DumpText.Append($"  LAYOUT pad L{group.padding.left} R{group.padding.right} T{group.padding.top} B{group.padding.bottom} gap {group.spacing:0.#}");
            var element = t.GetComponent<LayoutElement>();
            if (element != null && !element.ignoreLayout)
                DumpText.Append($"  ELEMENT minH {element.minHeight:0.#} prefH {element.preferredHeight:0.#} prefW {element.preferredWidth:0.#}");
            var image = t.GetComponent<Image>();
            if (image != null && image.sprite != null)
                DumpText.Append($"  IMAGE {image.sprite.name} corners {image.pixelsPerUnitMultiplier:0.##} tint #{ColorUtility.ToHtmlStringRGB(image.color)}");
            var selectable = t.GetComponent<Selectable>();
            if (selectable != null && selectable.transition == Selectable.Transition.ColorTint)
                DumpText.Append($"  STATES #{ColorUtility.ToHtmlStringRGB(selectable.colors.normalColor)} hover #{ColorUtility.ToHtmlStringRGB(selectable.colors.highlightedColor)} press #{ColorUtility.ToHtmlStringRGB(selectable.colors.pressedColor)}");
            DumpText.Append('\n');

            if (depth >= DumpDepth) return;
            int shown = 0;
            foreach (Transform child in t)
            {
                if (shown++ >= DumpChildren) { DumpText.Append(' ', (depth + 1) * 2).Append("...\n"); break; }
                DumpNode(child, depth + 1);
            }
        }

        // Distances from the parent's edges, in the parent's units (at rest scale).
        private static void AppendInsets(RectTransform rect, RectTransform parent)
        {
            rect.GetWorldCorners(DumpCorners);
            Vector2 min = parent.InverseTransformPoint(DumpCorners[0]);
            Vector2 max = parent.InverseTransformPoint(DumpCorners[2]);
            var p = parent.rect;
            DumpText.Append($"  inset L{min.x - p.xMin:0.#} R{p.xMax - max.x:0.#} T{p.yMax - max.y:0.#} B{min.y - p.yMin:0.#}");
        }

        private static string Short(string s) => string.IsNullOrEmpty(s) ? "" : s.Length <= 24 ? s : s.Substring(0, 24) + "…";

        private sealed class DumpHost : MonoBehaviour { }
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
