[CmdletBinding()]
param(
    [string]$Version = "1.1.0"
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$exe = Join-Path $root "dist\TaskbarLed.exe"

if (-not (Test-Path -LiteralPath $exe)) {
    Write-Host "dist\TaskbarLed.exe not found; building first..."
    & (Join-Path $PSScriptRoot "build.ps1")
}

$stageRoot = Join-Path $env:TEMP ("taskbarled-package-" + [Guid]::NewGuid().ToString("N"))
$stage = Join-Path $stageRoot "TaskbarLed"
New-Item -ItemType Directory -Path $stage -Force | Out-Null

try {
    $items = @("dist", "scripts", "src", "assets", "docs")
    foreach ($item in $items) {
        $from = Join-Path $root $item
        if (-not (Test-Path -LiteralPath $from)) {
            throw "Missing required folder: $item"
        }
        Copy-Item -LiteralPath $from -Destination (Join-Path $stage $item) -Recurse -Force
    }
    foreach ($file in @("README.md", "INSTALL.md", ".gitignore", ".gitattributes")) {
        $from = Join-Path $root $file
        if (Test-Path -LiteralPath $from) {
            Copy-Item -LiteralPath $from -Destination (Join-Path $stage $file) -Force
        }
    }

    $releaseDir = Join-Path $root "release"
    New-Item -ItemType Directory -Path $releaseDir -Force | Out-Null
    $zip = Join-Path $releaseDir ("TaskbarLed-v{0}.zip" -f $Version)
    if (Test-Path -LiteralPath $zip) {
        Remove-Item -LiteralPath $zip -Force
    }

    Compress-Archive -Path $stage -DestinationPath $zip -CompressionLevel Optimal
    Write-Host ("Packaged {0} ({1:N0} bytes)" -f $zip, (Get-Item -LiteralPath $zip).Length)
}
finally {
    if (Test-Path -LiteralPath $stageRoot) {
        Remove-Item -LiteralPath $stageRoot -Recurse -Force -ErrorAction SilentlyContinue
    }
}
