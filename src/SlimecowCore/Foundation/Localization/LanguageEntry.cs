namespace Slimecow.Core.Foundation
{
    // [CHANGED] 2026-12-01: new (Mistress: English lives in code next to its key; docs/plan.md → "Localization"). One
    // text: its key and its English, declared once (e.g. in Lang/CoreUITexts) and shown in the current language.
    // [SOURCE] General i18n practice (a key with a default text).
    // [PERFORMANCE] Value is one dictionary lookup; nothing is built per call.

    /// <summary>One of our texts: a key plus its English. Create with <see cref="LanguageLibrary.Text"/>.</summary>
    public sealed class LanguageEntry
    {
        /// <summary>The key, e.g. "core.ui.pause.quit_to_menu" (module.area.…).</summary>
        public string Key { get; }

        /// <summary>The English text (the built-in language and the fallback). Never null.</summary>
        public string English { get; }

        internal LanguageEntry(string key, string english)
        {
            Key = key;
            English = english ?? "";
        }

        /// <summary>The text in the current language, else <see cref="English"/>. Never null.</summary>
        public string Value => LanguageLibrary.Translate(this);

        /// <summary>
        /// <see cref="Value"/> with <c>{0}</c>-style placeholders filled in. A translation that can't be formatted falls
        /// back to the English (logged once). Never throws.
        /// </summary>
        public string Format(params object[] args) => LanguageLibrary.Format(this, args);

        /// <summary>The text in the current language (same as <see cref="Value"/>).</summary>
        public override string ToString() => Value;
    }
}
