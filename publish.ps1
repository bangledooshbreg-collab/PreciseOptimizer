# Builds Precise Optimizer and packages PreciseOptimizer-Setup.exe (requires Inno Setup 6).
param(
    [ValidateSet('Release', 'Debug')]
    [string]$Configuration = 'Release'
)

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$project = Join-Path $root 'PreciseOptimizer\PreciseOptimizer.csproj'
$publishDir = Join-Path $root 'publish\win-x64'
$distDir = Join-Path $root 'dist'
$issFile = Join-Path $root 'installer\PreciseOptimizer.iss'

Write-Host "==> Reading version..."
[xml]$csproj = Get-Content $project
$versionNode = $csproj.Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1
$version = if ($versionNode) { "$versionNode".Trim() } else { '1.0.0' }
Write-Host "    Version: $version"

$iconScript = Join-Path $root 'scripts\GenerateAppIcon\GenerateAppIcon.csproj'
$logoPng = Join-Path $root 'PreciseOptimizer\Assets\precise-logo.png'
$logoIco = Join-Path $root 'PreciseOptimizer\Assets\precise-logo.ico'
if ((Test-Path $iconScript) -and (Test-Path $logoPng)) {
    Write-Host "==> Generating app icon..."
    dotnet run --project $iconScript -- $logoPng $logoIco | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'icon generation failed' }
}

Write-Host "==> Publishing app (self-contained win-x64)..."
if (Test-Path $publishDir) { Remove-Item $publishDir -Recurse -Force }
dotnet publish $project `
    -c $Configuration `
    -r win-x64 `
    --self-contained true `
    /p:Version=$version `
    /p:PublishSingleFile=false `
    /p:PublishReadyToRun=true `
    /p:SatelliteResourceLanguages=en `
    -o $publishDir
if ($LASTEXITCODE -ne 0) { throw 'dotnet publish failed' }

Write-Host "==> Locating Inno Setup compiler..."
$iscc = @(
    "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
    "$env:ProgramFiles\Inno Setup 6\ISCC.exe"
) | Where-Object { Test-Path $_ } | Select-Object -First 1

if (-not $iscc) {
    Write-Host ""
    Write-Host "Inno Setup 6 is required to build the installer." -ForegroundColor Yellow
    Write-Host "Download: https://jrsoftware.org/isdl.php" -ForegroundColor Yellow
    Write-Host ""
    Write-Host "Published app (no installer): $publishDir" -ForegroundColor Cyan
    exit 1
}

Write-Host "==> Building installer..."
if (-not (Test-Path $distDir)) { New-Item -ItemType Directory -Path $distDir | Out-Null }

& $iscc "/DMyAppVersion=$version" "/DPublishDir=$($publishDir -replace '\\','/')" $issFile
if ($LASTEXITCODE -ne 0) { throw 'Inno Setup compile failed' }

$setup = Join-Path $distDir 'PreciseOptimizer-Setup.exe'
Write-Host ""
Write-Host "Done!" -ForegroundColor Green
Write-Host "  App folder:  $publishDir"
Write-Host "  Installer:   $setup"
Write-Host ""
Write-Host "Upload PreciseOptimizer-Setup.exe to GitHub Releases (tag v$version) for auto-update." -ForegroundColor Cyan
