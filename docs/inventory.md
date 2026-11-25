# SlimecowCore: class inventory (2026-11-24)

Raw material for Mistress's folder / class structure: **what exists today**, not a proposal. One line per file:
its classes, its job, and which files use it ("used by"). Lines are approximate. Grouped by today's folders.

`Main` (for `Main.Log`), `ModSettings`, `UiStyle`, `UiSprites` and `GameText` are used almost everywhere; they're
left out of the "used by" lists below where it would only repeat that.

## Root (no folder)

| File | Lines | Classes | Job | Used by |
|---|---|---|---|---|
| Main.cs | 40 | Main | Entry point: creates the log, loads settings, starts features | (SRML) |
| FeatureBase.cs | 45 | FeatureBase | Base class for one feature (enable / disable, its Harmony patches) | FpsCounter, IntroSkip, SlimepediaFeature, UiDump |
| IFeature.cs | 20 | IFeature | What a feature must provide | FeatureBase, FeatureRegistry |
| IPreLoadFeature.cs | 13 | IPreLoadFeature | Optional early step for features (keys, new enum values) | FeatureRegistry, FpsCounter, UiDump |
| FeatureRegistry.cs | 64 | FeatureRegistry | Finds all features in a mod and switches them on / off with their settings | Main |
| ModLog.cs | 30 | ModLog | Per-mod logger with a debug toggle | settings system, features, Main |
| ModSettings.cs | 103 | ModSettings | Core's own settings (FPS counter, main menu, interface, debug) | many |
| GameFonts.cs | 48 | GameFonts | Finds the game's fonts by name | FpsCounter, KeyCap, KitBasics, Main |
| MenuInput.cs | 117 | MenuKeys, MenuKey | Rebindable menu keys (Back, Proceed, Delete) and key-press checks for windows | all windows (via MenuKey) |
| UiAnchor.cs | 52 | ScreenAnchor, UiAnchor | Pins overlay UI to a screen corner / edge | FpsCounter |
| UiDump.cs | 165 | UiDump, UiDumpListener | Debug tool: writes the UI hierarchy to a file on a key press | Main |

## Features/

| File | Lines | Classes | Job | Used by |
|---|---|---|---|---|
| FpsCounter.cs | 138 | FpsCounter | FPS counter feature: builds the overlay from its settings, toggle key | ModSettings |
| FpsCounterView.cs | 43 | FpsCounterView | Measures FPS and updates the text | FpsCounter |
| IntroSkip.cs | 155 | IntroSkip, AnimateIntroPatch, IntroSkipper | New game intro: hold any key to skip, or auto-skip | (feature) |

## Settings/ (the settings system + Core's setting pages)

| File | Lines | Classes | Job | Used by |
|---|---|---|---|---|
| Setting.cs | 245 | Setting, Setting&lt;T&gt;, SettingPlacement, SettingExtensions | Base of every setting: value, label, category, change events, binding to game options | everything with settings |
| SettingTypes.cs | 198 | ActionSetting, BoolSetting, IntSetting, FloatSetting, StringSetting, EnumSetting, ColorSetting | The concrete setting types | settings |
| KeyBindSetting.cs | 109 | KeyBindSetting | A key binding as a setting | ControlSettings, KeyRebinder, SettingRows, SettingsLayout |
| SettingsGroup.cs | 161 | SettingsGroup | One mod's settings and its JSON file (load / save) | all settings files |
| CoreSettings.cs | 115 | CoreSettings | Registry of all settings groups; saves on quit; game option resets | settings files, SettingsLayout, SettingsWindow |
| JsonFile.cs | 66 | JsonReadResult, JsonFile | Safe JSON read / write (atomic, backup when unreadable) | SettingsGroup, ColorPresets, SaveInfo |
| ColorPresets.cs | 165 | ColorPreset, ColorPresets | Named colours for colour settings, plus the player's own | KitColorPicker, SettingRows, Main |
| GameText.cs | 48 | GameText | The game's own translations by key | many UI files |
| MainSettings.cs | 136 | MainSettings | "Main Settings" page (General, Video, Audio) bound to the game's options | Main, SettingsContent |
| GameplaySettings.cs | 104 | GameplaySettings | "Game Settings" page (Interface, Camera) | Main, SettingsContent |
| ControlSettings.cs | 137 | ControlSettings | "Controls" page: all game and mod keys | Main, SettingsContent |
| DisplayResolution.cs | 99 | DisplayResolution | Resolution / fullscreen with Apply and "keep this?" | MainSettings, SettingsLayout |

