using UnityEngine;
using Slimecow.Core.Lang;
using Slimecow.Core.SaveData;

namespace Slimecow.Core.UI
{
    // [CHANGED] 2026-12-02: new (Mistress; docs/design.md → "New Game and Load Game" → Layout). The New Game window's
    // Boarding page: save slot name ("Ranch N"), save slot icon (pop-up), the character name (shown only) and the emergency
    // contact (7Zee Emergency Contact Services, does nothing in v1). Filled in slice 2.
    // [PERFORMANCE] Built on its first visit per open; nothing per frame.

    /// <summary>The New Game window's Boarding page.</summary>
    internal sealed class UINewGameBoarding : UINewGamePage
    {
        public override string Title => CoreUITexts.NewGameBoarding.Value;

        public override void Build(RectTransform area, Color windowColor, SaveSlotSetup setup) { }
    }
}
