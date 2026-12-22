@echo off
setlocal
title Install WinIsland
cd /d "%~dp0"
rem Per-user install: no administrator rights. Use "install.bat /quiet" for silent deployment.
set "QUIET="
if /i "%~1"=="/quiet" set "QUIET=1"

if not exist "WinIsland.exe" (
    call build.bat /nopause
    if errorlevel 1 exit /b 1
)

set "DEST=%LOCALAPPDATA%\Programs\WinIsland"
taskkill /im WinIsland.exe >nul 2>&1
timeout /t 1 /nobreak >nul
taskkill /f /im WinIsland.exe >nul 2>&1
if not exist "%DEST%" mkdir "%DEST%"
copy /y "WinIsland.exe" "%DEST%\WinIsland.exe" >nul || goto :fail
copy /y "uninstall.bat" "%DEST%\uninstall.bat" >nul || goto :fail
copy /y "LICENSE" "%DEST%\LICENSE.txt" >nul

rem Start menu shortcut + "Apps & features" entry (written by WinIsland itself, current user only).
"%DEST%\WinIsland.exe" --register
if errorlevel 1 goto :fail

start "" "%DEST%\WinIsland.exe"
if defined QUIET exit /b 0
echo.
echo [OK] WinIsland is installed in %DEST%
echo      Find it in the Start menu. To remove it: Settings ^> Apps ^> WinIsland ^> Uninstall.
pause
exit /b 0

:fail
echo [ERROR] Installation failed.
if not defined QUIET pause
exit /b 1
