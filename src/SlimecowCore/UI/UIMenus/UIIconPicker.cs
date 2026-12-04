using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Slimecow.Core.Audio;
using Slimecow.Core.Foundation;
using Slimecow.Core.Lang;
using Slimecow.Core.SettingsData;

namespace Slimecow.Core.UI
{
    // [CHANGED] 2026-12-02: new (Mistress: one icon picker for save slots and career profiles; where the icons come from
    // changes later, e.g. achievement icons). A layer window with a grid of icons; the current one in Phosphor Core.
    // Clicking an icon picks it and closes the window. Icons are ids ("game:<Identifiable id>" for the game's set,
    // UICareerButton.GameIconPrefix); SpriteFor / GameId read them back.
    // [SOURCE] UICareerCreate's icon grid (moved here as the shared piece; the Career window switches to it later);
    //          NewGameUI.availIconIds (the game's save-slot set), LookupDirector.GetIcon.
    // [PERFORMANCE] Built when opened (one cell per icon, ~20); nothing per frame. The game's set is read per open.

    /// <summary>The shared icon picker. Open with <see cref="Open"/>.</summary>
    internal sealed class UIIconPicker
    {
        /// <summary>The window's layer id (one at a time).</summary>
        public const string LayerId = "IconPicker";
        private const int Columns = 6;
        private const float Cell = 96f, CellPadding = 8f, CellGap = 8f;
        private static readonly Vector2 WindowSize = new Vector2(
            Columns * Cell + (Columns - 1) * CellGap + 2f * UIWindow.Padding + 2f * 8f + UIScrollList.BarWidth + UIScrollList.BarGap,
            620f);

        /// <summary>One icon on offer: its stored id and its picture (may be null).</summary>
        public struct Choice
        {
            public string Id;
            public Sprite Sprite;
        }

        private readonly IList<Choice> _choices;
        private readonly string _selected;
        private readonly Action<string> _onPick;
        private UIMenuLayer _layer;

        private UIIconPicker(IList<Choice> choices, string selected, Action<string> onPick)
        {
            _choices = choices;
            _selected = selected;
            _onPick = onPick;
        }

        /// <summary>
        /// Opens the picker over everything with <paramref name="choices"/> (e.g. <see cref="GameIcons"/>),
        /// <paramref name="selected"/> (an id, may be null) shown as current. A click calls <paramref name="onPick"/>
        /// with the icon's id and closes. Replaces an open picker. <paramref name="scaleFrom"/>: a canvas to scale like.
        /// </summary>
        public static void Open(IList<Choice> choices, string selected, Action<string> onPick, Canvas scaleFrom)
        {
            if (UILayerStack.CloseIfSameOpener(LayerId)) return; // [CHANGED] 2026-12-04: its button closes it again
            UILayerStack.Close(UILayerStack.Find(LayerId));
            var picker = new UIIconPicker(choices ?? new Choice[0], selected, onPick);
            UILayerStack.OpenLayer(LayerId, picker.Build, scaleFrom);
        }

        // ---- Icon sources -------------------------------------------------------------------------------------------

        /// <summary>The game's save-slot icons (its New Game window's set, read from the main menu). Empty if not found.</summary>
        public static List<Choice> GameIcons()
        {
            var list = new List<Choice>();
            var menu = VanillaMainMenu.Menu();
            var newGame = menu != null && menu.newGameUI != null ? menu.newGameUI.GetComponent<NewGameUI>() : null;
            if (newGame == null || newGame.availIconIds == null)
            {
                Main.Log.Warn("UIIconPicker: the game's save icons weren't found.");
                return list;
            }
            foreach (var id in newGame.availIconIds)
                list.Add(new Choice { Id = UICareerButton.GameIconPrefix + id, Sprite = GameSprite(id) });
            return list;
        }

        /// <summary>The game's Identifiable id in an icon id ("game:PINK_SLIME"), or null when it isn't one.</summary>
        public static Identifiable.Id? GameId(string iconId)
        {
            if (string.IsNullOrEmpty(iconId) || !iconId.StartsWith(UICareerButton.GameIconPrefix, StringComparison.Ordinal)) return null;
            string name = iconId.Substring(UICareerButton.GameIconPrefix.Length);
            if (!Enum.IsDefined(typeof(Identifiable.Id), name)) return null;
            return (Identifiable.Id)Enum.Parse(typeof(Identifiable.Id), name);
        }

        /// <summary>The picture for an icon id (the game's, or [CHANGED] 2026-12-04 a bundled one by name), or null.</summary>
        public static Sprite SpriteFor(string iconId)
        {
            var id = GameId(iconId);
            if (id != null) return GameSprite(id.Value);
            return !string.IsNullOrEmpty(iconId) && UISpriteLibrary.HasBundled(iconId) ? UISpriteLibrary.Get(iconId) : null;
        }

        private static Sprite GameSprite(Identifiable.Id id)
        {
            var lookup = SRSingleton<GameContext>.Instance != null ? SRSingleton<GameContext>.Instance.LookupDirector : null;
            if (lookup == null) return null;
            try { return lookup.GetIcon(id); }
            catch (Exception e) { Main.Log.Warn($"UIIconPicker: no icon for {id}: {e.Message}"); return null; }
        }

        // ---- Window -------------------------------------------------------------------------------------------------

        private bool Build(UIMenuLayer layer)
        {
            _layer = layer;
            var window = UIWindow.Add(layer.Content, CoreUITexts.IconPickerTitle.Value, WindowSize, layer.Close, footer: true);
            var list = UIScrollList.Add(window.Content, window.Color);
            UIStretch.Fill(list.Root);

            var grid = new GameObject("Icons", typeof(RectTransform)).AddComponent<GridLayoutGroup>();
            grid.transform.SetParent(list.Content, false);
            grid.cellSize = new Vector2(Cell, Cell);
            grid.spacing = new Vector2(CellGap, CellGap);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = Columns;
            grid.childAlignment = TextAnchor.UpperCenter;

            var normal = UIColorShades.Row(window.Color);
            var current = ColorPresetLibrary.Get(ColorPresetLibrary.PhosphorCore);
            for (int i = 0; i < _choices.Count; i++) AddCell(grid.transform, _choices[i], _choices[i].Id == _selected ? current : normal);

            UIBounce.AddIntroOnly(window.Root.gameObject);
            UIStagger.AddTo(window.Root.gameObject).Play();
            return true;
        }

        private void AddCell(Transform grid, Choice choice, Color color)
        {
            var cell = UISpriteImage.Add(grid, "Icon " + choice.Id, UISpriteLibrary.Slot, Color.white, UIStyle.CornersSmall);
            var button = cell.gameObject.AddComponent<Button>();
            button.targetGraphic = cell;
            UIColorShades.ApplyStates(button, color);
            string id = choice.Id;
            button.onClick.AddListener(() => Pick(id));
            SoundEffectTrigger.ClickSound(button); // [CHANGED] 2026-12-03: click sound (mouse or key)
            UIBounce.AddTo(cell.gameObject).Lift = true;

            var image = new GameObject("Image", typeof(RectTransform)).AddComponent<Image>();
            image.transform.SetParent(cell.transform, false);
            UIStretch.Fill(image.rectTransform, CellPadding, CellPadding, CellPadding, CellPadding);
            image.sprite = choice.Sprite;
            image.enabled = choice.Sprite != null;
            image.preserveAspect = true;
            image.raycastTarget = false;
        }

        private void Pick(string id)
        {
            try { _onPick?.Invoke(id); }
            catch (Exception e) { Main.Log.Error("UIIconPicker: the pick handler failed: " + e); }
            _layer.Close();
        }
    }
}
