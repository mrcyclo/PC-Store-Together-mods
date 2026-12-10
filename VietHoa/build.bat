@echo off
setlocal

rem Usage: build.bat [game folder]   (defaults to two levels above this folder)
set "GAME_ROOT=%~1"
if "%GAME_ROOT%"=="" set "GAME_ROOT=%~dp0..\.."
for %%I in ("%GAME_ROOT%") do set "GAME_ROOT=%%~fI"

set "PLUGIN_DIR=%GAME_ROOT%\BepInEx\plugins\PCStoreVietHoa"

dotnet build "%~dp0PCStoreVietHoa.csproj" -c Release
if errorlevel 1 (
    echo Build failed.
    exit /b 1
)

if not exist "%PLUGIN_DIR%" mkdir "%PLUGIN_DIR%"
copy /y "%~dp0bin\Release\PCStoreVietHoa.dll" "%PLUGIN_DIR%\PCStoreVietHoa.dll" >nul || exit /b 1
copy /y "%~dp0vi.tsv" "%PLUGIN_DIR%\vi.tsv" >nul || exit /b 1

echo Installed mod to: %PLUGIN_DIR%
endlocal
