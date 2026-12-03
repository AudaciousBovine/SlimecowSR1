using UnityEngine;
using Slimecow.Core.Lang;
using Slimecow.Core.SaveData;

namespace Slimecow.Core.UI
{
    // [CHANGED] 2026-12-02: new (Mistress; docs/design.md → "New Game and Load Game" → Layout). The New Game window's
    // Summary page: everything on one screen; the window's Travel To The Range starts from here. Filled in slice 4.
    // [PERFORMANCE] Built on its first visit per open; nothing per frame.

    /// <summary>The New Game window's Summary page.</summary>
    internal sealed class UINewGameSummary : UINewGamePage
    {
        public override string Title => CoreUITexts.NewGameSummary.Value;

        public override void Build(RectTransform area, Color windowColor, SaveSlotSetup setup) { }
    }
}
