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

## Later (from plan)
- UI scaling, extra vac slots via upgrades, VacBack remake.
