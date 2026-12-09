@echo off
title SpinBot Clutch 500 - Hardware Diagnostic Utility
cd /d "%~dp0"
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0Run_Hardware_Diagnostics.ps1"
echo.
pause
