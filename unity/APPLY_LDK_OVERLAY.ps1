$ErrorActionPreference = 'Stop'
# LDK Unity v4.2.1 overlay cleanup. Run from the Unity project root AFTER extracting the overlay.
# Only removes the legacy duplicate terrain shader, and only if it is byte-identical to the
# canonical copy. Nothing outside this Unity project is touched.
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location -LiteralPath $root
if (!(Test-Path -LiteralPath 'Assets/Editor/LDKProjectSetup.cs') -or !(Test-Path -LiteralPath 'ProjectSettings/ProjectVersion.txt')) {
  Write-Error 'Not an LDK Unity project root. No files were removed.'
  exit 2
}
$required = @(
  'Assets/Resources/Shaders/LDKVertexTerrain.shader',
  'Assets/Scripts/Core/LDKShotLedger.cs',
  'Assets/Scripts/LDK.Runtime.asmdef',
  'Assets/Tests/EditMode/LDK.Tests.EditMode.asmdef'
)
foreach ($file in $required) {
  if (!(Test-Path -LiteralPath $file)) { Write-Error "Overlay file missing: $file. Extract the v4.2.1 overlay into this folder first. No files removed."; exit 2 }
}
$old = 'Assets/Shaders/LDKVertexTerrain.shader'
$expected = '6e03dc3bc3dd6d523f6ae14c0ffdfa84ecb858673b5efa2fbcaf636ca5ef34c2'
if (Test-Path -LiteralPath $old) {
  $actual = (Get-FileHash -Algorithm SHA256 -LiteralPath $old).Hash.ToLowerInvariant()
  if ($actual -ne $expected) {
    Write-Error 'Legacy shader was modified: refusing to delete it. Reconcile it with Assets/Resources/Shaders/LDKVertexTerrain.shader manually.'
    exit 3
  }
  Remove-Item -LiteralPath $old -Force
  if (Test-Path -LiteralPath ($old + '.meta')) { Remove-Item -LiteralPath ($old + '.meta') -Force }
  Write-Host 'Removed the unchanged legacy shader and its .meta.'
} else { Write-Host 'Legacy shader already absent.' }
if ((Test-Path -LiteralPath 'Assets/Shaders') -and -not (Get-ChildItem -LiteralPath 'Assets/Shaders' -Force)) {
  Remove-Item -LiteralPath 'Assets/Shaders' -Force
  if (Test-Path -LiteralPath 'Assets/Shaders.meta') { Remove-Item -LiteralPath 'Assets/Shaders.meta' -Force }
  Write-Host 'Removed the now-empty Assets/Shaders folder.'
}
Write-Host 'LDK Unity v4.2.1 overlay cleanup complete. No GolfDock or external folders changed.'
