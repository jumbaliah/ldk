@echo off
setlocal
cd /d "%~dp0"
if exist "%CD%\.tools\node22\node.exe" set "PATH=%CD%\.tools\node22;%PATH%"
echo Long Drive King - Expo SDK 57 iPhone test
node -v
npm -v
echo.
echo This script changes packages ONLY inside this LDK folder.
echo It does NOT modify GolfDock, global npm or system Node.
echo.
if not exist node_modules (
  echo Installing SDK 57 dependencies and generating package-lock.json...
  call npm install
  if errorlevel 1 goto error
)
echo Checking SDK 57 dependency alignment...
call npx expo install --check
if errorlevel 1 goto mismatch
echo Running complete local source and TypeScript checks...
call npm run full
if errorlevel 1 goto error
echo Starting Expo Go in tunnel mode...
call npx expo start --tunnel --clear
exit /b %errorlevel%
:mismatch
echo.
echo Detected dependency drift. Run: npx expo install --fix
 echo Then: npm run full
 goto error
:error
 echo.
 echo Startup blocked by error above. No other projects were touched.
 exit /b 1
