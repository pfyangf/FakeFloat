<#
.SYNOPSIS
  On Windows: publish FakeFloat (self-contained win-x64) and build the Inno Setup installer.

.EXAMPLE
  .\scripts\build-installer.ps1
  .\scripts\build-installer.ps1 -Version 1.0.1
#>
[CmdletBinding()]
param(
    [string]$Version = "1.0.1",
    [string]$Configuration = "Release",
    [string]$Runtime = "win-x64"
)

$ErrorActionPreference = "Stop"
$Root = Resolve-Path (Join-Path $PSScriptRoot "..")
Set-Location $Root

$PublishDir = Join-Path $Root "publish\$Runtime"
$Project = Join-Path $Root "src\FakeFloat\FakeFloat.csproj"
$Iss = Join-Path $Root "installer\FakeFloat.iss"
$OutputDir = Join-Path $Root "installer\Output"

Write-Host "==> Publishing FakeFloat $Version ($Runtime, self-contained)" -ForegroundColor Cyan
if (Test-Path $PublishDir) {
    Remove-Item -Recurse -Force $PublishDir
}
New-Item -ItemType Directory -Force -Path $PublishDir | Out-Null

dotnet publish $Project `
    -c $Configuration `
    -r $Runtime `
    --self-contained true `
    -p:PublishReadyToRun=true `
    -p:Version=$Version `
    -p:AssemblyVersion="$Version.0" `
    -p:FileVersion="$Version.0" `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -o $PublishDir

if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish failed with exit code $LASTEXITCODE"
}

$exe = Join-Path $PublishDir "FakeFloat.exe"
if (-not (Test-Path $exe)) {
    throw "Expected $exe after publish, but it was not found."
}

function Find-ISCC {
    $candidates = @(
        "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
        "${env:ProgramFiles}\Inno Setup 6\ISCC.exe",
        "C:\Program Files (x86)\Inno Setup 6\ISCC.exe",
        "C:\Program Files\Inno Setup 6\ISCC.exe"
    )
    foreach ($path in $candidates) {
        if ($path -and (Test-Path $path)) {
            return $path
        }
    }
    $cmd = Get-Command iscc.exe -ErrorAction SilentlyContinue
    if ($cmd) {
        return $cmd.Source
    }
    return $null
}

$iscc = Find-ISCC
if (-not $iscc) {
    Write-Host "==> Inno Setup not found; installing via Chocolatey..." -ForegroundColor Yellow
    if (-not (Get-Command choco -ErrorAction SilentlyContinue)) {
        throw "Inno Setup (ISCC.exe) not found, and Chocolatey is unavailable. Install Inno Setup 6 from https://jrsoftware.org/isinfo.php then re-run."
    }
    choco install innosetup -y --no-progress
    if ($LASTEXITCODE -ne 0) {
        throw "choco install innosetup failed with exit code $LASTEXITCODE"
    }
    $iscc = Find-ISCC
    if (-not $iscc) {
        throw "Inno Setup was installed but ISCC.exe still cannot be found."
    }
}

Write-Host "==> Building installer with $iscc" -ForegroundColor Cyan
New-Item -ItemType Directory -Force -Path $OutputDir | Out-Null

& $iscc `
    "/DMyAppVersion=$Version" `
    "/DPublishDir=$PublishDir" `
    $Iss

if ($LASTEXITCODE -ne 0) {
    throw "ISCC failed with exit code $LASTEXITCODE"
}

$installer = Get-ChildItem -Path $OutputDir -Filter "FakeFloat-Setup-*.exe" | Sort-Object LastWriteTime -Descending | Select-Object -First 1
if (-not $installer) {
    throw "Installer exe was not produced under $OutputDir"
}

$hash = (Get-FileHash -Algorithm SHA256 -LiteralPath $installer.FullName).Hash
$sizeMb = [math]::Round($installer.Length / 1MB, 1)
Write-Host "==> Done: $($installer.FullName) ($sizeMb MB)" -ForegroundColor Green
Write-Host "    SHA-256: $hash"
Write-Output $installer.FullName
