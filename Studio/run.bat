@echo off
rem Robot Studio: installs what is missing, builds, and opens the app. Double-click it.
setlocal
cd /d "%~dp0ScrapFighter.Studio.Electron"

where node >nul 2>nul || (echo Node.js is not installed: https://nodejs.org & goto failed)
where dotnet >nul 2>nul || (echo The .NET 10 SDK is not installed: https://dotnet.microsoft.com & goto failed)

rem A running Studio holds its own files open, so it can't be rebuilt; this only brings its window forward.
tasklist /fi "imagename eq ScrapFighter.Studio.UiHost.exe" /nh | find /i "ScrapFighter.Studio" >nul && goto open

node -e "const {statSync:s}=require('fs');try{process.exit(s('node_modules/.package-lock.json').mtimeMs<s('package-lock.json').mtimeMs?1:0)}catch{process.exit(1)}"
if errorlevel 1 (
  echo Installing packages. This takes a few minutes the first time.
  call npm ci --no-audit --no-fund || goto failed
)
rem npm leaves the Electron program itself out.
if not exist node_modules\electron\dist\electron.exe node node_modules\electron\install.js || goto failed
echo Building Robot Studio.
call npm run build --silent || goto failed
dotnet build ..\ScrapFighter.Studio.UiHost --nologo -v quiet || goto failed

:open
start "" "node_modules\electron\dist\electron.exe" .
exit /b 0

:failed
echo.
echo Robot Studio could not be started. The reason is above.
pause
exit /b 1
