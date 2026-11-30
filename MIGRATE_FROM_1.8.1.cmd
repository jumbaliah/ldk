@echo off
setlocal
cd /d "%~dp0"
if exist "%CD%\.tools\node22\node.exe" set "PATH=%CD%\.tools\node22;%PATH%"
echo LDK-only install: Expo SDK 57
node -v
npm -v
if exist node_modules (
  echo Deleting ONLY LDK node_modules to avoid SDK 54 conflicts...
  rmdir /s /q node_modules
  if exist node_modules goto error
)
if exist package-lock.json (
  echo Deleting ONLY LDK package-lock.json to regenerate SDK 57 lock...
  del /f /q package-lock.json
)
call npm install
if errorlevel 1 goto error
call npx expo install --fix
if errorlevel 1 goto error
call npx expo install --check
if errorlevel 1 goto error
call npm run full
if errorlevel 1 goto error
echo.
echo LDK dependencies migrated. Run START_IPHONE.cmd
exit /b 0
:error
 echo LDK install failed. GolfDock files are untouched.
 exit /b 1
