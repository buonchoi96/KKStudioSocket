param(
    [Parameter(Mandatory=$true)][string]$GamePath,
    [Parameter(Mandatory=$true)][string]$Batch,
    [string]$PlanPath,
    [string]$RollbackManifest
)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
if ($Batch -notmatch '^[a-z0-9-]+$') { throw 'Invalid batch name.' }
if (Get-Process CharaStudio,Koikatu,'Koikatsu Party',CharaStudioSunshine -ErrorAction SilentlyContinue) { throw 'Close game and Studio before updating plugins.' }
$gameRoot = [IO.Path]::GetFullPath($GamePath).TrimEnd('\') + '\'
$bepRoot = Join-Path $gameRoot 'BepInEx'
$allowedRoots = @(((Join-Path $bepRoot 'plugins')+'\'), ((Join-Path $bepRoot 'core')+'\'))
function Assert-Target([string]$path) {
    $full = [IO.Path]::GetFullPath($path)
    if (-not @($allowedRoots | Where-Object { $full.StartsWith($_, [StringComparison]::OrdinalIgnoreCase) }).Count) {
        throw "Target outside allowed plugin/core directories: $full"
    }
    return $full
}
function Get-Hash([string]$path) {
    if (Test-Path -LiteralPath $path -PathType Leaf) { return (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash }
    return ''
}
function Restore-Entries($entries) {
    # Validate the entire rollback before modifying any files.
    foreach ($entry in $entries) {
        $target = Assert-Target $entry.Target
        $hash = Get-Hash $target
        if ($hash -ne [string]$entry.After -and $hash -ne [string]$entry.Before) {
            throw "Refusing to overwrite a changed target: $target"
        }
        if ($entry.Before -and (Get-Hash $entry.Backup) -ne $entry.Before) { throw "Invalid backup: $($entry.Backup)" }
    }
    foreach ($entry in $entries) {
        $target = Assert-Target $entry.Target
        if ($entry.Before) {
            New-Item -ItemType Directory -Path (Split-Path $target -Parent) -Force | Out-Null
            Copy-Item -LiteralPath $entry.Backup -Destination $target -Force
        } elseif (Test-Path -LiteralPath $target -PathType Leaf) {
            Remove-Item -LiteralPath $target -Force
        }
        if ((Get-Hash $target) -ne [string]$entry.Before) { throw "Rollback verification failed: $target" }
    }
}
if ($RollbackManifest) {
    $entries = @(Get-Content -LiteralPath $RollbackManifest -Raw | ConvertFrom-Json)
    Restore-Entries $entries
    Write-Host "Rollback verified: $RollbackManifest"
    return
}
if (-not $PlanPath) { throw 'Specify PlanPath or RollbackManifest.' }
$plan = @(Import-Csv -LiteralPath $PlanPath)
if (-not $plan.Count) { throw 'Empty plan.' }
if (@($plan | Group-Object Target | Where-Object Count -gt 1).Count) { throw 'Duplicate target in update plan.' }
$stageRoot = [IO.Path]::GetFullPath((Join-Path $root 'bin\updates')).TrimEnd('\') + '\'
$backupRoot = Join-Path $gameRoot ('_AgentBackups\KKStudioSocket-transaction-' + $Batch + '-' + [DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss-fff'))
# Validate expected hashes before creating backups.
foreach ($entry in $plan) {
    $target = Assert-Target $entry.Target
    if ((Get-Hash $target) -ne [string]$entry.Before) { throw "Unexpected target hash: $target" }
    if ($entry.Operation -eq 'copy') {
        $source = [IO.Path]::GetFullPath($entry.Source)
        if (-not $source.StartsWith($stageRoot,[StringComparison]::OrdinalIgnoreCase)) { throw "Source outside staging area: $source" }
        if (-not $entry.After -or (Get-Hash $source) -ne $entry.After) { throw "Source hash mismatch: $source" }
    } elseif ($entry.Operation -eq 'remove') {
        if (-not $entry.Before -or $entry.After) { throw "Invalid remove plan: $target" }
    } else { throw "Unknown operation: $($entry.Operation)" }
}
New-Item -ItemType Directory -Path $backupRoot -Force | Out-Null
$manifest = @(foreach ($entry in $plan) {
    $target = Assert-Target $entry.Target
    $backup = Join-Path $backupRoot $target.Substring($gameRoot.Length)
    if ($entry.Before) {
        New-Item -ItemType Directory -Path (Split-Path $backup -Parent) -Force | Out-Null
        Copy-Item -LiteralPath $target -Destination $backup -Force
        if ((Get-Hash $backup) -ne $entry.Before) { throw "Backup hash mismatch: $backup" }
    }
    [pscustomobject]@{
        Operation=$entry.Operation; Package=$entry.Package; Source=$entry.Source; Target=$target
        Before=$entry.Before; After=$entry.After; Backup=$backup
    }
})
$manifestPath = Join-Path $backupRoot 'manifest.json'
ConvertTo-Json -InputObject $manifest -Depth 4 | Set-Content -LiteralPath $manifestPath -Encoding UTF8
try {
    foreach ($entry in $manifest) {
        if ($entry.Operation -eq 'copy') {
            New-Item -ItemType Directory -Path (Split-Path $entry.Target -Parent) -Force | Out-Null
            Copy-Item -LiteralPath $entry.Source -Destination $entry.Target -Force
        } else { Remove-Item -LiteralPath $entry.Target -Force }
        if ((Get-Hash $entry.Target) -ne [string]$entry.After) { throw "Post-update hash mismatch: $($entry.Target)" }
    }
} catch {
    Restore-Entries $manifest
    throw
}
$manifestPath | Set-Content -LiteralPath (Join-Path $root "bin\transaction-$Batch-manifest.txt") -Encoding UTF8
Write-Host "Verified $($manifest.Count) changes. Manifest: $manifestPath"
