param(
  [Parameter(Mandatory = $true)][string]$AppExe,
  [Parameter(Mandatory = $true)][string]$WorkingDir,
  [Parameter(Mandatory = $true)][string]$StartMenuLnk,
  [string]$DesktopLnk
)

$ErrorActionPreference = 'Stop'

function New-FakeFloatShortcut {
  param([string]$Path, [string]$Target, [string]$WorkDir)
  $dir = Split-Path -Parent $Path
  if ($dir -and -not (Test-Path -LiteralPath $dir)) {
    New-Item -ItemType Directory -Path $dir -Force | Out-Null
  }
  $shell = New-Object -ComObject WScript.Shell
  $shortcut = $shell.CreateShortcut($Path)
  $shortcut.TargetPath = $Target
  $shortcut.WorkingDirectory = $WorkDir
  $shortcut.IconLocation = "$Target,0"
  $shortcut.Save()
}

New-FakeFloatShortcut -Path $StartMenuLnk -Target $AppExe -WorkDir $WorkingDir

if ($DesktopLnk) {
  New-FakeFloatShortcut -Path $DesktopLnk -Target $AppExe -WorkDir $WorkingDir
}
