@echo off
setlocal
title Test WinIsland
cd /d "%~dp0"
rem Runs the unit tests and the on-PC self-test. Nothing is installed; results go to the "test-results" folder.

set "FW=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319"
if not exist "%FW%\csc.exe" set "FW=%WINDIR%\Microsoft.NET\Framework\v4.0.30319"
set "CSC=%FW%\csc.exe"
if not exist "test-results" mkdir "test-results"

echo [1/3] Building WinIsland.exe ...
call build.bat /nopause >"test-results\build.log" 2>&1
if errorlevel 1 ( type "test-results\build.log" & echo [FAIL] build & goto :fail )

echo [2/3] Unit tests ...
"%CSC%" /nologo /target:exe /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /main:WinIsland.Tests /out:"test-results\tests.exe" tools\tests\Tests.cs src\*.cs >"test-results\tests-build.log" 2>&1
if errorlevel 1 ( type "test-results\tests-build.log" & echo [FAIL] test build & goto :fail )
"test-results\tests.exe" >"test-results\unit-tests.txt" 2>&1
set "UNIT=%errorlevel%"
type "test-results\unit-tests.txt"
if not "%UNIT%"=="0" ( echo [FAIL] unit tests & goto :fail )

echo [3/3] Self-test on this PC (the island appears for about 30 seconds) ...
tasklist /fi "imagename eq WinIsland.exe" | find /i "WinIsland.exe" >nul && echo        Note: quit the running WinIsland first for the full window test.
start /wait "" WinIsland.exe --selftest "%CD%\test-results"
set "SELF=%errorlevel%"
type "test-results\selftest-report.txt"
if not "%SELF%"=="0" ( echo [FAIL] self-test & goto :fail )

echo.
echo [OK] All tests passed. Screenshots and the report are in the test-results folder.
if /i not "%~1"=="/nopause" pause
exit /b 0

:fail
echo.
echo Some checks failed. Please send the test-results folder (no personal data is in it, apart from what the report lists).
if /i not "%~1"=="/nopause" pause
exit /b 1
