# SpinBot Clutch 500 - Hardware Diagnostic Runner
$baseDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$diagPath = Join-Path $baseDir "bin\SpinBotDiagnostic.exe"

if (-not (Test-Path $diagPath)) {
    Write-Host "Diagnostic utility not found. Building..." -ForegroundColor Yellow
    & (Join-Path $baseDir "build.ps1") -NoPause
}

$bytes = [System.IO.File]::ReadAllBytes($diagPath)
$asm = [System.Reflection.Assembly]::Load($bytes)
$entry = $asm.GetType('SpinBot.Diagnostics.HardwareProbe').GetMethod('Main')
$entry.Invoke($null, @(,[string[]]@()))
