using System;
using System.Collections;
using SlimecowCore.Settings;
using SlimecowCore.UI;
using SlimecowCore.UI.Kit;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SlimecowCore.Pedia
{
    // [CHANGED] The device's Achievements tab (Mistress: replaces the game's achievements window, whose pause menu
    // button is hidden). One big panel over the whole screen: the overall progress, then the achievements as cards,
    // 3 per row, in vanilla's order, with vanilla's content rebuilt in our kit:
    //   icon (greyed until earned), name, requirement, a check mark once earned, and a progress bar with "x / y" for
    //   unearned achievements that count something.
    // Built once per device open, when the tab is first shown: one card per frame, popping in (KitBounce intro).
    // Achievements can't change while the device is open (paused).
    // [SOURCE] AchievementsUI decompile (CreateAchievement: "achieve" bundle t.<key> / m.reqmt.<key>, GetAchievementImage,
    //          greyed 0.5 / 0.5 alpha icon, progress when outOf > 1 and not earned, ui m.achieve_progress /
    //          m.achieve_overall_progress); AchievementsDirector (HasAchievement, GetProgress, GetOverallProgress).
    // [PERFORMANCE] ~57 cards (a slot, two images, 2–3 labels each), one per frame on first show; showing the tab again
    //               only changes a CanvasGroup. Nothing per frame afterwards.

    /// <summary>The achievements panel. Owned by <see cref="PediaWindow"/>.</summary>
    internal sealed class PediaAchievements
    {
        private const int Columns = 3;                         // Mistress
        private static readonly Vector2 CardSize = new Vector2(450f, 150f);
        private const float CardGap = 12f;
        private const float IconSize = 110f;
        private const float CardPadding = 16f;
        private const float CheckSize = 44f;
        private const float NameSize = 24f, RequirementSize = 19f, ProgressSize = 17f;
        private const float BarHeight = 16f;
        private static readonly Color Unearned = new Color(0.5f, 0.5f, 0.5f, 0.5f); // vanilla's greyed icon
        private const string Bundle = "achieve";

        private readonly RectTransform _panel;
        private readonly TextMeshProUGUI _overall;
        private readonly RectTransform _grid;

        /// <summary>Builds the (hidden) panel filling <paramref name="parent"/>.</summary>
        internal PediaAchievements(Transform parent, float padding)
        {
            _panel = Kit.Panel(parent, UiStyle.DevicePanel).rectTransform;
            _panel.name = "Achievements";
            Kit.Fill(_panel, 0f, 0f, 0f, 0f);
            Kit.Column(_panel, CardGap, new RectOffset((int)padding, (int)padding, (int)padding, (int)padding));

            _overall = Kit.Label(_panel, "", UiStyle.HeaderSize, UiStyle.TextDark, TextAlignmentOptions.Center);
            _overall.fontStyle = FontStyles.Bold;
            Kit.Layout(_overall, preferredHeight: UiStyle.RowHeight);

            var scroll = KitScroll.Create(_panel, background: false, autoHideBar: true, padding: new RectOffset(0, 0, 0, 0));
            Kit.Layout(scroll.Root, flexibleWidth: 1f).flexibleHeight = 1f;
            _grid = Kit.NewRect(scroll.Content, "Cards");
            var grid = _grid.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = CardSize;
            grid.spacing = new Vector2(CardGap, CardGap);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = Columns;
            grid.childAlignment = TextAnchor.UpperCenter;

            _group = _panel.gameObject.AddComponent<CanvasGroup>(); // [CHANGED] hidden by alpha (see SetVisible)
            SetVisible(false);
        }

        /// <summary>
        /// Shows the panel. [CHANGED] The first time (per device open) the cards cascade in, one per frame, top to bottom
        /// and left to right, each popping in with the button bounce (Mistress): the build is spread out and it looks
        /// deliberate. <paramref name="host"/> runs the cascade.
        /// </summary>
        internal void Show(MonoBehaviour host)
        {
            SetVisible(true);
            if (_cascading || _next >= _all.Length) return;
            _cascading = true;
            host.StartCoroutine(Cascade());
        }

        private IEnumerator Cascade()
        {
            while (_next < _all.Length)
            {
                try { BuildNext(); }
                catch (Exception e) { Main.Log.Error("PediaAchievements: building the cards failed: " + e); yield break; }
                yield return null;
            }
        }

        internal void Hide() => SetVisible(false);

        // [CHANGED] Hidden by transparency, not by switching it off: TMP recomputes shrink-to-fit texts whenever they're
        // switched back on, which caused a hitch on every open (Mistress). Invisible, it takes no clicks.
        private void SetVisible(bool visible)
        {
            _group.alpha = visible ? 1f : 0f;
            _group.blocksRaycasts = visible;
        }

        private void BuildNext()
        {
            if (_director == null)
            {
                _director = SRSingleton<SceneContext>.Instance.AchievementsDirector;
                _text = SRSingleton<GameContext>.Instance.MessageDirector.GetBundle(Bundle);
                _director.GetOverallProgress(out int earned, out int total);
                _overall.text = GameText.Format("m.achieve_overall_progress", "{0} / {1}", earned, total);
            }
            var card = Card(_director, _text, _all[_next++]);
            KitBounce.AddTo(card).PlayIntro(0f); // pops in (shows at once when Menu Animations is off)
        }

        private bool _cascading;
        private static readonly AchievementsDirector.Achievement[] _all =
            (AchievementsDirector.Achievement[])Enum.GetValues(typeof(AchievementsDirector.Achievement));
        private int _next;
        private AchievementsDirector _director;
        private MessageBundle _text;
        private CanvasGroup _group;

        // One card: icon left (check mark on its corner once earned), name and requirement on the right, progress
        // bar at the bottom for counted, unearned achievements.
        private GameObject Card(AchievementsDirector director, MessageBundle text, AchievementsDirector.Achievement achievement)
        {
            string key = achievement.ToString().ToLowerInvariant();
            bool has = director.HasAchievement(achievement);
            director.GetProgress(achievement, out int progress, out int outOf);

            var card = Kit.Slot(_grid, UiStyle.DeviceCard);
            card.name = "Achievement " + key;
            card.raycastTarget = false;
            var rect = card.rectTransform;

            var icon = Kit.NewRect(rect, "Icon").gameObject.AddComponent<Image>();
            icon.sprite = director.GetAchievementImage(key, achievement);
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            icon.color = has ? Color.white : Unearned;
            var ir = icon.rectTransform;
            ir.anchorMin = ir.anchorMax = ir.pivot = new Vector2(0f, 0.5f);
            ir.sizeDelta = new Vector2(IconSize, IconSize);
            ir.anchoredPosition = new Vector2(CardPadding, 0f);

            if (has)
            {
                var check = Kit.Picture(icon.transform, "Earned", UiSprites.Checkmark, Color.white);
                check.raycastTarget = false;
                var cr = check.rectTransform;
                cr.anchorMin = cr.anchorMax = cr.pivot = new Vector2(1f, 0f);
                cr.sizeDelta = new Vector2(CheckSize, CheckSize);
                cr.anchoredPosition = new Vector2(CheckSize * 0.25f, -CheckSize * 0.1f);
            }

            float textLeft = CardPadding * 2f + IconSize;
            bool counted = outOf > 1 && !has;
            var name = Kit.Label(rect, text.Xlate("t." + key), NameSize, UiStyle.TextDark, TextAlignmentOptions.TopLeft);
            name.fontStyle = FontStyles.Bold;
            name.enableWordWrapping = true;
            name.enableAutoSizing = true;
            name.fontSizeMin = RequirementSize;
            name.fontSizeMax = NameSize;
            Kit.Fill(name.rectTransform, textLeft, CardSize.y * 0.62f, CardPadding, CardPadding);

            var requirement = Kit.Label(rect, text.Xlate("m.reqmt." + key), RequirementSize, UiStyle.TextDark, TextAlignmentOptions.TopLeft);
            requirement.enableWordWrapping = true;
            requirement.enableAutoSizing = true;
            requirement.fontSizeMin = ProgressSize - 3f;
            requirement.fontSizeMax = RequirementSize;
            float requirementBottom = counted ? CardPadding + BarHeight + 8f : CardPadding;
            Kit.Fill(requirement.rectTransform, textLeft, requirementBottom, CardPadding, CardSize.y * 0.38f + 2f);

            if (counted) ProgressBar(rect, textLeft, progress, outOf);
            return card.gameObject;
        }

        // A track with a pink fill and "x / y" on it (vanilla: StatusBar + m.achieve_progress).
        private static void ProgressBar(RectTransform card, float left, int progress, int outOf)
        {
            var track = Kit.Slot(card, UiStyle.DevicePanel);
            track.raycastTarget = false;
            var tr = track.rectTransform;
            tr.anchorMin = new Vector2(0f, 0f);
            tr.anchorMax = new Vector2(1f, 0f);
            tr.pivot = new Vector2(0.5f, 0f);
            tr.offsetMin = new Vector2(left, CardPadding);
            tr.offsetMax = new Vector2(-CardPadding, CardPadding + BarHeight);

            float fraction = Mathf.Clamp01(outOf > 0 ? (float)progress / outOf : 0f);
            var fill = Kit.Picture(track.transform, "Fill", UiSprites.Slot, UiStyle.Pink, UiStyle.CornersSliderFill);
            fill.raycastTarget = false;
            var fr = fill.rectTransform;
            fr.anchorMin = Vector2.zero;
            fr.anchorMax = new Vector2(fraction, 1f);
            fr.offsetMin = fr.offsetMax = Vector2.zero;
            fill.enabled = fraction > 0f;

            var label = Kit.Label(track.transform, GameText.Format("m.achieve_progress", "{0} / {1}", progress, outOf),
                                  ProgressSize, UiStyle.TextDark, TextAlignmentOptions.Center);
            Kit.Fill(label.rectTransform, 0f, 0f, 0f, 0f);
        }
    }
}
