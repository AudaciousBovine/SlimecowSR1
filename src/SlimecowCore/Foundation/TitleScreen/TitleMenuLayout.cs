using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Slimecow.Core.Lang;
using Slimecow.Core.SettingsData;
using Slimecow.Core.UI;

namespace Slimecow.Core.Foundation
{
    // [CHANGED] 2026-12-01: new (Mistress's main menu layout; docs/plan.md → "Front-end polish" → "Main menu layout").
    // - When the game starts: the logo, a big Play in the middle and Quit bottom left (in line with the language selector
    //   bottom right). Play pops away and the menu column pops in, top to bottom. Play only shows once per game start:
    //   coming back from a save, the column is out at once.
    // - The column, left side: the top group (the Career button, Continue, Load, New Game) hangs
    //   below the logo and grows downward; the bottom group (Options, Mods, a one-button gap, Quit) sits on the bottom
    //   edge and grows upward. The gap between the groups comes from their separate anchors. The centre stays free for
    //   windows.
    // - The game's own buttons are moved into our groups (on the main menu's canvas): the game keeps its references
    //   (Continue / Load shown or hidden by the game still work). Buttons another mod added to the game's column join the
    //   top group's end (logged).
    // - Placement is worked out once per menu visit (a live window resize on the menu doesn't re-place it, like the
    //   title add-ons).
    // [SOURCE] Mistress's layout; our UIBubbleButton / UIBounce (intro, the new outro); the language selector's corner
    //          margins (40 from the side, above the version line).
    // [PERFORMANCE] Per menu visit: a few re-parents, two layout groups, one placement. The pop-ins only run while
    //               they move. Nothing per frame.

    /// <summary>The main menu's layout: Play at startup, then the button column on the left.</summary>
    internal static class TitleMenuLayout
    {
        private const string TopGroupName = "Slimecow Menu Top Group";
        private const string BottomGroupName = "Slimecow Menu Bottom Group";
        private const string GapName = "Slimecow Menu Gap";
        private const string PlayName = "Slimecow Play Button";

        private const float SideMargin = 40f;                 // from the screen's left edge (the selector's 40 on the right)
        private const float LogoGap = 24f;                    // between the logo art's bottom and the top group (Mistress)
        private const float TopMarginWithoutLogo = 40f;       // if the logo isn't found
        private static float BottomMargin => TitleVersion.Top + 8f; // the language selector's bottom line
        // [CHANGED] 2026-12-01 (Mistress: the menu buttons' own look, 50% bigger): a menu bubble at 1.5× scale, so
        // 360 × 84 with text 48 on screen (Mistress: less wide, so the menu column's width); 25% of the way down from the
        // logo to the screen's bottom.
        private const float PlayScale = 1.5f, PlayWidth = 240f, PlayTextSize = UIBubbleButton.TextSize;
        // [CHANGED] 2026-12-01: the logo picture has empty space under its lettering (the column started too low and ran
        // into Options with the Career button). Art pixels under "Slime"'s bottom, read off a screenshot (tune live).
        private const float LogoArtEmptyBottom = 160f;
        private const float PlayFromLogo = 0.35f; // [CHANGED] 2026-12-02: Mistress, a little lower (was 0.25)
        /// <summary>A window's left edge stays this far right of the column (Mistress: a small padding).</summary>
        private const float WindowGap = 24f;

        private static bool _playDone;   // Play was pressed (or skipped) this game start: later visits show the column
        private static GameObject _top, _play;
        private static readonly List<GameObject> HiddenUntilPlay = new List<GameObject>(); // Options, Mods
        private static readonly List<UIBounce> Column = new List<UIBounce>();          // top to bottom, Quit last
        private static UIBounce _quit, _playBounce;

        /// <summary>
        /// Moves the main menu's (styled) buttons into the two groups and, on the first visit, adds Play. Everything
        /// waits hidden for <see cref="PlayEntrance"/>. Logs and leaves the game's column if something is missing.
        /// </summary>
        internal static void Build(MainMenuUI menu, Transform gameColumn)
        {
            _top = _play = null;
            _quit = _playBounce = null;
            HiddenUntilPlay.Clear();
            Column.Clear();
            var root = menu.transform as RectTransform;
            if (root == null || gameColumn == null) { Main.Log.Warn("TitleMenuLayout: the main menu wasn't found; its layout stays."); return; }

            float logoBottom = LogoBottomFromTop(root);
            _top = NewGroup(root, TopGroupName, new Vector2(0f, 1f), new Vector2(SideMargin, -logoBottom), TextAnchor.UpperLeft);
            var bottom = NewGroup(root, BottomGroupName, Vector2.zero, new Vector2(SideMargin, BottomMargin), TextAnchor.LowerLeft);

            var newGame = VanillaMainMenu.NewGameButton();
            var options = VanillaMainMenu.OptionsButton();
            var mods = VanillaMainMenu.ModsButton();
            MoveInto(_top, menu.continueBtn);
            MoveInto(_top, menu.loadBtn);
            MoveInto(_top, newGame);
            MoveInto(bottom, options);
            MoveInto(bottom, mods);
            AddGap(bottom);
            MoveInto(bottom, menu.quitBtn);
            MoveOthers(gameColumn, _top); // [CHANGED] last: only what's left in the game's column
            AddCareerButton(menu, newGame); // [CHANGED] 2026-12-01: Career slice 3a, on top of the top group
            _quit = menu.quitBtn != null ? menu.quitBtn.GetComponent<UIBounce>() : null;
            CollectColumn(_top.transform);
            CollectColumn(bottom.transform);

            if (!_playDone) BuildPlay(root, newGame, logoBottom, options, mods);
            float limit = -root.rect.width / 2f + SideMargin + UIBubbleButton.MenuWidth + WindowGap;
            UIWindow.LeftLimit = () => _top != null ? limit : float.NegativeInfinity; // gone with the menu: none
            if (Main.Log.DebugEnabled)
                Main.Log.Debug($"TitleMenuLayout: built (menu {root.rect.width:0}×{root.rect.height:0}, top group {logoBottom:0} from the top, play {(_play != null ? "shown" : "done")}).");
        }

