@echo off
setlocal
cd /d "%~dp0"
if not exist "Assets\Editor\LDKProjectSetup.cs" (
  echo ERROR: Run this in the UNITY PROJECT ROOT, which contains Assets, Packages and ProjectSettings.
  exit /b 1
)
if not exist "Assets\Scripts\Core\LDKShotLedger.cs" (
  echo ERROR: v4.2.1 overlay files are missing. Extract the overlay into the project root first.
  exit /b 1
)
where powershell.exe >nul 2>nul
if errorlevel 1 (
  echo ERROR: PowerShell is needed to verify the legacy shader before cleanup.
  exit /b 1
)
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0APPLY_LDK_OVERLAY.ps1"
exit /b %ERRORLEVEL%
