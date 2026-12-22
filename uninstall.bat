@echo off
setlocal
title Uninstall WinIsland
rem Removes WinIsland for the current user. "uninstall.bat /quiet" also removes settings without asking.
set "QUIET="
if /i "%~1"=="/quiet" set "QUIET=1"
set "DEST=%LOCALAPPDATA%\Programs\WinIsland"

taskkill /im WinIsland.exe >nul 2>&1
timeout /t 1 /nobreak >nul
taskkill /f /im WinIsland.exe >nul 2>&1
if exist "%DEST%\WinIsland.exe" "%DEST%\WinIsland.exe" --unregister

set "WIPE=%QUIET%"
if not defined QUIET (
    choice /c YN /n /m "Also delete your WinIsland settings? [Y/N] "
    if not errorlevel 2 set "WIPE=1"
)
if defined WIPE if exist "%APPDATA%\WinIsland" rd /s /q "%APPDATA%\WinIsland"

if not defined QUIET echo WinIsland has been removed.
rem Delete the program folder after this script has exited (it lives inside it).
start "" /b cmd /c "timeout /t 2 /nobreak >nul & rd /s /q "%DEST%""
exit /b 0
