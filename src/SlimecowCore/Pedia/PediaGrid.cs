using System;
using System.Collections.Generic;
using SlimecowCore.UI;
using SlimecowCore.UI.Kit;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SlimecowCore.Pedia
{
    // [CHANGED] The device's left panel (Mistress): filter chips in their own frame above an icon grid of entries.
    // Filters (Mistress's rules):
    // - Left click = Contains (green), middle click = Include (yellow): selects this filter and replaces the other
    //   selected ones of its level (main filters, or the subfilters of the same main filter). Hold Shift to add to the
    //   selection instead. Clicking a filter that already has that mode deselects it.
    // - Right click toggles Hidden (red). Hidden filters stay until right-clicked again; selections don't clear them.
    // - Main filters are always shown (row 1); a selected main filter opens its subfilters (row 2, the frame grows).
    //   Choosing a subfilter keeps its main filter; deselecting / hiding a main filter clears its subfilters.
    // - Shown = (no Include set, or the entry has any Include tag) AND every Contains tag AND no Hidden tag.
    // Tiles: icon only, 5 per row, no backing (green on hover, dark green selected), name in a tooltip; locked
    // entries show as "???" and can be selected too (as vanilla). [CHANGED] Modes, the selected entry and the scroll are
    // kept per category for the session, across device opens (Mistress).
    // [SOURCE] Mistress's filter design; kit (KitFrameButton, KitScroll, GridLayoutGroup).
    // [PERFORMANCE] A category switch rebuilds its chips at once and its tiles one per frame (KitCascade); a filter click
    //               only toggles chips' and
    //               tiles' active state. Nothing per frame.

    /// <summary>Filter chips + entry grid in a panel. Owned by <see cref="PediaWindow"/>.</summary>
    internal sealed class PediaGrid
    {
        private const float Gap = 12f;
        private const int ChipColumns = 6;           // [CHANGED] Mistress
        private const float ChipSize = 80f, ChipGap = 8f, ChipInset = 13f, ChipCorners = 1.2f;
        private const int ChipFramePadding = 10;
        private const float ChipRowGap = 8f;         // main row ↔ subfilter row
        private const int TileColumns = 5;
        private const float TileSize = 98f, TileGap = 8f, TileInset = 12f, TileCorners = 1f;

        private readonly RectTransform _mainRow, _subRow;
        private readonly RectTransform _tileGrid;
        private readonly Action<PediaEntry> _onSelect;
        // [CHANGED] Remembered per category for the session, across device opens (Mistress): filter modes, the selected
        // entry and the grid's scroll offset (pixels from the top).
        private static readonly Dictionary<PediaWindow.Category, Dictionary<string, FilterMode>> _modes =
            new Dictionary<PediaWindow.Category, Dictionary<string, FilterMode>>();
        private static readonly Dictionary<PediaWindow.Category, PediaDirector.Id> _selectedIds =
            new Dictionary<PediaWindow.Category, PediaDirector.Id>();
        private static readonly Dictionary<PediaWindow.Category, float> _scrolls = new Dictionary<PediaWindow.Category, float>();
        private readonly KitScroll _scroll;
        private bool _showing; // a category is shown (its scroll may be saved)
        private readonly List<KeyValuePair<PediaFilter, KitFrameButton>> _chips = new List<KeyValuePair<PediaFilter, KitFrameButton>>();
        private readonly List<KeyValuePair<PediaEntry, KitFrameButton>> _tiles = new List<KeyValuePair<PediaEntry, KitFrameButton>>();
        private readonly HashSet<string> _include = new HashSet<string>(), _contains = new HashSet<string>(),
                                         _exclude = new HashSet<string>(); // reused by ApplyTiles
        private readonly List<string> _changed = new List<string>(); // reused
        private PediaWindow.Category _category;
        private KitFrameButton _selected;

        /// <summary>Builds the empty filter frame and grid inside <paramref name="panel"/>.</summary>
        internal PediaGrid(MonoBehaviour host, RectTransform panel, float padding, Action<PediaEntry> onSelect)
        {
            _onSelect = onSelect;
            _cascade = new KitCascade(host); // [CHANGED] tiles pop in one per frame
            Kit.Column(panel, Gap, new RectOffset((int)padding, (int)padding, (int)padding, (int)padding));

            // The chips sit in a frame of their own that grows / shrinks with their rows (Mistress).
            var chipFrame = Kit.Panel(panel, UiStyle.FilterFrame);
            chipFrame.name = "Filter Frame";
            chipFrame.raycastTarget = false;
            Kit.Column(chipFrame, ChipRowGap, new RectOffset(ChipFramePadding, ChipFramePadding, ChipFramePadding, ChipFramePadding));
            _mainRow = ChipGrid(chipFrame.transform, "Main Filters");
            _subRow = ChipGrid(chipFrame.transform, "Subfilters");

            var scroll = KitScroll.Create(panel, background: false, autoHideBar: true, padding: new RectOffset(0, 0, 0, 0), device: true);
            Kit.Layout(scroll.Root, flexibleWidth: 1f).flexibleHeight = 1f;
            _scroll = scroll;
            _tileGrid = Kit.NewRect(scroll.Content, "Entries");
            var tiles = _tileGrid.gameObject.AddComponent<GridLayoutGroup>();
            tiles.cellSize = new Vector2(TileSize, TileSize);
            tiles.spacing = new Vector2(TileGap, TileGap);
            tiles.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            tiles.constraintCount = TileColumns;
        }

        private static RectTransform ChipGrid(Transform parent, string name)
        {
            var row = Kit.NewRect(parent, name);
            var grid = row.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(ChipSize, ChipSize);
            grid.spacing = new Vector2(ChipGap, ChipGap);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = ChipColumns;
            return row;
        }

        /// <summary>
        /// Shows a category's chips and entries; selects <paramref name="select"/> if shown, else the first.
        /// [CHANGED] Tiles cascade in one per frame with the bounce (Mistress; KitCascade); the selection and filters
        /// work on the entries, so they don't wait for the tiles.
        /// </summary>
        internal void Show(PediaWindow.Category category, PediaDirector.Id? select)
        {
            _category = category;
            _showing = true;
            _cascade.Clear();
            Clear();
            if (!_modes.ContainsKey(category)) _modes[category] = new Dictionary<string, FilterMode>();
            if (!select.HasValue && _selectedIds.TryGetValue(category, out var remembered)) select = remembered; // [CHANGED]
            ScrollTo(0f); // starts at the top while the tiles build

            var filters = PediaCatalog.FiltersFor(category);
            foreach (var filter in filters) if (!filter.IsAlways) AddChip(filter);
            foreach (var filter in filters) if (filter.IsAlways) AddChip(filter); // end of the subfilter row
            Refresh();

            var entries = PediaCatalog.EntriesFor(category);
            PediaEntry first = null, wanted = null;
            foreach (var entry in entries)
            {
                if (!IsShown(entry)) continue;
                if (first == null) first = entry;
                if (select.HasValue && entry.Id == select.Value) wanted = entry;
            }
            Select(wanted ?? first, null);
            foreach (var entry in entries) _cascade.Add(() => AddTile(entry));
            // [CHANGED] Back to the remembered scroll once every tile is built (the layout has its full height by then).
            if (_scrolls.TryGetValue(category, out float offset) && offset > 0f)
                _cascade.Add(() => { ScrollTo(offset); return null; });
        }

        /// <summary>
        /// [CHANGED] Remembers the shown category's scroll offset (on a category switch / device close). Skipped while
        /// its tiles are still building, so a half-built grid doesn't overwrite the remembered offset.
        /// </summary>
        internal void SaveScroll()
        {
            if (!_showing || _cascade.Busy || _scroll == null) return;
            _scrolls[_category] = _scroll.Content.anchoredPosition.y;
        }

        private void ScrollTo(float offset)
        {
            var content = _scroll.Content;
            content.anchoredPosition = new Vector2(content.anchoredPosition.x, offset);
            _scroll.Scroll.velocity = Vector2.zero;
        }

        // Removes the previous category's chips and tiles (hidden at once: Destroy only happens at the frame's end).
        private void Clear()
        {
            DestroyChildren(_mainRow);
            DestroyChildren(_subRow);
            DestroyChildren(_tileGrid);
            _chips.Clear();
            _tiles.Clear();
            _selected = null;
        }

        private static void DestroyChildren(Transform parent)
        {
            foreach (Transform child in parent)
            {
                child.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(child.gameObject);
            }
        }

        // ---- Chips --------------------------------------------------------------------------------------------------

        private void AddChip(PediaFilter filter)
        {
            var chip = KitFrameButton.Create(filter.IsSub ? _subRow : _mainRow, "Filter " + filter.Tag,
                PediaCatalog.FilterIcon(filter), new Vector2(ChipSize, ChipSize), ChipLook(FilterMode.Off), HoverLook,
                PressedLook, ChipCorners, ChipInset, filter.Label);
            chip.Clicked += button => OnChipClicked(filter, button);
            _chips.Add(new KeyValuePair<PediaFilter, KitFrameButton>(filter, chip));
        }

        private Dictionary<string, FilterMode> Modes => _modes[_category];

        private FilterMode Mode(string tag) => Modes.TryGetValue(tag, out var mode) ? mode : FilterMode.Off;

        private void SetMode(string tag, FilterMode mode)
        {
            if (mode == FilterMode.Off) Modes.Remove(tag);
            else Modes[tag] = mode;
        }

        private void OnChipClicked(PediaFilter filter, PointerEventData.InputButton button)
        {
            if (button == PointerEventData.InputButton.Right)
                SetMode(filter.Tag, Mode(filter.Tag) == FilterMode.Exclude ? FilterMode.Off : FilterMode.Exclude);
            else
            {
                var mode = button == PointerEventData.InputButton.Middle ? FilterMode.Include : FilterMode.Contains;
                bool adding = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
                if (Mode(filter.Tag) == mode) SetMode(filter.Tag, FilterMode.Off); // same mode again: deselect
                else
                {
                    if (!adding) ClearSelectionBeside(filter);
                    SetMode(filter.Tag, mode);
                }
            }
            DropOrphanSubfilters();
            Refresh();
        }

        // A plain click replaces the other selected (Contains / Include) filters of the same level; Hidden ones stay.
        private void ClearSelectionBeside(PediaFilter clicked)
        {
            _changed.Clear();
            foreach (var c in _chips)
            {
                var f = c.Key;
                if (f == clicked || f.Parent != clicked.Parent) continue;
                var mode = Mode(f.Tag);
                if (mode == FilterMode.Contains || mode == FilterMode.Include) _changed.Add(f.Tag);
            }
            foreach (var tag in _changed) SetMode(tag, FilterMode.Off);
        }

        // Subfilters only live while their main filter is selected (Contains / Include).
        private void DropOrphanSubfilters()
        {
            _changed.Clear();
            foreach (var c in _chips)
                if (c.Key.IsSub && !c.Key.IsAlways && !IsSelected(c.Key.Parent) && Mode(c.Key.Tag) != FilterMode.Off)
                    _changed.Add(c.Key.Tag);
            foreach (var tag in _changed) SetMode(tag, FilterMode.Off);
        }

        private bool IsSelected(string tag)
        {
            var mode = Mode(tag);
            return mode == FilterMode.Contains || mode == FilterMode.Include;
        }

        // Chip looks, which subfilters are shown, then the tiles.
        private void Refresh()
        {
            bool anySub = false;
            foreach (var c in _chips)
            {
                c.Value.SetNormal(ChipLook(Mode(c.Key.Tag)));
                if (!c.Key.IsSub) continue;
                bool shown = c.Key.IsAlways || IsSelected(c.Key.Parent);
                if (c.Value.gameObject.activeSelf != shown) c.Value.gameObject.SetActive(shown);
                anySub |= shown;
            }
            _subRow.gameObject.SetActive(anySub); // no empty second row (the frame shrinks back)
            ApplyTiles();
        }

        private static KitFrameButton.Look ChipLook(FilterMode mode)
        {
            switch (mode)
            {
                case FilterMode.Exclude: return new KitFrameButton.Look(UiSprites.FrameBoxyGlow, UiStyle.ModeExclude);
                case FilterMode.Include: return new KitFrameButton.Look(UiSprites.FrameBoxyGlow, UiStyle.ModeInclude);
                case FilterMode.Contains: return new KitFrameButton.Look(UiSprites.FrameBoxyGlow, UiStyle.ModeContains);
                default: return new KitFrameButton.Look(UiSprites.FrameBoxy, UiStyle.ModeOff); // blue when Off
            }
        }

        private static readonly KitFrameButton.Look HoverLook = new KitFrameButton.Look(UiSprites.FrameBoxyGlow, UiStyle.FrameHover);
        private static readonly KitFrameButton.Look PressedLook = new KitFrameButton.Look(UiSprites.FrameBoxy, UiStyle.FramePressed);

        // ---- Tiles --------------------------------------------------------------------------------------------------

        // No backing until hovered / selected (Mistress); selected = dark blue. Clear still catches the mouse.
        private static readonly KitFrameButton.Look TileLook = new KitFrameButton.Look(UiSprites.FrameBoxy, Color.clear);
        private static readonly KitFrameButton.Look TileSelected = new KitFrameButton.Look(UiSprites.FrameBoxy, UiStyle.TileSelected);

        // [CHANGED] Built by the cascade: shown / hidden by the current filters and marked if it's the selected entry.
        private GameObject AddTile(PediaEntry entry)
        {
            var tile = KitFrameButton.Create(_tileGrid, "Entry " + entry.Id, entry.Icon, new Vector2(TileSize, TileSize),
                TileLook, HoverLook, TileSelected, TileCorners, TileInset, entry.Name);
            tile.Clicked += button => { if (button == PointerEventData.InputButton.Left) Select(entry, tile); };
            KitBounce.AddTo(tile.gameObject).Lift = true; // [CHANGED] edge tiles bounce out instead of being clipped
            _tiles.Add(new KeyValuePair<PediaEntry, KitFrameButton>(entry, tile));
            tile.gameObject.SetActive(IsShown(entry));
            if (entry == _selectedEntry) { _selected = tile; tile.Selected = true; }
            return tile.gameObject;
        }

        private void Select(PediaEntry entry, KitFrameButton tile)
        {
            if (_selected != null) _selected.Selected = false;
            _selected = tile;
            _selectedEntry = entry;
            if (entry != null) _selectedIds[_category] = entry.Id; // [CHANGED] remembered for the session
            if (tile != null) tile.Selected = true;
            _onSelect(entry);
        }

        // Shows / hides the built tiles by the category's filter modes (tiles still queued apply them when built).
        private void ApplyTiles()
        {
            UpdateFilterSets();
            foreach (var t in _tiles)
            {
                bool shown = IsShown(t.Key);
                if (t.Value.gameObject.activeSelf != shown) t.Value.gameObject.SetActive(shown);
            }
        }

        private void UpdateFilterSets()
        {
            _include.Clear(); _contains.Clear(); _exclude.Clear();
            _includeMain.Clear(); _containsMain.Clear();
            foreach (var c in _chips)
            {
                var mode = Mode(c.Key.Tag);
                bool main = !c.Key.IsSub || c.Key.IsAlways;
                if (mode == FilterMode.Include) { _include.Add(c.Key.Tag); if (main) _includeMain.Add(c.Key.Tag); }
                else if (mode == FilterMode.Contains) { _contains.Add(c.Key.Tag); if (main) _containsMain.Add(c.Key.Tag); }
                else if (mode == FilterMode.Exclude) _exclude.Add(c.Key.Tag);
            }
        }

        // [CHANGED] Undiscovered entries always show unless excluded (Mistress): they only carry their group tag, so for
        // them only main filters and always-shown subfilters (Undiscovered itself) count; detail subfilters are ignored.
        private bool IsShown(PediaEntry entry)
        {
            var tags = entry.Tags;
            var include = entry.Unlocked ? _include : _includeMain;
            var contains = entry.Unlocked ? _contains : _containsMain;
            return (include.Count == 0 || tags.Overlaps(include)) && tags.IsSupersetOf(contains) && !tags.Overlaps(_exclude);
        }

        private readonly HashSet<string> _includeMain = new HashSet<string>(), _containsMain = new HashSet<string>(); // reused
        private PediaEntry _selectedEntry; // may not have its tile yet (cascade)
        private readonly KitCascade _cascade;
    }
}
