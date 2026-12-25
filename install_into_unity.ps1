param(
    [string]$TargetProject = "C:\Users\Guest000\Ashfall100days"
)

$ErrorActionPreference = "Stop"

$SourceAssets = Join-Path $PSScriptRoot "Assets\Ashfall"
$TargetAssetsRoot = Join-Path $TargetProject "Assets"
$DestAssets = Join-Path $TargetAssetsRoot "Ashfall"
$ConfigPath = Join-Path $DestAssets "Config\AshfallVisualConfig.asset"
$TempConfigBackup = $null

if (-not (Test-Path $SourceAssets)) {
    throw "Source folder not found: $SourceAssets"
}

if (-not (Test-Path $TargetAssetsRoot)) {
    throw "Target Unity project Assets folder not found: $TargetAssetsRoot. Open your Unity project path with -TargetProject."
}

if (Test-Path $ConfigPath) {
    $TempConfigBackup = Join-Path $env:TEMP ("AshfallVisualConfig_backup_" + [guid]::NewGuid().ToString("N") + ".asset")
    Copy-Item -Path $ConfigPath -Destination $TempConfigBackup -Force
    Write-Host "[Ashfall] Preserving existing customized AshfallVisualConfig.asset..." -ForegroundColor Cyan
}

if (-not (Test-Path $DestAssets)) {
    New-Item -ItemType Directory -Path $DestAssets -Force | Out-Null
}

Copy-Item -Path (Join-Path $SourceAssets "*") -Destination $DestAssets -Recurse -Force

if ($TempConfigBackup -and (Test-Path $TempConfigBackup)) {
    $DestConfigDir = Split-Path -Parent $ConfigPath
    if (-not (Test-Path $DestConfigDir)) {
        New-Item -ItemType Directory -Path $DestConfigDir -Force | Out-Null
    }
    Copy-Item -Path $TempConfigBackup -Destination $ConfigPath -Force
    Remove-Item -Path $TempConfigBackup -Force
    Write-Host "[Ashfall] Restored your customized AshfallVisualConfig.asset." -ForegroundColor Green
}

Write-Host ""
Write-Host "[Ashfall] Installed Assets\Ashfall into $TargetProject" -ForegroundColor Green
Write-Host "Next steps:" -ForegroundColor Yellow
Write-Host "  1. Open $TargetProject in Unity 6 (6000.7.1f1 URP) and wait for script import to finish."
Write-Host "  2. Click the top menu: Ashfall -> Build & Open Playable District, then press Play."
