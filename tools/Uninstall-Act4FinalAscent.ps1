param(
    [switch]$Apply,
    [switch]$ArchiveLocalMod,
    [string]$SaveRoot = (Join-Path $env:APPDATA 'SlayTheSpire2'),
    [string]$ModDir,
    [string]$BackupRoot
)
$ErrorActionPreference = 'Stop'
$helper = Join-Path (Split-Path -Parent $PSScriptRoot) 'artifacts\Act4Uninstall.dll'
if (!(Test-Path -LiteralPath $helper)) { throw 'Run build_current.ps1 from the source checkout to build the removal helper.' }
$toolArgs = @($helper, '--save-root', $SaveRoot)
if ($Apply) { $toolArgs += '--apply' }
if ($ArchiveLocalMod) {
    if ([string]::IsNullOrWhiteSpace($ModDir)) { throw 'Supply -ModDir with the installed Act4FinalAscent folder.' }
    $toolArgs += @('--mod-dir', $ModDir)
}
if ($BackupRoot) { $toolArgs += @('--backup-root', $BackupRoot) }
& dotnet @toolArgs
if ($LASTEXITCODE -ne 0) { throw 'Removal preparation stopped. Review the message above.' }
