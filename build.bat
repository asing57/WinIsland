@echo off
title Build WinIsland
cd /d "%~dp0"

set "CSC=C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" (
    echo [ERROR] Windows built-in C# compiler not found at:
    echo         %CSC%
    pause
    exit /b 1
)

taskkill /f /im DynamicIsland.exe >nul 2>&1
timeout /t 1 /nobreak >nul

echo Building DynamicIsland.exe...
"%CSC%" /nologo /target:winexe /optimize+ /r:System.Windows.Forms.dll /r:System.Drawing.dll /out:DynamicIsland.exe DynamicIsland.cs

if %errorlevel% equ 0 (
    echo.
    echo [OK] DynamicIsland.exe built successfully!
    echo      Double-click start.bat to launch it.
) else (
    echo.
    echo [ERROR] Build failed.
)
pause
