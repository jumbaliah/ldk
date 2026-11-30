$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location -LiteralPath $root
if (!(Test-Path -LiteralPath 'Assets/Editor/LDKProjectSetup.cs') -or !(Test-Path -LiteralPath 'ProjectSettings/ProjectVersion.txt')) {
  Write-Error 'Not an LDK Unity project root. No files were removed.'
  exit 2
}
$new = 'Assets/Resources/Shaders/LDKVertexTerrain.shader'
$old = 'Assets/Shaders/LDKVertexTerrain.shader'
$expected = '6e03dc3bc3dd6d523f6ae14c0ffdfa84ecb858673b5efa2fbcaf636ca5ef34c2'
if (!(Test-Path -LiteralPath $new)) { Write-Error 'New shader missing. No files removed.'; exit 2 }
if (Test-Path -LiteralPath $old) {
  $actual = (Get-FileHash -Algorithm SHA256 -LiteralPath $old).Hash.ToLowerInvariant()
  if ($actual -ne $expected) {
    Write-Error 'Old shader was modified: refusing to delete it. Reconcile the two shaders manually.'
    exit 3
  }
  Remove-Item -LiteralPath $old -Force
  $meta = $old + '.meta'
  if (Test-Path -LiteralPath $meta) { Remove-Item -LiteralPath $meta -Force }
  Write-Host 'Removed unchanged legacy shader and its Unity .meta (if present).'
} else { Write-Host 'Legacy shader already absent.' }
Write-Host 'LDK Unity v3.0.1 overlay cleanup complete. No GolfDock or external folders changed.'