        // The logo art's drawn bottom, measured from the top of root (canvas units), plus the gap. The game fits the logo
        // into its box keeping its aspect (TitleAddOns), so the art can be shorter than the box.
        private static float LogoBottomFromTop(RectTransform root)
        {
            var logo = VanillaTitle.Logo();
            if (logo == null || logo.sprite == null) return TopMarginWithoutLogo;
            var rect = logo.rectTransform;
            var art = logo.sprite.rect.size;
            float artToCanvas = Mathf.Min(rect.rect.width / art.x, rect.rect.height / art.y);
            float drawnHeight = art.y * artToCanvas;
            float letteringBottom = rect.rect.center.y - drawnHeight / 2f + LogoArtEmptyBottom * artToCanvas;
            var bottomWorld = rect.TransformPoint(new Vector3(rect.rect.center.x, letteringBottom, 0f));
            var corners = new Vector3[4];
            root.GetWorldCorners(corners); // [1] = top left
            float fromTop = (corners[1].y - bottomWorld.y) / Mathf.Max(0.0001f, root.lossyScale.y);
            return fromTop + LogoGap;
        }

        // [CHANGED] 2026-12-01 (Mistress, Career slice 3a): the Career button heads the top group; it opens / closes the
        // Career Profiles menu.
        private static void AddCareerButton(MainMenuUI menu, Button template)
        {
            var canvas = menu.GetComponentInParent<Canvas>();
            Button career = null; // [CHANGED] 2026-12-04: the Career menu opens beside its button (UIWindow placement)
            career = UICareerButton.Add(_top.transform, template,
                () => UILayerStack.Toggle(UICareerMenu.LayerId, () => UICareerMenu.Open(canvas),
                                          career != null ? (RectTransform)career.transform : null));
            if (career != null) career.transform.SetAsFirstSibling();
            UILayerStack.QuietPressWhileOpen(career, UICareerMenu.LayerId); // [CHANGED] 2026-12-03: only the close sound
        }

        private static GameObject NewGroup(RectTransform root, string name, Vector2 corner, Vector2 position, TextAnchor align)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(root, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = corner;
            rect.anchoredPosition = position;
            var layout = go.AddComponent<VerticalLayoutGroup>();
            layout.childAlignment = align;
            layout.spacing = UIBubbleButton.MenuSpacing;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            var fit = go.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            return go;
        }

        private static void MoveInto(GameObject group, Selectable button)
        {
            if (button == null) return; // logged where it's looked up
            button.transform.SetParent(group.transform, false);
        }

        // Buttons another mod added to the game's column (switched on, not ours to hide) join the top group.
        private static void MoveOthers(Transform gameColumn, GameObject top)
        {
            var others = new List<Transform>();
            foreach (Transform child in gameColumn)
                if (child.gameObject.activeSelf && child.GetComponent<Button>() != null) others.Add(child);
            foreach (var child in others)
            {
                child.SetParent(top.transform, false);
                Main.Log.Debug($"TitleMenuLayout: '{child.name}' (not the game's) joins the top group.");
            }
        }

        private static void AddGap(GameObject group)
        {
            var gap = new GameObject(GapName, typeof(RectTransform));
            gap.transform.SetParent(group.transform, false);
            var layout = gap.AddComponent<LayoutElement>();
            layout.minHeight = layout.preferredHeight = UIBubbleButton.Height; // one button (Mistress)
            layout.minWidth = layout.preferredWidth = UIBubbleButton.MenuWidth;
        }

        private static void CollectColumn(Transform group)
        {
            foreach (Transform child in group)
            {
                var bounce = child.GetComponent<UIBounce>();
                if (bounce != null) Column.Add(bounce);
            }
        }

        // ---- Play -------------------------------------------------------------------------------------------------
        // A copy of the styled New Game button (its look and sounds), at double scale, our own text and click. Until it's pressed, the top group and Options / Mods are switched off (hidden buttons
        // must not be clickable); Quit shows.

