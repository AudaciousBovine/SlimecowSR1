# Slimecow leftover-code audit (Mistress, 2026-11-24).
# Reports candidates only; nothing is changed. Review each before deleting: the checks are text searches, not a
# compiler, so a name used only through reflection, Harmony or Unity messages can show up as a false candidate.
# [SOURCE] General practice: a reference-count sweep complements the compiler's unused-private warnings
#          (.editorconfig), which can't see internal / public members.
# Usage: powershell -File tools\Audit.ps1            (from the repo root)

param([string]$Root = (Split-Path -Parent $PSScriptRoot))

$src = Join-Path $Root 'src'
$files = Get-ChildItem $src -Recurse -Filter *.cs
$code = @{}
foreach ($f in $files) { $code[$f.FullName] = Get-Content $f.FullName -Raw }
$all = ($code.Values -join "`n")

function Rel($path) { $path.Substring($Root.Length + 1) }

# Words that are called by name from outside our code (Unity, Harmony, SRML), never "unused".
$external = @(
  'Awake','Start','Update','LateUpdate','FixedUpdate','OnEnable','OnDisable','OnDestroy','OnApplicationFocus',
  'OnApplicationQuit','OnRectTransformDimensionsChange','OnTransformParentChanged','OnValidate','Reset',
  'Prefix','Postfix','Transpiler','Finalizer','Prepare','TargetMethod','TargetMethods','Cleanup',
  'PreLoad','Load','PostLoad','Main','ToString','Equals','GetHashCode','Dispose',
  # Unity EventSystems interface methods (called by the EventSystem)
  'OnBeginDrag','OnDrag','OnEndDrag','OnDrop','OnScroll','OnPointerEnter','OnPointerExit','OnPointerDown',
  'OnPointerUp','OnPointerClick','OnSelect','OnDeselect','OnSubmit','OnCancel','OnMove','OnInitializePotentialDrag')

# ---- 1. Declared names referenced nowhere else ------------------------------------------------------------------
Write-Output '===== 1. Declared names with no other reference (candidates) ====='
$declPattern = '(?m)^\s*(?:\[[^\]]*\]\s*)*(?:(?:public|internal|private|protected|static|readonly|const|sealed|abstract|virtual|partial|override|new|extern|unsafe|async)\s+)+' +
               '(?:(?<kind>class|struct|enum|interface)\s+(?<name>\w+)' +
               '|(?<type>[\w<>\[\],\.\? ]+?)\s+(?<name>\w+)\s*(?:\(|=|;|\{|=>))'
foreach ($f in $files) {
  $text = $code[$f.FullName]
  foreach ($m in [regex]::Matches($text, $declPattern)) {
    $line = $m.Value
    if ($line -match '\boverride\b') { continue }
    if ($line -match '\[HarmonyPatch') { continue }                      # Harmony finds patch classes itself
    if ($m.Groups['type'].Value -match 'Settings?(<\w+>)?$') { continue } # settings register on declaration (listed in 3)
    $before = $text.Substring([Math]::Max(0, $m.Index - 120), [Math]::Min(120, $m.Index))
    if ($m.Groups['kind'].Success -and $before -match '\[HarmonyPatch[^\n]*\n\s*$') { continue }
    $name = $m.Groups['name'].Value
    if ($external -contains $name -or $name.Length -lt 3) { continue }
    $count = ([regex]::Matches($all, "\b$([regex]::Escape($name))\b")).Count
    if ($count -le 1) {
      $lineNo = ($text.Substring(0, $m.Index) -split "`n").Count
      Write-Output ("{0}:{1}  {2}" -f (Rel $f.FullName), $lineNo, $name)
    }
  }
}

# ---- 2. Bundled images vs names used in code ---------------------------------------------------------------------
Write-Output ''
Write-Output '===== 2a. Image files whose name appears nowhere in code ====='
$literals = [regex]::Matches($all, '"([A-Za-z0-9_ ]+)"') | ForEach-Object { $_.Groups[1].Value } | Sort-Object -Unique
$prefixes = $literals | Where-Object { $_.EndsWith('_') }
$pngs = Get-ChildItem $src -Recurse -Filter *.png
foreach ($p in $pngs) {
  $n = $p.BaseName
  if ($all -match [regex]::Escape("""$n""")) { continue }
  $viaPrefix = $prefixes | Where-Object { $n.StartsWith($_) } | Select-Object -First 1
  $note = if ($viaPrefix) { "  (may be built from prefix ""$viaPrefix"")" } else { '' }
  Write-Output ("{0}{1}" -f (Rel $p.FullName), $note)
}

Write-Output ''
Write-Output '===== 2b. Image folders not embedded by any csproj ====='
$csprojText = (Get-ChildItem $src -Recurse -Filter *.csproj | ForEach-Object { Get-Content $_.FullName -Raw }) -join "`n"
$pngs | ForEach-Object { $_.Directory } | Sort-Object FullName -Unique | ForEach-Object {
  $folder = $_.Name
  if ($csprojText -notmatch "Assets\\$folder\\") { Write-Output (Rel $_.FullName) }
}

Write-Output ''
Write-Output '===== 2c. Sprite names declared in code with no image file ====='
$pngNames = $pngs | ForEach-Object { $_.BaseName }
foreach ($m in [regex]::Matches($all, 'const string \w+ = "((?:UI|Icon)_[A-Za-z0-9_]+)"')) {
  $n = $m.Groups[1].Value
  if ($n.EndsWith('_')) { continue }
  if ($pngNames -notcontains $n) { Write-Output $n }
}

# ---- 3. Settings declared but never read -------------------------------------------------------------------------
Write-Output ''
Write-Output '===== 3. Settings never referenced in code (fine if the declaration applies it, e.g. key binds, game options) ====='
foreach ($f in $files | Where-Object { $_.Name -eq 'ModSettings.cs' }) {
  foreach ($m in [regex]::Matches($code[$f.FullName], '(?m)static readonly \w+(?:<\w+>)? (\w+)\s*=\s*\r?\n?\s*(?:new [\w\.]+\(Group|Group\.)')) {
    $name = $m.Groups[1].Value
    $count = ([regex]::Matches($all, "\b$name\b")).Count
    if ($count -le 1) { Write-Output ("{0}: {1}" -f (Rel $f.FullName), $name) }
  }
}

# ---- 4. Temporary code still present -----------------------------------------------------------------------------
Write-Output ''
Write-Output '===== 4. [TEMPORARY] markers ====='
foreach ($f in $files) {
  $i = 0
  foreach ($l in ($code[$f.FullName] -split "`n")) {
    $i++
    if ($l -match '\[TEMPORARY\]') { Write-Output ("{0}:{1}  {2}" -f (Rel $f.FullName), $i, $l.Trim()) }
  }
}
