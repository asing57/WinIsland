@echo off
if not exist "%~dp0WinIsland.exe" (
    echo WinIsland.exe not found. Run build.bat first.
    pause
    exit /b 1
)
start "" "%~dp0WinIsland.exe"
