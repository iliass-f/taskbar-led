[CmdletBinding()]
param(
    [switch]$RemoveSettings
)

$ErrorActionPreference = "Stop"
$installDir = Join-Path $env:LOCALAPPDATA "Programs\TaskbarLed"
$shortcutPath = Join-Path ([Environment]::GetFolderPath("Programs")) "Taskbar LED.lnk"
$runKey = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Run"

Get-Process -Name "TaskbarLed" -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
Start-Sleep -Milliseconds 350

Remove-ItemProperty -Path $runKey -Name "TaskbarLed" -ErrorAction SilentlyContinue
if (Test-Path -LiteralPath $shortcutPath) {
    Remove-Item -LiteralPath $shortcutPath -Force
}
if (Test-Path -LiteralPath $installDir) {
    Remove-Item -LiteralPath $installDir -Recurse -Force
}

if ($RemoveSettings) {
    $dataDir = Join-Path $env:APPDATA "TaskbarLed"
    if (Test-Path -LiteralPath $dataDir) {
        Remove-Item -LiteralPath $dataDir -Recurse -Force
    }
    Write-Host "Removed settings and logs too."
}
else {
    Write-Host "Kept %APPDATA%\TaskbarLed (settings/logs). Use -RemoveSettings to delete it."
}

Write-Host "Taskbar LED uninstalled."
