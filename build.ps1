param(
    [switch]$NoPause
)

$ErrorActionPreference = "Stop"

Write-Host "===============================================================================" -ForegroundColor Cyan
Write-Host "           BUILDING SPINBOT CONTROL CENTER DESKTOP SUITE (.NET 4.8)           " -ForegroundColor Cyan
Write-Host "===============================================================================" -ForegroundColor Cyan
Write-Host ""

$baseDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$wpfDir = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF"
$binDir = Join-Path $baseDir "bin"
$srcDir = Join-Path $baseDir "src"

if (-not (Test-Path $binDir)) {
    New-Item -ItemType Directory -Path $binDir -Force | Out-Null
}

Write-Host "[1/4] Compiling Hardware Diagnostic Utility..." -ForegroundColor Yellow
$diagOut = Join-Path $binDir "SpinBotDiagnostic.exe"
$diagSrc = Join-Path $srcDir "Diagnostics\HardwareProbe.cs"
& $csc /target:exe /nologo /out:$diagOut $diagSrc
if ($LASTEXITCODE -ne 0) {
    Write-Host "[ERROR] Failed to compile SpinBotDiagnostic.exe" -ForegroundColor Red
    exit $LASTEXITCODE
}
Write-Host "      SpinBotDiagnostic.exe compiled successfully." -ForegroundColor Green

$srcFiles = Get-ChildItem $srcDir -Recurse -Filter "*.cs" | Where-Object { $_.Name -notlike "*HardwareProbe*" -and $_.Name -notlike "*SetupProgram*" } | Select-Object -ExpandProperty FullName
$icoPath = Join-Path $baseDir "assets\spinbot.ico"
$releasesDir = Join-Path $baseDir "releases"
if (-not (Test-Path $releasesDir)) { New-Item -ItemType Directory -Path $releasesDir -Force | Out-Null }
$rspPath = Join-Path $env:TEMP "spinbot_build.rsp"

$rspLines = @(
    "/nologo",
    "/r:System.dll",
    "/r:System.Core.dll",
    "/r:System.Drawing.dll",
    "/r:System.Management.dll",
    "/r:System.Windows.Forms.dll",
    "/r:System.Xaml.dll",
    "/r:`"$wpfDir\WindowsBase.dll`"",
    "/r:`"$wpfDir\PresentationCore.dll`"",
    "/r:`"$wpfDir\PresentationFramework.dll`""
)
foreach ($f in $srcFiles) {
    $rspLines += "`"$f`""
}
[System.IO.File]::WriteAllLines($rspPath, $rspLines, [System.Text.Encoding]::UTF8)

try {
    Write-Host "[2/4] Collecting and Compiling SpinBot Control Center Library..." -ForegroundColor Yellow
    $dllOut = Join-Path $binDir "SpinBotControlCenter.dll"
    & $csc /target:library /out:$dllOut "@$rspPath"
    if ($LASTEXITCODE -ne 0) {
        Write-Host "[ERROR] Failed to compile SpinBotControlCenter.dll" -ForegroundColor Red
        exit $LASTEXITCODE
    }
    Write-Host "      SpinBotControlCenter.dll compiled successfully." -ForegroundColor Green

    Write-Host "[3/4] Compiling Standalone Native Windows Executable..." -ForegroundColor Yellow
    $exeOut = Join-Path $binDir "SpinBotControlCenter.exe"
    if (Test-Path $icoPath) {
        & $csc /target:winexe /main:SpinBotControlCenter.Program "/win32icon:$icoPath" /out:$exeOut "@$rspPath"
    } else {
        & $csc /target:winexe /main:SpinBotControlCenter.Program /out:$exeOut "@$rspPath"
    }
    if ($LASTEXITCODE -ne 0) {
        Write-Host "[ERROR] Failed to compile SpinBotControlCenter.exe" -ForegroundColor Red
        exit $LASTEXITCODE
    }
    Write-Host "      SpinBotControlCenter.exe compiled successfully." -ForegroundColor Green

    $portableExe = Join-Path $releasesDir "SpinBotControlCenter.exe"
    Copy-Item -Path $exeOut -Destination $portableExe -Force

    Write-Host "[4/4] Compiling Native Windows Setup & Shortcut Installer..." -ForegroundColor Yellow
    $setupSrc = Join-Path $srcDir "Installer\SetupProgram.cs"
    $setupOut = Join-Path $releasesDir "SpinBot-Control-Center-Setup-v2.0.exe"
    $setupRsp = Join-Path $env:TEMP "spinbot_setup_build.rsp"
    $setupRspLines = @(
        "/nologo",
        "/target:winexe",
        "/main:SpinBotSetup.SetupProgram",
        "/r:System.dll",
        "/r:System.Drawing.dll",
        "/r:System.Xaml.dll",
        "/r:`"$wpfDir\WindowsBase.dll`"",
        "/r:`"$wpfDir\PresentationCore.dll`"",
        "/r:`"$wpfDir\PresentationFramework.dll`"",
        "/resource:`"$exeOut`",SpinBotControlCenter.exe",
        "/resource:`"$diagOut`",SpinBotDiagnostic.exe",
        "`"$setupSrc`""
    )
    if (Test-Path $icoPath) {
        $setupRspLines += "`"/win32icon:$icoPath`""
    }
    [System.IO.File]::WriteAllLines($setupRsp, $setupRspLines, [System.Text.Encoding]::UTF8)
    try {
        & $csc /out:$setupOut "@$setupRsp"
        if ($LASTEXITCODE -ne 0) {
            Write-Host "[ERROR] Failed to compile SpinBot-Control-Center-Setup-v2.0.exe" -ForegroundColor Red
            exit $LASTEXITCODE
        }
        Write-Host "      SpinBot-Control-Center-Setup-v2.0.exe compiled successfully." -ForegroundColor Green
    }
    finally {
        if (Test-Path $setupRsp) { Remove-Item $setupRsp -Force -ErrorAction SilentlyContinue }
    }
}
finally {
    if (Test-Path $rspPath) { Remove-Item $rspPath -Force -ErrorAction SilentlyContinue }
}

Write-Host ""
Write-Host "===============================================================================" -ForegroundColor Green
Write-Host " [SUCCESS] SpinBot Control Center build completed cleanly!" -ForegroundColor Green
Write-Host " Binaries generated in: $binDir" -ForegroundColor Green
Write-Host "===============================================================================" -ForegroundColor Green
Write-Host ""

if (-not $NoPause) {
    Write-Host "Press any key to exit..."
    [Console]::ReadKey() | Out-Null
}
