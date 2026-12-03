using UnityEngine;
using Slimecow.Core.Lang;
using Slimecow.Core.SaveData;

namespace Slimecow.Core.UI
{
    // [CHANGED] 2026-12-02: new (Mistress; docs/design.md → "New Game and Load Game" → Layout). The New Game window's
    // Supplies page: the gear you start with (Vacpack, Slimepedia); per-mode starting gear later. Filled in slice 4.
    // [PERFORMANCE] Built on its first visit per open; nothing per frame.

    /// <summary>The New Game window's Supplies page.</summary>
    internal sealed class UINewGameSupplies : UINewGamePage
    {
        public override string Title => CoreUITexts.NewGameSupplies.Value;

        public override void Build(RectTransform area, Color windowColor, SaveSlotSetup setup) { }
    }
}
