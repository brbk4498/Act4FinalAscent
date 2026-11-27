param(
    [switch]$Apply,
    [switch]$ArchiveLocalMod,
    [string]$SaveRoot = (Join-Path $env:APPDATA 'SlayTheSpire2'),
    [string]$BackupRoot
)
$ErrorActionPreference = 'Stop'
$helper = Join-Path $PSScriptRoot 'tools\Act4Uninstall.dll'
if (!(Test-Path -LiteralPath $helper)) { throw 'Build the removal helper with build_current.ps1, or use the packaged mod folder.' }
$toolArgs = @($helper, '--save-root', $SaveRoot)
if ($Apply) { $toolArgs += '--apply' }
if ($ArchiveLocalMod) { $toolArgs += @('--mod-dir', $PSScriptRoot) }
if ($BackupRoot) { $toolArgs += @('--backup-root', $BackupRoot) }
& dotnet @toolArgs
if ($LASTEXITCODE -ne 0) { throw 'Removal preparation stopped. Review the message above.' }
