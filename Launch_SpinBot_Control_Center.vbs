Set WshShell = CreateObject("WScript.Shell")
strCurDir = CreateObject("Scripting.FileSystemObject").GetParentFolderName(WScript.ScriptFullName)
strCmd = "powershell.exe -NoProfile -STA -ExecutionPolicy Bypass -File """ & strCurDir & "\Launch_SpinBot_Control_Center.ps1"""
WshShell.Run strCmd, 0, False

