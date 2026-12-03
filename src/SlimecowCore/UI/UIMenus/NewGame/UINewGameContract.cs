using UnityEngine;
using Slimecow.Core.Lang;

namespace Slimecow.Core.UI
{
    // [CHANGED] 2026-12-02: new (Mistress; docs/design.md → "New Game and Load Game" → Layout). The New Game window's
    // Contract page: the game mode as the contract with 7Zee: three columns (game mode, difficulty, gameplay), a description
    // box; Add Modifier and the contract summary have their slots, hidden in v1. Filled in slice 3.
    // [PERFORMANCE] Built on its first visit per open; nothing per frame.

    /// <summary>The New Game window's Contract page.</summary>
    internal sealed class UINewGameContract : UINewGamePage
    {
        public override string Title => CoreUITexts.NewGameContract.Value;

        public override void Build(RectTransform area, Color windowColor) { }
    }
}
