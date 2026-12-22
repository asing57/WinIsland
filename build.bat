@echo off
setlocal
title Build WinIsland
cd /d "%~dp0"

rem Uses the C# compiler that ships with Windows (.NET Framework 4.x). Nothing to download or install.
set "FW=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319"
if not exist "%FW%\csc.exe" set "FW=%WINDIR%\Microsoft.NET\Framework\v4.0.30319"
set "CSC=%FW%\csc.exe"
if not exist "%CSC%" (
    echo [ERROR] The built-in Windows C# compiler was not found:
    echo         %CSC%
    echo         Turn on ".NET Framework 4.8" in "Turn Windows features on or off" and try again.
    if /i not "%~1"=="/nopause" pause
    exit /b 1
)

rem Close a running copy so the exe can be replaced.
taskkill /f /im WinIsland.exe >nul 2>&1
taskkill /f /im DynamicIsland.exe >nul 2>&1
timeout /t 1 /nobreak >nul

set "ICON="
if exist "assets\winisland.ico" set "ICON=/win32icon:assets\winisland.ico"

echo Building WinIsland.exe ...
"%CSC%" /nologo /target:winexe /optimize+ /platform:anycpu %ICON% /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /out:WinIsland.exe src\*.cs
if errorlevel 1 (
    echo.
    echo [ERROR] Build failed. Please copy the messages above when reporting the problem.
    if /i not "%~1"=="/nopause" pause
    exit /b 1
)

echo.
echo [OK] WinIsland.exe built successfully.
echo      Double-click start.bat to launch it, or install.bat to install it.
if /i not "%~1"=="/nopause" pause
