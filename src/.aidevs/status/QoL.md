# QoL — FPS Counter (now part of SlimecowCore)

## FPS Counter
**State:** done and tested in-game 2026-11-20.

**How:** `Features/FpsCounter.cs` builds a DontDestroyOnLoad overlay canvas with one TextMeshProUGUI (menu and
in-game). `Features/FpsCounterView.cs` counts frames and refreshes the text every `fpsUpdateInterval` with the
allocation-free `TMP_Text.SetText(format, float)`. The toggle key "Toggle FPS Counter" is registered in PreLoad via
`BindingRegistry`, unbound by default.

**Config:** `fpsCounterEnabled`, `fpsAnchor` (ScreenAnchor enum, 9 positions), `fpsPaddingX/Y`, `fpsScale`,
`fpsUpdateInterval`, `fpsShowFrameTime`, `fpsFontName` (default `FLOPDesignFont SDF`, empty = auto-detect),
`fpsColor`, `fpsBold`, `fpsOutlineWidth` (0 = off), `fpsOutlineColor`. Colours are hex `#RRGGBB[AA]`.

**Decisions**
- Unity UI + TMP instead of OnGUI: game font, built-in anchoring, no per-frame allocations.
- Outline uses our own material copy so the game's text sharing the font material is untouched; destroyed on Disable.
- Reusable helpers in Shared: `UiAnchor` (anchor + inward padding), `GameFonts` (font lookup), `IPreLoadFeature`.
- `ParseColor` lives in FpsCounter for now; move it to Shared when a second UI needs it.

## New game intro skip (2026-11-23, tested)
- `Features/IntroSkip.cs`, always on. Prefix on `IntroUI.AnimateIntro` builds vanilla's sequence itself (same
  timings, no speed-up: Mistress) to keep its handle; ending = the game's own `endReached = true; Close()`.
- First key / click / gamepad press shows "Hold Any Key To Skip" (bottom centre); holding any input 0.5 s skips,
  the text filling darker left to right (masked dark copy; `UiStyle.IntroHint` / `IntroHintFill`); release resets.
- Setting "Skip New Game Intro" (Core tab → Gameplay, default off) skips it at once.
- `Directory.Build.props` now references the game's `DOTween.dll`.
- **Restored 2026-12-02 (tested):** `Features/IntroSkip/IntroSkip.cs`, a plain static class with its own Harmony
  instance until the feature system returns. Colours are presets (White, new Dark Grey `6E6E6E`), the hint is
  translatable (`core.ui.intro.skip_hint`). Setting (key `skipNewGameIntro`, default off) in Core → General and
  Game Settings → Gameplay (a new subtab after Camera).

## Later (from plan)
- UI scaling, extra vac slots via upgrades, VacBack remake.
