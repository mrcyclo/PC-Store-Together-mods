@echo off
setlocal

rem Usage: build.bat [game folder]   (defaults to two levels above this folder)
set "GAME_ROOT=%~1"
if "%GAME_ROOT%"=="" set "GAME_ROOT=%~dp0..\.."
for %%I in ("%GAME_ROOT%") do set "GAME_ROOT=%%~fI"

set "PLUGIN_DIR=%GAME_ROOT%\BepInEx\plugins\PCStoreModMenu"

dotnet build "%~dp0PCStoreModMenu.csproj" -c Release
if errorlevel 1 (
    echo Build failed.
    exit /b 1
)

if not exist "%PLUGIN_DIR%" mkdir "%PLUGIN_DIR%"
copy /y "%~dp0bin\Release\PCStoreModMenu.dll" "%PLUGIN_DIR%\PCStoreModMenu.dll" >nul || exit /b 1

echo Installed mod to: %PLUGIN_DIR%
endlocal
