$dllPath = "C:\Users\shashwat vyas\.gemini\antigravity\scratch\SpinBotControlCenter\bin\SpinBotControlCenter.dll"
$bytes = [System.IO.File]::ReadAllBytes($dllPath)
$asm = [System.Reflection.Assembly]::Load($bytes)
$entry = $asm.GetType('SpinBotControlCenter.Program').GetMethod('Main')
Write-Host "Invoking Program.Main on current thread..."
$entry.Invoke($null, @(,[string[]]@()))
Write-Host "Program.Main finished."
