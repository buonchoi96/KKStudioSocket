param(
    [Parameter(Mandatory=$true)][string]$GamePath,
    [Parameter(Mandatory=$true)][ValidateSet('foundation','kk-plugins','hs-plugins')][string]$Batch,
    [string]$RollbackManifest
)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
if (Get-Process CharaStudio -ErrorAction SilentlyContinue) { throw 'Close Studio before updating plugins.' }
if ($RollbackManifest) {
    foreach ($entry in (Get-Content -LiteralPath $RollbackManifest -Raw | ConvertFrom-Json)) {
        if (-not $entry.Before) {
            if ((Test-Path -LiteralPath $entry.Target) -and (Get-FileHash -LiteralPath $entry.Target).Hash -eq $entry.After) { Remove-Item -LiteralPath $entry.Target }
            continue
        }
        if ((Get-FileHash -LiteralPath $entry.Backup).Hash -ne $entry.Before) { throw "Backup hash mismatch: $($entry.Backup)" }
        Copy-Item -LiteralPath $entry.Backup -Destination $entry.Target -Force
    }
    Write-Host "Restored batch from $RollbackManifest"
    exit 0
}
$plan = @(Import-Csv (Join-Path $root 'docs\plugin-upgrade-plan.csv') | Where-Object {
    $_.Action -eq 'UPGRADE' -and $(if ($Batch -eq 'foundation') {
        $_.Name -eq 'ConfigurationManager.dll' -or $_.Name -match '^KKP?_Fix_'
    } elseif ($Batch -eq 'hs-plugins') {
        $_.Source -match '\\KK_HSPlugins_2026-12-02\\'
    } else {
        $_.Source -match '\\KK_Plugins_2026-12-02\\'
    })
})
if (-not $plan.Count) { throw 'No planned upgrades for batch.' }
$backupRoot = Join-Path $GamePath ("_AgentBackups\KKStudioSocket-upgrade-$Batch-" + [DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss-fff'))
New-Item -ItemType Directory -Path $backupRoot -Force | Out-Null
$pluginRoot = [IO.Path]::GetFullPath((Join-Path $GamePath 'BepInEx\plugins')) + '\'
$manifest = @(foreach ($item in $plan) {
    if (-not ([IO.Path]::GetFullPath($item.Target).StartsWith($pluginRoot, [StringComparison]::OrdinalIgnoreCase))) {
        throw "Invalid target: $($item.Target)"
    }
    $oldVersion = [Reflection.AssemblyName]::GetAssemblyName($item.Target).Version.ToString()
    if ($oldVersion -ne $item.Current) { throw "Unexpected current version: $($item.Name) $oldVersion" }
    $newVersion = [Reflection.AssemblyName]::GetAssemblyName($item.Source).Version.ToString()
    if ($newVersion -ne $item.Candidate) { throw "Unexpected candidate version: $($item.Name) $newVersion" }
    $backup = Join-Path $backupRoot ($item.Target.Substring($pluginRoot.Length))
    New-Item -ItemType Directory -Path (Split-Path $backup -Parent) -Force | Out-Null
    Copy-Item -LiteralPath $item.Target -Destination $backup -Force
    [pscustomobject]@{
        Name = $item.Name; Current = $item.Current; Candidate = $item.Candidate
        Target = $item.Target; Source = $item.Source; Backup = $backup
        Before = (Get-FileHash -LiteralPath $item.Target).Hash
        After = (Get-FileHash -LiteralPath $item.Source).Hash
    }
})
if ($Batch -eq 'kk-plugins') {
    # MaterialEditor 4.1, ShaderSwapper, and StudioImageEmbed share the official native WebP library.
    $lib = Join-Path $root 'bin\updates\KK_Plugins_2026-12-02\KK_MaterialEditor_v4.1\BepInEx\plugins\KK_Plugins\libwebp.lib'
    $target = Join-Path $pluginRoot 'KK_Plugins\libwebp.lib'
    $backup = Join-Path $backupRoot 'KK_Plugins\libwebp.lib'
    $before = $null
    if (Test-Path -LiteralPath $target) {
        $before = (Get-FileHash -LiteralPath $target).Hash
        New-Item -ItemType Directory -Path (Split-Path $backup -Parent) -Force | Out-Null
        Copy-Item -LiteralPath $target -Destination $backup -Force
    }
    $manifest += [pscustomobject]@{Name='libwebp.lib';Target=$target;Source=$lib;Backup=$backup;Before=$before;After=(Get-FileHash -LiteralPath $lib).Hash}
}
$manifestPath = Join-Path $backupRoot 'manifest.json'
ConvertTo-Json -InputObject $manifest -Depth 4 | Set-Content -LiteralPath $manifestPath -Encoding UTF8
try {
    foreach ($item in $manifest) {
        Copy-Item -LiteralPath $item.Source -Destination $item.Target -Force
        if ((Get-FileHash -LiteralPath $item.Target).Hash -ne $item.After) {
            throw "Upgrade hash mismatch: $($item.Target)"
        }
    }
} catch {
    foreach ($item in $manifest) { if ($item.Before) { Copy-Item -LiteralPath $item.Backup -Destination $item.Target -Force } elseif ((Test-Path -LiteralPath $item.Target) -and (Get-FileHash -LiteralPath $item.Target).Hash -eq $item.After) { Remove-Item -LiteralPath $item.Target } }
    throw
}
$manifestPath | Set-Content -LiteralPath (Join-Path $root "bin\upgrade-$Batch-manifest.txt") -Encoding UTF8
Write-Host "Applied $($manifest.Count) file updates. Rollback manifest: $manifestPath"
