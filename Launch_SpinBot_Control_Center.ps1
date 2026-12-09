# SpinBot Control Center - PowerShell Launcher
$ErrorActionPreference = "Stop"
$baseDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$dllPath = Join-Path $baseDir "bin\SpinBotControlCenter.dll"

if (-not (Test-Path $dllPath)) {
    Write-Host "Binaries not found. Building..." -ForegroundColor Yellow
    & (Join-Path $baseDir "build.ps1") -NoPause
}

$bytes = [System.IO.File]::ReadAllBytes($dllPath)
$asm = [System.Reflection.Assembly]::Load($bytes)
$entry = $asm.GetType('SpinBotControlCenter.Program').GetMethod('Main')

# Run application main loop forwarding any CLI arguments (e.g. --tray)
$passArgs = [string[]]$args
$entry.Invoke($null, @(,$passArgs))