## Saves/

| File | Lines | Classes | Job | Used by |
|---|---|---|---|---|
| SaveInfo.cs | 172 | SaveInfo | Our per-game info file (created, play time, ranch, zones, slimes, discoveries) | Main, SaveCard, SaveManager |
| SaveEditor.cs | 106 | SaveEditor | Changes a save's name, icon and mode on disk | SaveSetupWindow |

## Pedia/ (the Slimepedia device)

| File | Lines | Classes | Job | Used by |
|---|---|---|---|---|
| SlimepediaFeature.cs | 84 | SlimepediaFeature + 3 patches | Replaces the game's Slimepedia and map openings with the device | PediaWindow |
| PediaWindow.cs | 316 | PediaWindow, Category | The device window: frame, tabs, switching tabs, keys, remembered tab | the Pedia files |
| PediaCatalog.cs | 306 | FilterMode, PediaFilter, PediaEntry, PediaCatalog, Builder | What the device shows: categories, filters, entries, icons | PediaGrid, PediaWindow |
| PediaGrid.cs | 302 | PediaGrid | Left panel: filter chips + entry grid, filter rules, remembered state | PediaWindow |
| PediaPage.cs | 170 | PediaPage | Right panel: an entry's full page | PediaWindow |
| PediaAchievements.cs | 173 | PediaAchievements | Achievements tab | PediaWindow, PediaMarket |
| PediaMarket.cs | 180 | PediaMarket | Market tab (plort prices) | PediaWindow |
| PediaMap.cs | 167 | PediaMap, Count | Map tab: borrows the game's map, info card | PediaWindow, SlimepediaFeature |

## UI/Kit/ (the shared UI pieces)

| File | Lines | Classes | Job | Used by |
|---|---|---|---|---|
| UiStyle.cs | 207 | UiStyle, ColorStates | Every look value: colours, sizes, timings | everything visual |
| KitBasics.cs | 275 | Kit | Basic pieces: rect, picture, label, window, panel, slot, buttons, tab, layout helpers | all windows |
| KitInputs.cs | 334 | KitInputs, WheelStep, KitIconStyle, KitMouse | Checkbox, slider, dropdown, text field, mouse icons | SettingRows, SaveSetupWindow, KitColorPicker, MainMenuStyle |
| KitScroll.cs | 105 | KitScroll | Scrolling list with scrollbar | Pedia tabs, SaveManager, SaveSetupWindow, SettingsLayout |
| KitDialog.cs | 130 | KitDialog | Confirm dialog | SettingsContent, SettingsWindow |
| KitColorPicker.cs | 279 | KitColorPicker | Colour picker window | SettingRows, SettingsContent, SettingsLayout |
| KitHoldButton.cs | 254 | KitHoldButton, KitCracks | Hold-to-confirm Boom button with cracks | SaveManager, SettingsLayout, KitColorPicker |
| KitFrameButton.cs | 93 | KitFrameButton, Look | Icon button with per-state frame (device tabs, filter chips) | PediaGrid, PediaWindow |
| KitTooltip.cs | 206 | KitTooltip, KitTooltipTrigger | Shared tooltip | ContinuePreview, KitDropdownPlacer (+ Kit.AddTooltip) |
| KitDropdownPlacer.cs | 91 | KitDropdownPlacer | Places open dropdown lists so they aren't clipped | KitInputs |
| KitDraggable.cs | 54 | KitDraggable | Drag windows by their title strip | KitBasics, PediaWindow |
| KitBounce.cs | 234 | KitMotion, KitBounce | Hover / press bounce, intro pop-in | many |
| KitStagger.cs | 46 | KitStagger | Plays bounces one after another | MenuButtons, LanguageCorner, Pedia tabs, SettingsLayout |
| KitCascade.cs | 76 | KitCascade | Builds list items one per frame with a pop-in | Pedia tabs, SaveManager, SettingsContent, SettingsLayout |

