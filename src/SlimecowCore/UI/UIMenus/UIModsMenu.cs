using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using SRML;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SlimecowCore
{
    // The Mods menu (Mistress, 2026-11-26; replaces SRML's own): a layer window listing the loaded mods on the left
    // (slot cards: name + version; the selected one in Phosphor Core yellow) and the selected mod's info on the right
    // (name heading, Author / Version / Dependencies, description). Footer: open the Mods / Config folders. The header
    // shows the count ("Mods (3)", Mistress).
    // [CHANGED] 2026-11-26: new, the first real menu layer.
    // [SOURCE] Mistress's sketch (SRML's mod menu for the content); SRML data through SrmlMods.
    // [PERFORMANCE] Built once per open (a card per mod, 3 info slots). Picking a card swaps 3 texts and 2 card
    //               colours; nothing per frame. Text labels are English for now (Localization comes later).
    // Opened from the main menu's Mods button (TitleButtons hooks it).

    /// <summary>The Mods menu. Open with <see cref="Open"/>.</summary>
    internal sealed class UIModsMenu
    {
        /// <summary>The menu's layer id (one at a time).</summary>
        public const string LayerId = "Mods";
        private static readonly Vector2 WindowSize = new Vector2(1100f, 680f);
        private const float ListWidth = 320f;
        private const float ColumnGap = 8f;
        private const float FolderButtonWidth = 260f;
        private const float FooterGap = 8f;

        // Text (English for now; Features/Localization later).
        private const string Title = "Mods";
        private const string AuthorLabel = "Author: ";
        private const string VersionLabel = "Version: ";
        private const string DependenciesLabel = "Dependencies: ";
        private const string NoDependencies = "None";
        private const string NoDescription = "No description.";
        private const string OpenModsText = "Open Mods Folder";
        private const string OpenConfigText = "Open Config Folder";

        private readonly List<SRModInfo> _mods;
        private readonly List<Button> _cards = new List<Button>();
        private Color _windowColor, _cardColor, _selectedColor;
        private TextMeshProUGUI _name, _details, _description;
        private UIScrollList _info;
        private int _selected = -1;

        private UIModsMenu(List<SRModInfo> mods) { _mods = mods; }

        /// <summary>Opens the Mods menu on top (or brings it to the front). <paramref name="scaleFrom"/>: a game canvas.</summary>
        public static void Open(Canvas scaleFrom)
        {
            UILayerStack.OpenLayer(LayerId, layer => new UIModsMenu(SrmlMods.Loaded()).Build(layer), scaleFrom);
        }

        private bool Build(UIMenuLayer layer)
        {
            var window = UIWindow.Add(layer.Content, Title + " (" + _mods.Count + ")", WindowSize, layer.Close, footer: true);
            _windowColor = window.Color;
            _cardColor = UIColorShades.Row(_windowColor);
            _selectedColor = ColorPresetLibrary.Get(ColorPresetLibrary.PhosphorCore);

            BuildList(window.Content);
            BuildInfo(window.Content);
            BuildFooter(window.Footer);
            if (_mods.Count > 0) Select(0);
            PlayEntrance(window.Root);
            Main.Log.Debug($"UIModsMenu: opened with {_mods.Count} mods.");
            return true;
        }

        // [CHANGED] Mistress: the menu pops in on every open (it's built fresh each time): the window first, then its
        // parts top to bottom (cards, scroll handles, info cards, footer buttons, the Esc key), UIStagger's 0.04 s apart.
        private void PlayEntrance(RectTransform window)
        {
            UIBounce.AddIntroOnly(window.gameObject);
            UIBounce.AddIntroOnly(_name.transform.parent.gameObject);
            UIBounce.AddIntroOnly(_details.transform.parent.gameObject);
            UIBounce.AddIntroOnly(_description.transform.parent.gameObject);
            UIStagger.AddTo(window.gameObject).Play();
        }

        // ---- Left: the mod cards ------------------------------------------------------------------------------------

        private void BuildList(RectTransform content)
        {
            var list = UIScrollList.Add(content, _windowColor);
            var rect = list.Root;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = new Vector2(ListWidth, 0f);

            for (int i = 0; i < _mods.Count; i++) _cards.Add(AddCard(list.Content, _mods[i], i));
        }

        private Button AddCard(Transform parent, SRModInfo mod, int index)
        {
            var card = UISlotCard.Add(parent, _windowColor);
            // [CHANGED] Mistress: name centred, version right-aligned.
            UILabel.Add(card.transform, mod.Name ?? mod.Id, UIStyle.BodySize, UILabel.TextOnLight, TextAlignmentOptions.Center);
            UILabel.Add(card.transform, mod.Version.ToString(), UIStyle.SmallSize, UILabel.TextOnLight, TextAlignmentOptions.MidlineRight);

            var button = card.gameObject.AddComponent<Button>();
            button.targetGraphic = card;
            UIColorShades.ApplyStates(button, _cardColor);
            button.onClick.AddListener(() => Select(index));
            UIBounce.AddTo(card.gameObject).Lift = true;
            return button;
        }

        // ---- Right: the selected mod's info -------------------------------------------------------------------------

        private void BuildInfo(RectTransform content)
        {
            _info = UIScrollList.Add(content, _windowColor, autoHideBar: true);
            var rect = _info.Root;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(ListWidth + ColumnGap, 0f);
            rect.offsetMax = Vector2.zero;

            _name = UISlotCard.AddText(_info.Content, _windowColor, "", UIStyle.HeaderSize);
            _name.fontStyle = FontStyles.Bold;
            _name.alignment = TextAlignmentOptions.Center; // [CHANGED] Mistress: the title centred
            _details = UISlotCard.AddText(_info.Content, _windowColor, "");
            _description = UISlotCard.AddText(_info.Content, _windowColor, "");
        }

        private void Select(int index)
        {
            if (index < 0 || index >= _mods.Count) return;
            if (_selected >= 0 && _selected < _cards.Count) UIColorShades.ApplyStates(_cards[_selected], _cardColor);
            _selected = index;
            UIColorShades.ApplyStates(_cards[index], _selectedColor);

            var mod = _mods[index];
            _name.text = mod.Name ?? mod.Id;
            _details.text = AuthorLabel + mod.Author + "\n" + VersionLabel + mod.Version + "\n" + DependenciesLabel + Dependencies(mod);
            _description.text = string.IsNullOrEmpty(mod.Description) ? NoDescription : mod.Description;
            _info.Scroll.verticalNormalizedPosition = 1f; // back to the top
        }

        // "Name 1.0, Other 2.1", or None.
        private static string Dependencies(SRModInfo mod)
        {
            var deps = mod.Dependencies;
            if (deps == null || deps.Count == 0) return NoDependencies;
            var text = new StringBuilder();
            foreach (var dep in deps)
            {
                if (text.Length > 0) text.Append(", ");
                text.Append(SrmlMods.NameOf(dep.Key)).Append(' ').Append(dep.Value);
            }
            return text.ToString();
        }

        // ---- Footer: folders ----------------------------------------------------------------------------------------

        private static void BuildFooter(RectTransform footer)
        {
            AddFolderButton(footer, OpenModsText, 0f, () => SrmlMods.ModsFolder);
            AddFolderButton(footer, OpenConfigText, FolderButtonWidth + FooterGap, () => SrmlMods.ConfigFolder);
        }

        private static void AddFolderButton(RectTransform footer, string text, float x, Func<string> folder)
        {
            var pink = ColorPresetLibrary.Get(ColorPresetLibrary.PinkSlime);
            var button = UICapsuleButton.Add(footer, text, pink, new Vector2(FolderButtonWidth, 0f), () => OpenFolder(folder()));
            var rect = (RectTransform)button.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 0.5f);
            rect.anchoredPosition = new Vector2(x, 0f);
        }

        // Opens a folder in the system's file browser (made first if missing). Fail soft: logged.
        private static void OpenFolder(string path)
        {
            try
            {
                Directory.CreateDirectory(path);
                Application.OpenURL(new Uri(path).AbsoluteUri);
                Main.Log.Debug("UIModsMenu: opened " + path);
            }
            catch (Exception e) { Main.Log.Warn($"UIModsMenu: couldn't open '{path}': {e.Message}"); }
        }
    }
}
