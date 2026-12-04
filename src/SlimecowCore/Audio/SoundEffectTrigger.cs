using TMPro;
using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Slimecow.Core.Audio
{
    // [CHANGED] 2026-12-03: new (Mistress: bubble hover / press sounds, title clicks). Plays a SoundEffectLibrary sound when
    // the element is hovered, pressed or clicked; any of the three may be empty. Added to any UI element with a raycast
    // target. A Selectable that isn't interactable stays quiet. Only the three handlers are implemented, so scrolling and
    // dragging still reach the lists behind (Unity's EventTrigger takes every event).
    // [SOURCE] Unity EventSystem pointer handlers; the game's UIAudioSource (a sound component per button).
    // [PERFORMANCE] Nothing per frame; one SoundEffectLibrary.Play per event.

    /// <summary>Hover / press / click sounds for a UI element. Add with <see cref="AddTo"/>.</summary>
    public sealed class SoundEffectTrigger : MonoBehaviour, IPointerEnterHandler, IPointerDownHandler, IPointerClickHandler
    {
        /// <summary>Played on hover (null: none).</summary>
        public string Hover;
        /// <summary>Played when pressed (null: none).</summary>
        public string Press;
        /// <summary>Played on a click (pressed and released on it; null: none).</summary>
        public string Click;

        /// <summary>
        /// [CHANGED] 2026-12-03 (Mistress: a menu button pressed while its menu is open only plays the close sound): while
        /// this returns true, <see cref="Press"/> stays quiet. Null: always plays.
        /// </summary>
        public Func<bool> QuietPress;

        private Selectable _selectable;

        /// <summary>
        /// [CHANGED] 2026-12-03: keeps <paramref name="go"/>'s press sound quiet while <paramref name="condition"/> is true
        /// (adds the trigger if needed, its sounds untouched). Null-safe.
        /// </summary>
        public static void QuietPressWhen(GameObject go, Func<bool> condition)
        {
            if (go == null) return;
            var trigger = go.GetComponent<SoundEffectTrigger>();
            if (trigger == null) trigger = go.AddComponent<SoundEffectTrigger>();
            trigger.QuietPress = condition;
        }

        /// <summary>Adds the trigger to <paramref name="go"/> once (or returns the one there) and sets its sounds. Null-safe.</summary>
        public static SoundEffectTrigger AddTo(GameObject go, string hover = null, string press = null, string click = null)
        {
            if (go == null) return null;
            var trigger = go.GetComponent<SoundEffectTrigger>();
            if (trigger == null) trigger = go.AddComponent<SoundEffectTrigger>();
            trigger.Hover = hover;
            trigger.Press = press;
            trigger.Click = click;
            return trigger;
        }

        /// <summary>
        /// Switches off the game's own click sound on <paramref name="control"/>: its UIAudioSource.PlayClick listener on
        /// a Button's click or a dropdown's value change (set in the game's prefab). Its other listeners stay. Null-safe.
        /// </summary>
        // [SOURCE] Export Game Sounds' main menu table: every button calls UIAudioSource.PlayClick from onClick.
        // [PERFORMANCE] Once per control, a walk over its few persistent listeners.
        public static void MuteGameClick(Selectable control)
        {
            if (control is Button button) Mute(button.onClick);
            else if (control is TMP_Dropdown dropdown) Mute(dropdown.onValueChanged);
        }

        private const string GameClickMethod = nameof(UIAudioSource.PlayClick);

        private static void Mute(UnityEventBase e)
        {
            for (int i = 0; i < e.GetPersistentEventCount(); i++)
                if (e.GetPersistentTarget(i) is UIAudioSource && e.GetPersistentMethodName(i) == GameClickMethod)
                    e.SetPersistentListenerState(i, UnityEventCallState.Off);
        }

        /// <summary>
        /// [CHANGED] 2026-12-03 (Mistress: every button clicks, with the mouse or its key): plays
        /// <see cref="SoundEffectLibrary.ButtonClick"/> whenever <paramref name="button"/> is clicked: a listener on its
        /// click event, which its keycap fires too. Null-safe.
        /// </summary>
        // [PERFORMANCE] One listener per button (a static method, no closure); one Play per click.
        public static void ClickSound(Button button)
        {
            if (button != null) button.onClick.AddListener(PlayClick);
        }

        /// <summary>
        /// [CHANGED] 2026-12-03: the click sound for controls without a click event (dropdowns, checkboxes, list rows):
        /// played on a mouse click on <paramref name="go"/>. Keeps any hover / press sounds it has. Null-safe.
        /// </summary>
        public static void ClickSoundOnPointer(GameObject go)
        {
            if (go == null) return;
            var trigger = go.GetComponent<SoundEffectTrigger>();
            if (trigger == null) trigger = go.AddComponent<SoundEffectTrigger>();
            trigger.Click = SoundEffectLibrary.ButtonClick;
        }

        private static void PlayClick() => SoundEffectLibrary.Play(SoundEffectLibrary.ButtonClick);

        private void Awake() => _selectable = GetComponent<Selectable>();

        public void OnPointerEnter(PointerEventData e) => PlayIf(Hover);
        public void OnPointerDown(PointerEventData e)
        {
            if (e.button != PointerEventData.InputButton.Left) return;
            if (QuietPress != null && Quiet()) return;
            PlayIf(Press);
        }

        private bool Quiet()
        {
            try { return QuietPress(); }
            catch (Exception ex) { Main.Log.Error("SoundEffectTrigger: the quiet check failed: " + ex.Message); return false; }
        }
        public void OnPointerClick(PointerEventData e) { if (e.button == PointerEventData.InputButton.Left) PlayIf(Click); }

        private void PlayIf(string sound)
        {
            if (string.IsNullOrEmpty(sound)) return;
            if (_selectable != null && !_selectable.IsInteractable()) return;
            SoundEffectLibrary.Play(sound);
        }
    }
}
