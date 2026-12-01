using TMPro;
using UnityEngine;
using Slimecow.Core.Foundation;

namespace Slimecow.Core.UI
{
    // [CHANGED] 2026-11-30: new (Mistress: Localization, docs/plan.md → "Localization"). Keeps a text in the current
    // language for pieces that stay on screen (menus built per open just use LanguageLibrary.Get). Listens to our own
    // LanguageLibrary.LanguageChanged, never the game's XlateText (CLAUDE.md).
    // Subscribes while enabled only (OnEnable / OnDisable): Unity skips OnDestroy on objects that were never active
    // (CLAUDE.md), and a hidden text refreshes when it shows again.
    // [SOURCE] General i18n practice (a localised-text component per label); the game's XlateText idea, our own event.
    // [PERFORMANCE] One lookup on enable and per language switch while enabled. Nothing per frame.

    /// <summary>Shows a <see cref="LanguageLibrary"/> text on a TMP text, kept in the current language.</summary>
    public sealed class UILanguageText : MonoBehaviour
    {
        private TMP_Text _text;
        private string _key;
        private object[] _args;

        /// <summary>
        /// Shows <paramref name="key"/> (with <c>{0}</c>-style <paramref name="args"/>, if any) on
        /// <paramref name="text"/> now and after every language switch. Reuses the component if the object has one.
        /// Returns null (nothing changed) if <paramref name="text"/> is null.
        /// </summary>
        public static UILanguageText Set(TMP_Text text, string key, params object[] args)
        {
            if (text == null) return null;
            var component = text.GetComponent<UILanguageText>();
            if (component == null) component = text.gameObject.AddComponent<UILanguageText>();
            component._text = text;
            component._key = key;
            component._args = args != null && args.Length > 0 ? args : null;
            component.Refresh();
            return component;
        }

        private void OnEnable()
        {
            LanguageLibrary.LanguageChanged += Refresh;
            Refresh(); // the language may have changed while hidden
        }

        private void OnDisable() => LanguageLibrary.LanguageChanged -= Refresh;

        private void Refresh()
        {
            if (_text == null || _key == null) return;
            _text.text = _args == null ? LanguageLibrary.Get(_key) : LanguageLibrary.Format(_key, _args);
        }
    }
}
