using SlimecowCore.UI.Kit;
using UnityEngine;

namespace SlimecowCore.UI
{
    // [CHANGED] The main menu's Continue button shows the save it will load as its tooltip (Mistress): a display-only
    // save card, on its own, as wide as in the Save Manager. Mouse: after the usual tooltip delay, at the cursor;
    // keyboard / gamepad: beside the button.
    // - The save is the game's own choice: AutoSaveDirector.GetSaveToContinue (what Continue loads).
    // - Built per menu load, rebuilt when one of our windows closes (a save may have been deleted / edited / added).
    // [SOURCE] MainMenuUI decompile (continueBtn, MaybeShowContinue → AutoSaveDirector.HasContinue, ContinueGame →
    //          GetSaveToContinue); KitTooltip content mode.
    // [PERFORMANCE] One card build + one save-info file read per menu load / window close. Nothing on hover.

    /// <summary>Hooks the Continue button's save-card tooltip. <see cref="Attach"/> per menu load.</summary>
    internal static class ContinuePreview
    {
        private const string HolderName = "Slimecow Continue Preview";
        private const float Width = 1120f; // as in the Save Manager (window 1200 minus its side padding and list inset)

        private static GameObject _holder;          // inactive home of the card while it isn't shown
        private static RectTransform _card;
        private static KitTooltipTrigger _trigger;

        /// <summary>Adds the tooltip to <paramref name="menu"/>'s Continue button and builds the card. Fail soft.</summary>
        internal static void Attach(MainMenuUI menu)
        {
            try
            {
                var button = menu != null ? menu.continueBtn : null;
                if (button == null) { Main.Log.Warn("ContinuePreview: Continue button not found; no save preview."); return; }
                _trigger = button.GetComponent<KitTooltipTrigger>();
                if (_trigger == null) _trigger = button.gameObject.AddComponent<KitTooltipTrigger>();

                _holder = new GameObject(HolderName, typeof(RectTransform));
                _holder.transform.SetParent(menu.transform, false);
                _holder.SetActive(false);
                Refresh();
            }
            catch (System.Exception e) { Main.Log.Error("ContinuePreview: setting up failed: " + e); }
        }

        /// <summary>Rebuilds the card for the current Continue save (none = no tooltip). No-op outside the menu.</summary>
        internal static void Refresh()
        {
            if (_trigger == null || _holder == null) return; // menu gone (destroyed objects compare equal to null)
            try
            {
                if (_card != null) Object.Destroy(_card.gameObject);
                _card = null;
                _trigger.Content = null;

                var saves = SRSingleton<GameContext>.Instance.AutoSaveDirector;
                if (!saves.HasContinue()) return;
                var summary = saves.GetSaveToContinue();
                if (summary == null) return;
                // Built while the holder is active: TMP measures nothing on inactive objects (the columns collapsed,
                // Mistress's test). Hidden again in the same frame, so it's never drawn here.
                _holder.SetActive(true);
                try { _card = SaveCard.CreatePreview(_holder.transform, summary, Width); }
                finally { _holder.SetActive(false); }
                _trigger.Content = _card;
            }
            catch (System.Exception e) { Main.Log.Error("ContinuePreview: building the card failed: " + e); }
        }
    }
}
