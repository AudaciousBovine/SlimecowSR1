using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Slimecow.Core.Lang;
using Slimecow.Core.SaveData;
using Slimecow.Core.SettingsData;

namespace Slimecow.Core.UI
{
    // [CHANGED] 2026-12-02: new (Mistress, Career slice 3c). The Delete Career Profile window, opened from the Career
    // Profiles menu for the current profile (never Beatrix):
    //   "Delete "Name"? Saves: N" / the warning (Boom)
    //   [Delete and Keep Saves (hold, tooltip)]  [Delete Saves Forever (hold)]  (no saves: only [Delete Profile (hold)])
    // [CHANGED] 2026-12-03 (Mistress): the hold buttons sit in the panel under the message (were in the footer), renamed.
    // Moving puts the games into the game's own folder as Beatrix's (CareerSaveFolder.MoveToBeatrix); deleting removes
    // the profile's folder. Then the profile goes (Beatrix becomes current), a toast says what happened, and the menu
    // rebuilds. If the saves couldn't be moved / deleted, the profile stays and a toast says so. Esc / the keycap cancel.
    // [SOURCE] Our UIConfirmDialog (layout), UIColorPicker's hold Delete (UIHoldButton), UIToast.
    // [PERFORMANCE] Built per open (one folder listing for the save count); the file work runs once on the answer.

    /// <summary>The Delete Career Profile window. Open with <see cref="Open"/>.</summary>
    internal sealed class UICareerDelete
    {
        /// <summary>The window's layer id (one at a time).</summary>
        public const string LayerId = "CareerDelete";
        private static readonly Vector2 WindowSize = new Vector2(760f, 380f); // FooterWidth below uses the 760
        // [CHANGED] 2026-12-02: 260 (was 300); long text shrinks to fit. 2026-12-03: centred in the panel's bottom.
        private const float ButtonWidth = 260f, ButtonGap = 16f, MessagePadding = 16f;
        private const float ButtonsBottom = MessagePadding;                                  // from the panel's bottom
        private const float MessageBottom = ButtonsBottom + UICapsuleButton.Height + MessagePadding; // the text above them

        private readonly CareerProfile _profile;
        private readonly Action _deleted;

        private UICareerDelete(CareerProfile profile, Action deleted) { _profile = profile; _deleted = deleted; }

        /// <summary>
        /// Asks how to delete <paramref name="profile"/> (Beatrix: nothing happens). <paramref name="deleted"/> runs after
        /// it's gone. <paramref name="scaleFrom"/>: a game canvas.
        /// </summary>
        public static void Open(CareerProfile profile, Canvas scaleFrom, Action deleted)
        {
            if (profile == null || profile.BuiltIn) return;
            var window = new UICareerDelete(profile, deleted);
            UILayerStack.OpenLayer(LayerId, window.Build, scaleFrom);
        }

        private bool Build(UIMenuLayer layer)
        {
            int saves = CareerStats.Saves(_profile);
            var window = UIWindow.Add(layer.Content, CoreUITexts.CareerDeleteTitle.Value, WindowSize, layer.Close, footer: true);
            var panel = UISpriteImage.Add(window.Content, "Panel", UISpriteLibrary.Panel, UIColorShades.Panel(window.Color));
            UIStretch.Fill(panel.rectTransform);
            var text = UILabel.Add(panel.transform, Message(saves), UIStyle.BodySize, UILabel.TextOnLight, TextAlignmentOptions.Center);
            text.enableWordWrapping = true;
            UIStretch.Fill(text.rectTransform, MessagePadding, MessageBottom, MessagePadding, MessagePadding);
            var buttons = panel.transform;

            if (saves > 0)
            {
                // [CHANGED] 2026-12-02 (Mistress): a hold button too, "Delete and Move Saves", the tooltip says where to
                var move = UIHoldButton.Add(buttons, CoreUITexts.CareerDeleteMove.Value, ButtonWidth, MoveAndDelete);
                UITooltip.SetText(move.gameObject, CoreUITexts.CareerDeleteMoveTip.Value);
                Place(move.transform, -(ButtonWidth + ButtonGap) / 2f);
                Place(UIHoldButton.Add(buttons, CoreUITexts.CareerDeleteAll.Value, ButtonWidth, DeleteAll).transform,
                      (ButtonWidth + ButtonGap) / 2f);
            }
            else Place(UIHoldButton.Add(buttons, CoreUITexts.CareerDeleteProfile.Value, ButtonWidth, DeleteAll).transform, 0f);

            UIBounce.AddIntroOnly(window.Root.gameObject);
            UIStagger.AddTo(window.Root.gameObject).Play();
            return true;
        }

        // The question, the save count and (with saves) the warning in Boom's colour.
        private string Message(int saves)
        {
            string message = CoreUITexts.CareerDeleteMessage.Format(_profile.Name, saves);
            if (saves == 0) return message;
            string boom = ColorUtility.ToHtmlStringRGB(ColorPresetLibrary.Get(ColorPresetLibrary.BoomSlime));
            return message + "\n\n<color=#" + boom + ">" + CoreUITexts.CareerDeleteWarning.Value + "</color>";
        }

        private static void Place(Transform button, float x)
        {
            var rect = (RectTransform)button;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f); // the panel's bottom centre
            rect.pivot = new Vector2(0.5f, 0.5f); // shakes and pops around its centre
            rect.anchoredPosition = new Vector2(x, ButtonsBottom + UICapsuleButton.Height / 2f);
        }

        // ---- The answers --------------------------------------------------------------------------------------------

        private void MoveAndDelete()
        {
            if (!CareerSaveFolder.MoveToBeatrix(_profile, out int games)) { Failed(); return; }
            Finish(CoreUITexts.CareerDeletedMoved.Format(_profile.Name, games));
        }

        private void DeleteAll()
        {
            if (!CareerSaveFolder.DeleteSaves(_profile)) { Failed(); return; }
            Finish(CoreUITexts.CareerDeletedGone.Format(_profile.Name));
        }

        private void Finish(string description)
        {
            CareerLibrary.Delete(_profile); // Beatrix becomes current if it was
            Close();
            UIToast.Show(CoreUITexts.CareerDeleted.Value, description, UISpriteLibrary.IconCheckmark, UIToastStyle.Success);
            try { _deleted?.Invoke(); }
            catch (Exception e) { Main.Log.Error("UICareerDelete: the deleted handler failed: " + e); }
        }

        private static void Failed()
        {
            Close();
            UIToast.Show(CoreUITexts.CareerDeleteFailed.Value, CoreUITexts.CareerDeleteFailedText.Value, UISpriteLibrary.IconRevert, UIToastStyle.Warning);
        }

        private static void Close() => UILayerStack.Close(UILayerStack.Find(LayerId));
    }
}