## UI/ (everything else, mixed)

| File | Lines | Classes | Job | Used by |
|---|---|---|---|---|
| UiSprites.cs | 323 | UiSprites, Process, Entry, SpriteLayers | Loads bundled images (slicing, crops, colour layers) | many |
| UiTemplates.cs | 86 | UiTemplates | Names of the game's UI objects (mostly leftovers from cloning) | several |
| KeyCap.cs | 187 | KeyCapSize, KeyCap | Keyboard key picture | windows, kit |
| KeyRebinder.cs | 296 | KeyRebinder, KeyBindSlot | "Press a key..." rebinding, key slot display | SettingsContent, SettingsWindow |
| MenuButtons.cs | 431 | MenuButtons, Runner | **Main menu + pause menu changes**: buttons, title, column placement, intro, keep-behind, SR2 advert, version text | Main, ModSettings, SaveManager, SettingsWindow |
| MainMenuStyle.cs | 206 | MainMenuStyle, Original | Pink bubble look for menu buttons | MenuButtons, LanguageCorner |
| MenuCover.cs | 161 | MenuCover, Cover | Loading cover while the menu is changed, then the fade | MenuButtons, MenuScene |
| MenuScene.cs | 239 | MenuBackgrounds, MenuScene | Menu background (animated / static images) and Beatrix | MenuButtons |
| MenuPlacement.cs | 123 | HorizontalAnchor, PlacementSettings, MenuPlacement | Movable menu parts (anchor, scale, offset) | MenuButtons, LanguageCorner |
| LanguageCorner.cs | 180 | LanguageCorner, Host, PauseWatcher | Language selector in every menu | MenuButtons, MenuCover |
| ContinuePreview.cs | 60 | ContinuePreview | Continue button's save card tooltip | MenuButtons |
| SettingsWindow.cs | 157 | SettingsWindow | The Settings window (open / close, keys, canvas setup) | menus, Pedia, saves windows (for SetupCanvas) |
| SettingsContent.cs | 137 | SettingsContent, Host | Builds and keeps the Settings window's content | SettingsWindow, SettingsLayout, LanguageCorner |
| SettingsLayout.cs | 272 | SettingsLayout, Entry | Settings tabs, subtabs, pages, footer | SettingsContent |
| SettingRows.cs | 337 | SettingRows | One row per setting type, kept in sync with the setting | SettingsLayout |
| SaveManager.cs | 189 | SaveManager | Save Manager window | MenuButtons |
| SaveCard.cs | 304 | SaveCard | One save card (icon, stats, tooltips) | SaveManager, SaveSetupWindow, ContinuePreview |
| SaveSetupWindow.cs | 339 | SaveSetupWindow | New Game / Edit Save window | MenuButtons, SaveManager |

## Things worth knowing while designing

- **Files doing several jobs:** MenuButtons (main menu *and* pause menu; buttons, title, placement, intro),
  PediaWindow (frame, tabs, keys, remembered state), UiSprites (loading *and* pixel processing), SettingsWindow
  (window *and* `SetupCanvas`, which other windows borrow).
- **Data and screen mixed:** saves data lives in `Saves/`, their windows in `UI/`; settings pages live in `Settings/`,
  the Settings window in `UI/`.
- **Cross-links between sections:** Pedia, SaveManager and SaveSetupWindow use `SettingsWindow.SetupCanvas`;
  SaveManager uses MenuButtons; PediaAchievements is used by PediaMarket (shared code).
- **Repeated code** (second-opinion review): the window shell in 4 windows; PediaAchievements / PediaMarket
  near-copies; window size and paddings in 3 files; 3 empty "coroutine host" classes.
