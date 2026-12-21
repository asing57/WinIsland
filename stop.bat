@echo off
taskkill /im WinIsland.exe >nul 2>&1
timeout /t 1 /nobreak >nul
taskkill /f /im WinIsland.exe >nul 2>&1
taskkill /f /im DynamicIsland.exe >nul 2>&1
echo WinIsland stopped.
