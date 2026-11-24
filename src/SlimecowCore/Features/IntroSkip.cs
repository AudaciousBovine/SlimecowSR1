using System;
using DG.Tweening;
using HarmonyLib;
using InControl;
using SlimecowCore.UI.Kit;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SlimecowCore.Features
{
    // [CHANGED] New game intro (Mistress): the three-line text intro can always be skipped. The first key / click /
    // gamepad button shows "Hold Any Key To Skip"; holding any input for 0.5 s skips, the text filling darker from left
    // to right meanwhile (resets on release). The "Skip New Game Intro" setting skips it entirely.
    // [SOURCE] IntroUI decompile: OnEnable suppresses popups / tutorials / world sound and calls AnimateIntro, a DOTween
    //          sequence whose OnComplete is `endReached = true; Close()`; Close destroys the intro and OnDisable undoes
    //          the suppression. Skipping = running that same end early, so nothing is lost. There is no event or API
    //          for the intro, so a Harmony prefix on AnimateIntro (its single entry point) builds vanilla's sequence
    //          (same steps and timings) itself and keeps its handle, so a skip can kill it cleanly.
    //          Hold-to-skip with a fill: common game practice.
    // [PERFORMANCE] Once per new game. While the intro shows (~15 s): one input check per frame and, once the hint is
    //               up, one rect width set (IntroSkipper, destroyed with the intro).

    /// <summary>Makes the game's new game intro (IntroUI) skippable. Always on; the setting picks auto-skip.</summary>
    internal sealed class IntroSkip : FeatureBase
    {
        // Vanilla's timings (IntroUI.AnimateIntro), in seconds.
        private const float StartDelay = 0.25f, LineFade = 1f, LineGap = 1.5f, LastLineHold = 6f, PanelFade = 1f;

        public override string Name => "IntroSkip";
        public override bool ConfigEnabled => true; // always skippable; the setting only auto-skips

        [HarmonyPatch(typeof(IntroUI), nameof(IntroUI.AnimateIntro))]
        private static class AnimateIntroPatch
        {
            private static bool Prefix(IntroUI __instance)
            {
                try
                {
                    if (ModSettings.SkipIntro.Value)
                    {
                        Main.Log.Debug("IntroSkip: intro skipped (setting).");
                        End(__instance);
                        return false;
                    }
                    var sequence = Animate(__instance);
                    __instance.gameObject.AddComponent<IntroSkipper>().Init(__instance, sequence);
                    return false;
                }
                catch (Exception e)
                {
                    Main.Log.Error("IntroSkip: failed, the game's intro plays instead: " + e);
                    return true;
                }
            }
        }

        // Vanilla's sequence, same steps and timings.
        private static Sequence Animate(IntroUI intro) =>
            DOTween.Sequence()
                .PrependInterval(StartDelay)
                .Append(intro.introLine1.DOFade(1f, LineFade)).AppendInterval(LineGap)
                .Append(intro.introLine2.DOFade(1f, LineFade)).AppendInterval(LineGap)
                .Append(intro.introLine3.DOFade(1f, LineFade)).AppendInterval(LastLineHold)
                .Append(intro.introLine1.DOFade(0f, LineFade))
                .Join(intro.introLine2.DOFade(0f, LineFade))
                .Join(intro.introLine3.DOFade(0f, LineFade))
                .Append(intro.introCanvasGroup.DOFade(0f, PanelFade))
                .OnComplete(() => End(intro))
                .SetUpdate(true);

        /// <summary>The game's own end of the intro (its OnComplete): closing it restores popups, tutorials, sound.</summary>
        private static void End(IntroUI intro)
        {
            if (intro == null || intro.endReached) return; // already ending
            intro.endReached = true;
            intro.Close();
        }

        /// <summary>
        /// Lives on the intro while it plays: shows the hint on the first input, skips after a 0.5 s hold.
        /// </summary>
        private sealed class IntroSkipper : MonoBehaviour
        {
            private const float HoldSeconds = 0.5f;      // Mistress
            private const float HintFadeSeconds = 0.2f;
            private const string HintText = "Hold Any Key To Skip";
            private const float HintSize = 28f;
            private const float HintBottom = 60f;        // from the bottom of the screen

            private IntroUI _intro;
            private Sequence _sequence;
            private CanvasGroup _hint;
            private RectTransform _fill;  // masks the darker copy: its width = hold progress
            private float _hintWidth;
            private float _held;

            internal void Init(IntroUI intro, Sequence sequence)
            {
                _intro = intro;
                _sequence = sequence;
            }

            private void Update()
            {
                try
                {
                    var device = InputManager.ActiveDevice;
                    bool pressed = Input.anyKeyDown || (device != null && device.AnyButtonWasPressed);
                    bool holding = Input.anyKey || (device != null && device.AnyButtonIsPressed);
                    if (_hint == null)
                    {
                        if (!pressed) return;
                        BuildHint();
                    }
                    if (_hint.alpha < 1f) _hint.alpha = Mathf.Min(1f, _hint.alpha + Time.unscaledDeltaTime / HintFadeSeconds);

                    _held = holding ? _held + Time.unscaledDeltaTime : 0f;
                    float progress = Mathf.Clamp01(_held / HoldSeconds);
                    _fill.sizeDelta = new Vector2(_hintWidth * progress, _fill.sizeDelta.y);
                    if (progress < 1f) return;

                    Main.Log.Debug("IntroSkip: intro skipped (hold).");
                    if (_sequence != null && _sequence.IsActive()) _sequence.Kill();
                    End(_intro);
                    enabled = false;
                }
                catch (Exception e)
                {
                    Main.Log.Error("IntroSkip: skipping failed: " + e);
                    enabled = false;
                }
            }

            // Bottom centre of the intro: the text, plus a darker copy inside a left-anchored mask that grows with the hold.
            private void BuildHint()
            {
                var root = Kit.NewRect(transform, "Slimecow Skip Hint");
                root.anchorMin = root.anchorMax = root.pivot = new Vector2(0.5f, 0f);
                root.anchoredPosition = new Vector2(0f, HintBottom);
                _hint = root.gameObject.AddComponent<CanvasGroup>();
                _hint.alpha = 0f;
                _hint.blocksRaycasts = false;

                var text = Kit.Label(root, HintText, HintSize, UiStyle.IntroHint, TextAlignmentOptions.Center);
                var size = text.GetPreferredValues(HintText);
                _hintWidth = size.x;
                root.sizeDelta = size;
                Kit.Fill(text.rectTransform, 0f, 0f, 0f, 0f);

                _fill = Kit.NewRect(root, "Fill");
                _fill.anchorMin = Vector2.zero;
                _fill.anchorMax = new Vector2(0f, 1f);
                _fill.pivot = new Vector2(0f, 0.5f);
                _fill.offsetMin = Vector2.zero;
                _fill.offsetMax = Vector2.zero; // width set by the hold
                _fill.gameObject.AddComponent<RectMask2D>();

                var dark = Kit.Label(_fill, HintText, HintSize, UiStyle.IntroHintFill, TextAlignmentOptions.Center);
                var darkRect = dark.rectTransform; // full text size, pinned left, so the mask reveals it left to right
                darkRect.anchorMin = darkRect.anchorMax = darkRect.pivot = new Vector2(0f, 0.5f);
                darkRect.anchoredPosition = Vector2.zero;
                darkRect.sizeDelta = size;
            }

            private void OnDestroy()
            {
                if (_sequence != null && _sequence.IsActive()) _sequence.Kill(); // never left running on a destroyed intro
            }
        }
    }
}
