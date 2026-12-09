@echo off
title SpinBot Control Center - Solution Builder
cd /d "%~dp0"
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0build.ps1"
if %errorlevel% neq 0 (
    echo [ERROR] Build failed with code %errorlevel%
    pause
    exit /b %errorlevel%
)
pause
