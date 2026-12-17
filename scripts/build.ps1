param(
    [switch]$SkipIcon
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
Push-Location $root
try {
    $csc = Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319\csc.exe"
    if (-not (Test-Path $csc)) {
        $csc = Join-Path $env:WINDIR "Microsoft.NET\Framework\v4.0.30319\csc.exe"
    }
    if (-not (Test-Path $csc)) {
        throw "Could not find the .NET Framework 4.x C# compiler (csc.exe)."
    }

    $icon = Join-Path $root "assets\TaskbarLed.ico"
    if (-not $SkipIcon -or -not (Test-Path $icon)) {
        & (Join-Path $PSScriptRoot "make-icon.ps1") -Output $icon
    }

    $dist = Join-Path $root "dist"
    New-Item -ItemType Directory -Path $dist -Force | Out-Null

    $sources = Get-ChildItem -Path "src\*.cs" | Sort-Object Name | ForEach-Object { "src\" + $_.Name }
    $cscArgs = @(
        "/nologo",
        "/target:winexe",
        "/optimize+",
        "/platform:anycpu",
        "/codepage:65001",
        "/win32icon:assets\TaskbarLed.ico",
        "/win32manifest:src\app.manifest",
        "/out:dist\TaskbarLed.exe",
        "/reference:System.dll",
        "/reference:System.Core.dll",
        "/reference:System.Drawing.dll",
        "/reference:System.Windows.Forms.dll"
    ) + $sources

    & $csc @cscArgs
    if ($LASTEXITCODE -ne 0) {
        throw "Compilation failed with exit code $LASTEXITCODE."
    }

    $exe = Get-Item "dist\TaskbarLed.exe"
    Write-Host ("Built {0} ({1:N0} bytes)" -f $exe.FullName, $exe.Length)
}
finally {
    Pop-Location
}