        private static void BuildPlay(RectTransform root, Button template, float logoBottom, Button options, Button mods)
        {
            if (template == null) { _playDone = true; Main.Log.Warn("TitleMenuLayout: the New Game button wasn't found; no Play button."); return; }
            _play = Object.Instantiate(template.gameObject, root, false); // already a styled menu bubble
            _play.name = PlayName;
            foreach (var xlate in _play.GetComponentsInChildren<XlateText>(true)) Object.DestroyImmediate(xlate); // our text
            var button = _play.GetComponent<Button>();
            button.onClick = new Button.ButtonClickedEvent(); // drops the game's New Game listener
            button.onClick.AddListener(OnPlay);
            var label = _play.GetComponentInChildren<TMPro.TextMeshProUGUI>(true);
            var language = label != null ? UILanguageText.Set(label, CoreUITexts.TitlePlay) : null;
            if (label != null) label.fontSize = label.fontSizeMax = PlayTextSize;

            var rect = (RectTransform)_play.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 1f);
            rect.sizeDelta = new Vector2(PlayWidth, UIBubbleButton.Height);
            AddPlayKey(button, label, language);
            rect.localScale = new Vector3(PlayScale, PlayScale, 1f); // before UIBounce first measures its resting scale
            float height = UIBubbleButton.Height * PlayScale;
            float below = root.rect.height - logoBottom;
            rect.anchoredPosition = new Vector2(0f, -(logoBottom + below * PlayFromLogo - height / 2f)); // its centre there
            _playBounce = _play.GetComponent<UIBounce>() ?? UIBounce.AddTo(_play);

            _top.SetActive(false);
            if (options != null) HiddenUntilPlay.Add(options.gameObject);
            if (mods != null) HiddenUntilPlay.Add(mods.gameObject);
            foreach (var go in HiddenUntilPlay) go.SetActive(false);
        }

        // [CHANGED] 2026-12-03 (Mistress): Play shows the Menu Proceed key (E) and the key presses it. A bubble has no lip,
        // so the keycap centres on the whole height; it re-centres when the text changes language.
        // [PERFORMANCE] One key read per frame while Play is on screen (UICapsuleButton's key listener).
        private static void AddPlayKey(Button button, TMPro.TextMeshProUGUI label, UILanguageText language)
        {
            var color = ColorPresetLibrary.Get(ColorPresetLibrary.BubblePink);
            var cap = UICapsuleButton.AddKey(button, color, MenuKeyLibrary.Proceed, listen: true, lip: false);
            if (cap == null) { Main.Log.Warn("TitleMenuLayout: Play's keycap couldn't be added."); return; }
            var host = (RectTransform)cap.parent;
            if (language != null) language.Refreshed = () => UICapsuleButton.CentreKeyAndLabel(host, cap, label, lip: false);
        }

        private static void OnPlay()
        {
            if (_playDone) return;
            _playDone = true;
            var play = _play;
            if (_playBounce != null) _playBounce.PlayOutro(() => ShowColumn(play));
            else ShowColumn(play);
        }

        // Play goes, the column pops in top to bottom (Quit is already there).
        private static void ShowColumn(GameObject play)
        {
            if (play != null) Object.Destroy(play);
            if (_top != null) _top.SetActive(true);
            foreach (var go in HiddenUntilPlay) if (go != null) go.SetActive(true);
            HideColumn(skipQuit: true);
            Stagger(0f, skipQuit: true);
            Main.Log.Debug("TitleMenuLayout: play pressed; menu shown.");
        }

        // ---- Entrance ---------------------------------------------------------------------------------------------

        /// <summary>Hides what the entrance will show (call right after <see cref="Build"/>).</summary>
        internal static void HideForEntrance()
        {
            if (_play != null)
            {
                if (_playBounce != null) _playBounce.HideForIntro();
                if (_quit != null) _quit.HideForIntro();
                return;
            }
            HideColumn(skipQuit: false);
        }

        /// <summary>
        /// Pops in, from <paramref name="delay"/> seconds: Play and Quit on the first visit, otherwise the column. Returns
        /// the delay the next piece (the language selector) gets.
        /// </summary>
        internal static float PlayEntrance(float delay)
        {
            if (_play != null)
            {
                if (_playBounce != null) _playBounce.PlayIntro(delay);
                delay += UIStagger.DefaultStepSeconds;
                if (_quit != null) _quit.PlayIntro(delay);
                return delay + UIStagger.DefaultStepSeconds;
            }
            return Stagger(delay, skipQuit: false);
        }

        private static void HideColumn(bool skipQuit)
        {
            foreach (var bounce in Column)
                if (IsShown(bounce) && !(skipQuit && bounce == _quit)) bounce.HideForIntro();
        }

        private static float Stagger(float delay, bool skipQuit)
        {
            foreach (var bounce in Column)
            {
                if (!IsShown(bounce) || (skipQuit && bounce == _quit)) continue;
                bounce.PlayIntro(delay);
                delay += UIStagger.DefaultStepSeconds;
            }
            return delay;
        }

        // Switched off buttons (e.g. Continue without a save) are skipped: shown later, they simply appear.
        private static bool IsShown(UIBounce bounce) => bounce != null && bounce.enabled && bounce.gameObject.activeInHierarchy;
    }
}
