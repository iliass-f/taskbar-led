[CmdletBinding()]
param(
    [switch]$NoAutostart,
    [switch]$NoLaunch
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$source = Join-Path $root "dist\TaskbarLed.exe"

if (-not (Test-Path -LiteralPath $source)) {
    Write-Host "dist\TaskbarLed.exe not found; building first..."
    & (Join-Path $PSScriptRoot "build.ps1")
}

$installDir = Join-Path $env:LOCALAPPDATA "Programs\TaskbarLed"
$target = Join-Path $installDir "TaskbarLed.exe"
New-Item -ItemType Directory -Path $installDir -Force | Out-Null

# Stop any running copy of TaskbarLed so the exe can be replaced.
Get-Process -Name "TaskbarLed" -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
Start-Sleep -Milliseconds 350
Copy-Item -LiteralPath $source -Destination $target -Force

$readme = Join-Path $root "README.md"
if (Test-Path -LiteralPath $readme) {
    Copy-Item -LiteralPath $readme -Destination (Join-Path $installDir "README.md") -Force
}
$installGuide = Join-Path $root "INSTALL.md"
if (Test-Path -LiteralPath $installGuide) {
    Copy-Item -LiteralPath $installGuide -Destination (Join-Path $installDir "INSTALL.md") -Force
}
$docsSource = Join-Path $root "docs"
if (Test-Path -LiteralPath $docsSource) {
    $docsDir = Join-Path $installDir "docs"
    New-Item -ItemType Directory -Path $docsDir -Force | Out-Null
    Copy-Item -Path (Join-Path $docsSource "*.png") -Destination $docsDir -Force
    Copy-Item -Path (Join-Path $docsSource "*.gif") -Destination $docsDir -Force -ErrorAction SilentlyContinue
}

# Start Menu shortcut (per-user).
$programs = [Environment]::GetFolderPath("Programs")
$shortcutPath = Join-Path $programs "Taskbar LED.lnk"
$shell = New-Object -ComObject WScript.Shell
$shortcut = $shell.CreateShortcut($shortcutPath)
$shortcut.TargetPath = $target
$shortcut.WorkingDirectory = $installDir
$shortcut.IconLocation = "$target,0"
$shortcut.Description = "Drive-activity LED, CPU/RAM gauges and network arrows for the Windows 11 notification area"
$shortcut.Save()

# Start with Windows (per-user, HKCU; no admin rights needed).
$runKey = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Run"
if (-not $NoAutostart) {
    Set-ItemProperty -Path $runKey -Name "TaskbarLed" -Value ("`"{0}`" --autostart" -f $target)
}
else {
    Remove-ItemProperty -Path $runKey -Name "TaskbarLed" -ErrorAction SilentlyContinue
}

if (-not $NoLaunch) {
    Start-Process -FilePath $target
}

Write-Host ""
Write-Host "Taskbar LED installed."
Write-Host ("  Program : {0}" -f $target)
Write-Host ("  Shortcut: {0}" -f $shortcutPath)
Write-Host ("  Startup : {0}" -f $(if ($NoAutostart) { "not changed" } else { "enabled (HKCU Run\TaskbarLed)" }))
Write-Host ""
Write-Host "Pin the icons next to your clock (Windows may put new tray icons in the ^ overflow):"
Write-Host "  1. Click the ^ (Show hidden icons) button on the taskbar."
Write-Host "  2. Drag each Taskbar LED icon onto the taskbar: Disk LED, CPU, RAM, Upload, Download."
Write-Host "     Or open Settings > Personalization > Taskbar > Other system tray icons and"
Write-Host "     switch the Taskbar LED icons on."
Write-Host ""
Write-Host "Hover an icon for live values. Right-click any icon for: Pause disk LED,"
Write-Host "Tray icons (show/hide each), Disk LED style, Sensitivity, Start with Windows, Exit."
